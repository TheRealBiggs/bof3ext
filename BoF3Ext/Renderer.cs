using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using Silk.NET.OpenGL;

using Mat4f = System.Numerics.Matrix4x4;

namespace BoF3Ext;


enum DrawCommandType {
	Psx,
	ReplacedTexture,
	Lines,
	Text
}

struct Vert(Maths.Vec3f position, Maths.Vec4f colour, Maths.Vec2f uv, int tPage = 0, int palette = 0) {
	public Maths.Vec3f Position = position;
	public Maths.Vec4f Colour = colour;
	public Maths.Vec2f Uv = uv;
	public int TPage = tPage;
	public int Palette = palette;
}

class DrawCommand {
	public DrawCommandType Type;
	public uint TextureId;
	public PsyQ.RECT TextureWindow;
	public bool BlendEnabled;
	public bool Dither;
	public int BlendMode;
	public int VertexOffset;
	public int IndexOffset;
	public List<Vert> Verts = [];
	public List<uint> Indices = [];
}


unsafe partial class Renderer : Singleton<Renderer> {
	public static readonly Maths.Vec4b White = new(255, 255, 255, 255);


	public uint ExTextureId => exTextureId;
	public uint LocationNameBgTextureId => locationNameBgTextureId;
	public uint DialogueBorderTextureId => dialogueBorderTextureId;


	readonly Stack<DrawCommand> commandPool = new();
	readonly List<DrawCommand> commandQueue = [];
	readonly List<Vert> frameVerts = [];
	readonly List<uint> frameIndices = [];
	readonly byte[] cpuTPages = new byte[64 * 256 * sizeof(ushort) * 32];
	readonly float[] scaleAndOffset = new float[4];
	readonly uint[] fbos = new uint[2];
	readonly uint[] rtos = new uint[2];

	int winWidth, winHeight, rtoWidth, rtoHeight, framebufferIndex;
	Mat4f projectionMatrix;
	ShaderProgram basicShader = null!, psxShader = null!, replacedTextureShader = null!, textShader = null!;
	uint vao, vbo, ebo;
	uint uboProj, uboScaleAndOffset, ssboTPages;
	uint exTextureId, locationNameBgTextureId, dialogueBorderTextureId, ditherTextureId;
	GL gl = null!;


	public bool Initialise(GL gl) {
		this.gl = gl;
		basicShader = new(gl);
		psxShader = new(gl);
		replacedTextureShader = new(gl);
		textShader = new(gl);

		for (var i = 0; i < fbos.Length; i++) {
			fbos[i] = gl.GenFramebuffer();
			rtos[i] = gl.GenTexture();
		}
		vao = gl.GenVertexArray();
		vbo = gl.GenBuffer();
		ebo = gl.GenBuffer();
		uboProj = gl.GenBuffer();
		uboScaleAndOffset = gl.GenBuffer();
		ssboTPages = gl.GenBuffer();

		if (!LoadTexture("ex.png", out exTextureId))
			return false;

		if (!LoadTexture("location_name_bg.png", out locationNameBgTextureId))
			return false;

		if (!LoadTexture("location_name_bg.png", out locationNameBgTextureId))
			return false;

		if (!LoadTexture("dialogue_border.png", out dialogueBorderTextureId))
			return false;

		if (!LoadTexture("dither.png", out ditherTextureId))
			return false;

		gl.ActiveTexture(TextureUnit.Texture1);
		gl.BindTexture(TextureTarget.Texture2D, ditherTextureId);
		gl.ActiveTexture(TextureUnit.Texture0);

		for (var i = 0; i < fbos.Length; i++) {
			gl.BindTexture(TextureTarget.Texture2D, rtos[i]);
			gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
			gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
			gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
			gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);

			gl.BindFramebuffer(FramebufferTarget.Framebuffer, fbos[i]);
			gl.FramebufferTexture2D(
				FramebufferTarget.Framebuffer, FramebufferAttachment.ColorAttachment0,
				TextureTarget.Texture2D, rtos[i], 0
			);
		}

		InitialiseCopyFramebuffer();

		gl.BindTexture(TextureTarget.Texture2D, 0);
		gl.BindFramebuffer(FramebufferTarget.Framebuffer, 0);

		gl.BindBuffer(BufferTargetARB.UniformBuffer, uboProj);
		{
			gl.BufferData(
				BufferTargetARB.UniformBuffer,
				(nuint)Unsafe.SizeOf<Mat4f>(),
				new Span<Mat4f>(ref projectionMatrix),
				BufferUsageARB.StaticDraw
			);
		}
		gl.BindBuffer(BufferTargetARB.UniformBuffer, 0);

		gl.BindBuffer(BufferTargetARB.UniformBuffer, uboScaleAndOffset);
		{
			gl.BufferData(
				BufferTargetARB.UniformBuffer,
				4 * sizeof(float),
				scaleAndOffset.AsSpan(),
				BufferUsageARB.StaticDraw
			);
		}
		gl.BindBuffer(BufferTargetARB.UniformBuffer, 0);

		gl.BindBuffer(BufferTargetARB.ShaderStorageBuffer, ssboTPages);
		{
			gl.BufferData(
				BufferTargetARB.ShaderStorageBuffer,
				64 * 256 * sizeof(ushort) * 32,
				null,
				BufferUsageARB.StaticDraw
			);
		}
		gl.BindBuffer(BufferTargetARB.ShaderStorageBuffer, 0);

		if (!InitialiseShaders())
			return false;

		gl.BindVertexArray(vao);
		{
			gl.BindBuffer(BufferTargetARB.ArrayBuffer, vbo);
			gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, ebo);

			gl.BindVertexBuffer(0, vbo, 0, (uint)Unsafe.SizeOf<Vert>());

			Vert v = default;

			gl.EnableVertexAttribArray(0);
			gl.VertexAttribFormat(0, 3, VertexAttribType.Float, false, GetFieldOffset(ref v, ref v.Position));
			gl.VertexAttribBinding(0, 0);

			gl.EnableVertexAttribArray(1);
			gl.VertexAttribFormat(1, 4, VertexAttribType.Float, false, GetFieldOffset(ref v, ref v.Colour));
			gl.VertexAttribBinding(1, 0);

			gl.EnableVertexAttribArray(2);
			gl.VertexAttribFormat(2, 2, VertexAttribType.Float, false, GetFieldOffset(ref v, ref v.Uv));
			gl.VertexAttribBinding(2, 0);

			gl.EnableVertexAttribArray(3);
			gl.VertexAttribIFormat(3, 1, VertexAttribIType.Int, GetFieldOffset(ref v, ref v.TPage));
			gl.VertexAttribBinding(3, 0);

			gl.EnableVertexAttribArray(4);
			gl.VertexAttribIFormat(4, 1, VertexAttribIType.Int, GetFieldOffset(ref v, ref v.Palette));
			gl.VertexAttribBinding(4, 0);
		}
		gl.BindVertexArray(0);

		gl.BindBuffer(BufferTargetARB.ArrayBuffer, 0);

		gl.Enable(EnableCap.Blend);
		gl.Disable(EnableCap.Multisample);
		gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
		gl.Enable(EnableCap.LineSmooth);
		gl.LineWidth(4);

		gl.DebugMessageCallback(DebugMessageCallback, null);

		TextureReplacer.Instance.Initialise(gl, cpuTPages);

		PsyQ.PsyQ.SetPrimProcessor(this);

		return true;
	}

	public void SetViewport(int x, int y, int w, int h) {
		winWidth = w;
		winHeight = h;

		var cfgMgr = ConfigManager.Instance;
		var scale = cfgMgr.RenderScale;

		var rtoH = (int)Math.Round(240 * scale);
		var rtoW = (int)Math.Round(rtoH * w / (float)h);

		if (rtoHeight != rtoH || rtoWidth != rtoW) {
			rtoHeight = rtoH;
			rtoWidth = rtoW;

			for (var i = 0; i < fbos.Length; i++) {
				gl.BindTexture(TextureTarget.Texture2D, rtos[i]);
				gl.TexImage2D(
					TextureTarget.Texture2D, 0, InternalFormat.Rgba8,
					(uint)rtoWidth, (uint)rtoHeight, 0, PixelFormat.Rgba, PixelType.UnsignedByte, null
				);

				gl.BindFramebuffer(FramebufferTarget.Framebuffer, fbos[i]);
				gl.Clear(ClearBufferMask.ColorBufferBit);
			}

			gl.BindTexture(TextureTarget.Texture2D, 0);
			gl.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
		}

		gl.Viewport(x, y, (uint)rtoWidth, (uint)rtoHeight);

		projectionMatrix = new(
			 2f / rtoWidth, 0, 0, 0,
			 0, -2f / rtoHeight, 0, 0,
			 0, 0, 1, 0,
			-1, 1, 0, 1
		);

		gl.BindBuffer(BufferTargetARB.UniformBuffer, uboProj);
		{
			gl.BufferSubData(BufferTargetARB.UniformBuffer, 0, (nuint)Unsafe.SizeOf<Mat4f>(), ref projectionMatrix);
		}
		gl.BindBuffer(BufferTargetARB.UniformBuffer, 0);


		scaleAndOffset[0] = scale;
		scaleAndOffset[1] = scale;
		scaleAndOffset[2] = cfgMgr.HalfRenderWidthDiff;

		gl.BindBuffer(BufferTargetARB.UniformBuffer, uboScaleAndOffset);
		{
			gl.BufferSubData(BufferTargetARB.UniformBuffer, 0, scaleAndOffset);
		}
		gl.BindBuffer(BufferTargetARB.UniformBuffer, 0);
	}

	public void LoadTexturePageData(ref PsyQ.RECT rect, ref Span<byte> data) {
		if (rect.X + rect.W > 1024
			|| rect.Y + rect.H > 512)
			return;

		gl.BindBuffer(BufferTargetARB.ShaderStorageBuffer, ssboTPages);

		var offset = rect.Y * 2048 + rect.X * sizeof(ushort);
		var w = rect.W * sizeof(ushort);
		var dataOffset = 0;

		for (int i = 0; i < rect.H; i++) {
			var row = data.Slice(dataOffset, w);

			gl.BufferSubData(BufferTargetARB.ShaderStorageBuffer, offset, row);
			row.CopyTo(cpuTPages.AsSpan(offset, w));

			offset += 2048;
			dataOffset += w;
		}

		gl.BindBuffer(BufferTargetARB.ShaderStorageBuffer, 0);
	}

	public void Begin() {
		commandQueue.Clear();

		framebufferIndex = BoF3.Render.CurrentEnvIndex;

		gl.BindFramebuffer(FramebufferTarget.Framebuffer, fbos[framebufferIndex]);
		gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
	}

	public void End() {
		FlushDrawCommands();

		gl.BindFramebuffer(FramebufferTarget.ReadFramebuffer, fbos[framebufferIndex]);
		gl.BindFramebuffer(FramebufferTarget.DrawFramebuffer, 0);
		{
			gl.BlitFramebuffer(
				0,
				0,
				rtoWidth,
				rtoHeight,
				0,
				0,
				winWidth,
				winHeight,
				ClearBufferMask.ColorBufferBit,
				BlitFramebufferFilter.Nearest
			);
		}
		gl.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
	}

	void FlushDrawCommands() {
		if (commandQueue.Count == 0)
			return;

		frameVerts.Clear();
		frameIndices.Clear();

		foreach (var cmd in commandQueue) {
			cmd.VertexOffset = frameVerts.Count;
			cmd.IndexOffset = frameIndices.Count;

			frameVerts.AddRange(cmd.Verts);
			frameIndices.AddRange(cmd.Indices);
		}

		gl.BindBuffer(BufferTargetARB.ArrayBuffer, vbo);
		{
			var data = CollectionsMarshal.AsSpan(frameVerts);

			gl.BufferData(
				BufferTargetARB.ArrayBuffer,
				(nuint)(frameVerts.Count * Unsafe.SizeOf<Vert>()),
				data,
				BufferUsageARB.StreamDraw
			);
		}
		gl.BindBuffer(BufferTargetARB.ArrayBuffer, 0);

		gl.BindBuffer(BufferTargetARB.CopyWriteBuffer, ebo);
		{
			var data = CollectionsMarshal.AsSpan(frameIndices);

			gl.BufferData(
				BufferTargetARB.CopyWriteBuffer,
				(nuint)(frameIndices.Count * sizeof(uint)),
				data,
				BufferUsageARB.StreamDraw
			);
		}
		gl.BindBuffer(BufferTargetARB.CopyWriteBuffer, 0);

		foreach (var cmd in commandQueue) {
			switch (cmd.Type) {
				case DrawCommandType.Psx:
				case DrawCommandType.Lines:
					psxShader.Use();
					psxShader.SetUniform(ShaderProgram.Uniforms.Dither, cmd.Dither ? 1 : 0);
					psxShader.SetUniform(
						ShaderProgram.Uniforms.TextureWindow,
						cmd.TextureWindow.X / 8,
						cmd.TextureWindow.Y / 8,
						31 - ((cmd.TextureWindow.W / 8) - 1),
						31 - ((cmd.TextureWindow.H / 8) - 1)
					);

					break;

				case DrawCommandType.ReplacedTexture:
					replacedTextureShader.Use();
					gl.BindTexture(TextureTarget.Texture2D, cmd.TextureId);

					break;

				case DrawCommandType.Text:
					textShader.Use();
					gl.BindTexture(TextureTarget.Texture2D, cmd.TextureId);

					break;
			}

			gl.BlendEquation(BlendEquationModeEXT.FuncAdd);
			gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

			if (cmd.Type == DrawCommandType.Psx) {
				psxShader.SetUniform(ShaderProgram.Uniforms.BlendMode, cmd.BlendMode);

				if (cmd.BlendEnabled) {
					// Pass 1 (opaque)
					gl.Disable(EnableCap.Blend);
					psxShader.SetUniform(ShaderProgram.Uniforms.Pass, 1);

					DrawElements(cmd);

					// Pass 2 (blended)
					gl.Enable(EnableCap.Blend);
					psxShader.SetUniform(ShaderProgram.Uniforms.Pass, 2);

					switch (cmd.BlendMode) {
						case 0:
							gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
							break;

						case 2:
							gl.BlendEquation(BlendEquationModeEXT.FuncReverseSubtract);
							gl.BlendFunc(BlendingFactor.One, BlendingFactor.One);
							break;

						case 1:
							gl.BlendFunc(BlendingFactor.One, BlendingFactor.One);
							break;

						case 3:
							gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.One);
							break;
					}

					DrawElements(cmd);
				} else {
					gl.Enable(EnableCap.Blend);
					gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
					psxShader.SetUniform(ShaderProgram.Uniforms.Pass, 0);

					DrawElements(cmd);
				}
			} else {
				if (cmd.Type == DrawCommandType.Lines)
					psxShader.SetUniform(ShaderProgram.Uniforms.Pass, 0);

				if (cmd.BlendEnabled && cmd.Type != DrawCommandType.ReplacedTexture) {
					gl.Enable(EnableCap.Blend);
					psxShader.SetUniform(ShaderProgram.Uniforms.BlendMode, cmd.BlendMode);

					switch (cmd.BlendMode) {
						case 0:
							gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
							break;

						case 2:
							gl.BlendEquation(BlendEquationModeEXT.FuncReverseSubtract);
							gl.BlendFunc(BlendingFactor.One, BlendingFactor.One);
							break;

						case 1:
							gl.BlendFunc(BlendingFactor.One, BlendingFactor.One);
							break;

						case 3:
							gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.One);
							break;
					}
				} else {
					if (cmd.Type == DrawCommandType.ReplacedTexture) {
						gl.Enable(EnableCap.Blend);

						switch (cmd.BlendMode) {
							case -1:
							case 0:
								gl.BlendFunc(BlendingFactor.One, BlendingFactor.OneMinusSrcAlpha);
								break;

							case 2:
								gl.BlendEquation(BlendEquationModeEXT.FuncReverseSubtract);
								gl.BlendFunc(BlendingFactor.One, BlendingFactor.One);
								break;

							case 1:
							case 3:
								gl.BlendFunc(BlendingFactor.One, BlendingFactor.One);
								break;
						}
					} else {
						gl.Disable(EnableCap.Blend);

						psxShader.SetUniform(ShaderProgram.Uniforms.BlendMode, -1);
					}
				}

				DrawElements(cmd);
			}

			ReturnDrawCommand(cmd);
		}

		commandQueue.Clear();
	}


	bool InitialiseShader(ShaderProgram shader, string vsName, string fsName) {
		try {
			shader.Compile(vsName, fsName);
		} catch (Exception e) {
			Console.WriteErrorLine(e.Message);

			return false;
		}

		shader.SetUniformBlockBuffer(ShaderProgram.Uniforms.ProjectionMatrix, 0, uboProj);
		shader.SetUniformBlockBuffer(ShaderProgram.Uniforms.ScaleAndOffset, 1, uboScaleAndOffset);

		return true;
	}

	bool InitialiseShaders() {
		if (!InitialiseShader(basicShader, "basic_shader.vs", "basic_shader.fs")
			|| !InitialiseShader(psxShader, "psx_shader.vs", "psx_shader.fs")
			|| !InitialiseShader(replacedTextureShader, "replaced_texture_shader.vs", "replaced_texture_shader.fs")
			|| !InitialiseShader(textShader, "text_shader.vs", "text_shader.fs"))
			return false;

		psxShader.SetShaderStorageBlockBuffer(ShaderProgram.Uniforms.TexturePages, 2, ssboTPages);

		return true;
	}

	bool LoadTexture(string filename, out uint textureId) {
		TextureImage image;

		try {
			image = TextureImage.Load($"NewData/Textures/{filename}");
		} catch (Exception) {
			Console.WriteErrorLine($"Failed to load image 'NewData/Textures/{filename}'");
			textureId = UInt32.MaxValue;

			return false;
		}

		var width = image.Width;
		var height = image.Height;
		textureId = gl.GenTexture();

		gl.BindTexture(TextureTarget.Texture2D, textureId);
		{
			gl.TexImage2D(
				TextureTarget.Texture2D,
				0,
				InternalFormat.Rgba,
				(uint)width,
				(uint)height,
				0,
				PixelFormat.Rgba,
				PixelType.UnsignedByte,
				image.Data.AsSpan()
			);

			gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)GLEnum.ClampToEdge);
			gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)GLEnum.ClampToEdge);
			gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
			gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)GLEnum.Linear);
		}
		gl.BindTexture(TextureTarget.Texture2D, 0);

		return true;
	}

	DrawCommand BorrowDrawCommand() {
		if (commandPool.Count == 0)
			return new();

		var c = commandPool.Peek();
		commandPool.Pop();

		return c;
	}

	void ReturnDrawCommand(DrawCommand c) {
		c.TextureId = 0;
		c.Verts.Clear();
		c.Indices.Clear();

		commandPool.Push(c);
	}

	DrawCommand CreateOrGetDrawCommand(
		DrawCommandType type, int textureId, bool blendEnabled, int blendMode, PsyQ.RECT textureWindow
	) {
		DrawCommand cmd;
		var dither = PsyQ.PsyQ.DrawEnv.Dtd;

		if (commandQueue.Count > 0) {
			var lastCmd = commandQueue[^1];

			var typeSame = lastCmd.Type == type;
			var abeSame = lastCmd.BlendEnabled == blendEnabled;
			var blendSame = lastCmd.BlendMode == blendMode;
			var twSame = lastCmd.TextureWindow == textureWindow;
			var texSame = lastCmd.TextureId == (uint)textureId;
			var typePsx = type == DrawCommandType.Psx;
			var typeText = type == DrawCommandType.Text;
			var typeRTex = type == DrawCommandType.ReplacedTexture;

			var psxMatch =
				typeSame && (typePsx || typeText) && !(typePsx && blendEnabled) && abeSame && blendSame && twSame;

			if (lastCmd.Dither == dither && (psxMatch || (typeSame && typeRTex && texSame && abeSame && blendSame)))
				cmd = lastCmd;
			else {
				cmd = BorrowDrawCommand();
				commandQueue.Add(cmd);
			}
		} else {
			cmd = BorrowDrawCommand();
			commandQueue.Add(cmd);
		}

		cmd.Type = type;
		cmd.TextureId = (uint)textureId;
		cmd.TextureWindow = PsyQ.PsyQ.DrawEnv.TextureWindow;
		cmd.BlendEnabled = blendEnabled;
		cmd.Dither = dither;
		cmd.BlendMode = blendMode;

		return cmd;
	}

	void DrawElements(DrawCommand cmd) {
		gl.BindVertexArray(vao);
		{
			if (cmd.Type == DrawCommandType.Lines) {
				gl.DrawElementsBaseVertex(
					PrimitiveType.LineStrip,
					(uint)cmd.Indices.Count,
					DrawElementsType.UnsignedInt,
					(void*)(cmd.IndexOffset * sizeof(uint)),
					cmd.VertexOffset
				);
			} else {
				gl.DrawElementsBaseVertex(
					PrimitiveType.Triangles,
					(uint)cmd.Indices.Count,
					DrawElementsType.UnsignedInt,
					(void*)(cmd.IndexOffset * sizeof(uint)),
					cmd.VertexOffset
				);
			}
		}
		gl.BindVertexArray(0);
	}


	static void DebugMessageCallback(
		GLEnum source, GLEnum type, int id, GLEnum severity, int length, nint message, nint userParam
	) {
		Console.WriteLine(Marshal.PtrToStringUTF8(message, length));
	}

	static void GetBlendAndAlpha<T>(ref T p, ushort tpage, out bool enabled, out int mode, out float alpha) {
		ref var prim = ref Unsafe.As<T, PsyQ.PRIM>(ref p);

		enabled = prim.Abe;
		mode = enabled ? (tpage >> 5) & 3 : -1;
		alpha = enabled
			? (mode == 0
				? 0.5f
				: mode == 3
				? 0.25f
				: 1f)
			: 1f;
	}

	static uint GetFieldOffset<T, U>(ref T origin, ref U target) where T : unmanaged where U : unmanaged
		=> (uint)Unsafe.ByteOffset(ref Unsafe.As<T, U>(ref origin), ref target);
}