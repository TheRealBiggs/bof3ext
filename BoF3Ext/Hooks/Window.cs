using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

using Silk.NET.Core.Loader;
using Silk.NET.Input;
using Silk.NET.Input.Glfw;
using Silk.NET.Maths;
using Silk.NET.OpenGL;
using Silk.NET.Windowing;
using Silk.NET.Windowing.Glfw;

using SilkWindow = Silk.NET.Windowing.Window;

namespace BoF3Ext.Hooks;


static class Window {
	static IWindow window = null!;
	static IInputContext? input;
	static GL? gl;
	static bool rendering = false;
	static int messageTimer = 0;
	static unsafe byte* messageBuffer = null;
	static BoF3.Render.TextColour messageColour;


	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
	static int WinMainHook(nint hInstance, nint hPrevInstance, nint lpCmdLine, int nShowCmd) {
		var windowSize = ConfigManager.Instance.WindowSize;

		var options = WindowOptions.Default with {
			Size = new(windowSize.Width, windowSize.Height),
			Title = "Breath of Fire III - OpenGL Renderer",
			FramesPerSecond = 30,
			UpdatesPerSecond = 1,
			Samples = 0,
			API = GraphicsAPI.Default with {
				Version = new(4, 3)
			},
			ShouldSwapAutomatically = false,
			VSync = false
		};

		SilkWindow.ShouldLoadFirstPartyPlatforms(false);
		InputWindowExtensions.ShouldLoadFirstPartyPlatforms(false);

		var resolver = (DefaultPathResolver)PathResolver.Default;

		resolver.Resolvers.Clear();
		resolver.Resolvers.Add(DefaultPathResolver.PassthroughResolver);
		resolver.Resolvers.Add(DefaultPathResolver.BaseDirectoryResolver);

		GlfwWindowing.RegisterPlatform();
		GlfwInput.RegisterPlatform();

		window = SilkWindow.Create(options);

		window.Load += OnLoad;
		window.Render += OnRender;
		window.FramebufferResize += OnFramebufferResize;
		window.FocusChanged += InputManager.Instance.SetFocused;

		window.Run();

		input?.Dispose();
		gl?.Dispose();
		window.Dispose();

		return 0;
	}


	static unsafe void OnLoad() {
		gl = GL.GetApi(window);
		input = window.CreateInput();
		input.Keyboards[0].KeyDown += OnKeyboardKeyDown;
		input.Keyboards[0].KeyUp += OnKeyboardKeyUp;

		var inputMgr = InputManager.Instance;

		inputMgr.Initialise(input);
		inputMgr.SetFocused(true);

		var renderer = Renderer.Instance;

		if (!renderer.Initialise(gl)) {
			window.Close();

			return;
		}

		renderer.SetViewport(0, 0, window.FramebufferSize.X, window.FramebufferSize.Y);

		if (!GlyphManager.Instance.GenerateCache(gl)) {
			window.Close();

			return;
		}

		BoF3.Render.InitGeom();
		BoF3.Render.SetGeomOffset(160, 120);
		BoF3.Render.SetGeomScreen(1000);

		BoF3.Audio.InitialiseAudio(window.Native!.Win32!.Value.Hwnd);

		var envs = BoF3.Render.Envs;

		SetDefDrawEnv(ref envs[0].Draw, 0, 0, 320, 240);
		SetDefDrawEnv(ref envs[1].Draw, 0, 240, 320, 240);

		BoF3.Render.ClearOTagR((nint)Unsafe.AsPointer(ref envs[0].OrderingTable), 8);
		envs[0].Draw.IsBg = true;
		envs[0].Draw.R = envs[0].Draw.G = envs[0].Draw.B = 0;

		BoF3.Render.ClearOTagR((nint)Unsafe.AsPointer(ref envs[1].OrderingTable), 8);
		envs[1].Draw.IsBg = true;
		envs[1].Draw.R = envs[1].Draw.G = envs[1].Draw.B = 0;

		BoF3.Render.CurrentEnvIndex = 0;
		BoF3.Render.CurrentEnvPointer = (nint)Unsafe.AsPointer(ref envs[0]);

		BoF3.Render.ResetPrimBuffers();

		BoF3.World.InitialiseModeStack();
		BoF3.World.SetGameMode(0, BoF3.World.GAMEMODE_FIRST);
	}

	static unsafe void OnRender(double delta) {
		if (rendering)
			return;

		rendering = true;

		UpdateInput();

		var renderer = Renderer.Instance;

		renderer.Begin();
		{
			ref var env = ref BoF3.Render.CurrentEnv;

			PutDrawEnv(ref env.Draw);

			BoF3.Render.LoadPalettes();
			BoF3.Render.LoadTextures();

			DrawOTag(ref env.OrderingTable[7]);
		}
		renderer.End();

		window.GLContext!.SwapBuffers();

		BoF3.Audio.UpdateAudio();

		BoF3.Render.CurrentEnvIndex ^= 1;

		ref var nextEnv = ref BoF3.Render.Envs[BoF3.Render.CurrentEnvIndex];

		BoF3.Render.CurrentEnvPointer = (nint)Unsafe.AsPointer(ref nextEnv);

		BoF3.Render.ClearOTagR((nint)Unsafe.AsPointer(ref nextEnv.OrderingTable), 8);
		BoF3.Render.ResetPrimBuffers();
		BoF3.Render.TextureBlockInfoCount = 0;

		BoF3.World.UpdateScheduler();

		if (messageTimer > 0) {
			BoF3.Render.DrawStringSmall(
				(short)(4 - ConfigManager.Instance.HalfRenderWidthDiff),
				4,
				messageColour,
				255,
				new BoF3.GameString(messageBuffer)
			);

			messageTimer--;
		} else if (messageBuffer != null) {
			NativeMemory.Free(messageBuffer);
			messageBuffer = null;
		}

		BoF3.Render.LinkPrimBuffers();

		BoF3.World.FrameCount++;

		rendering = false;
	}

	static void OnFramebufferResize(Vector2D<int> size) {
		if (size.X <= 0 || size.Y <= 0)
			return;

		var cfgMgr = ConfigManager.Instance;

		cfgMgr.WindowSize = new(size.X, size.Y);

		Patches.Widescreen.Update();

		BoF3.Render.TerrainRefreshCounter = 3;

		Renderer.Instance.SetViewport(0, 0, size.X, size.Y);
	}

	static void OnKeyboardKeyDown(IKeyboard keyboard, Key key, int keyCode) {
		if (key == Key.Enter && (keyboard.IsKeyPressed(Key.AltLeft) || keyboard.IsKeyPressed(Key.AltRight))) {
			window.WindowState = window.WindowState == WindowState.Fullscreen
				? WindowState.Normal
				: WindowState.Fullscreen;
#if DEBUG
		} else if (key == Key.F5) {
			TextManager.Instance.Initialise();
#endif
		} else if (key == Key.F10) {
			var size = window.FramebufferSize;
			var pixels = new byte[size.X * size.Y * 4];

			gl!.ReadBuffer(ReadBufferMode.Front);
			gl!.ReadPixels(0, 0, (uint)size.X, (uint)size.Y, PixelFormat.Rgba, PixelType.UnsignedByte, pixels.AsSpan());

			var stride = size.X * 4;
			byte[] row = new byte[stride];

			for (int y = 0; y < size.Y / 2; y++) {
				var top = pixels.AsSpan(y * stride, stride);
				var bottom = pixels.AsSpan((size.Y - y - 1) * stride, stride);

				top.CopyTo(row);
				bottom.CopyTo(top);
				row.AsSpan().CopyTo(bottom);
			}

			// Remove alpha
			for (int i = 3; i < pixels.Length; i += 4)
				pixels[i] = 255;

			if (!Directory.Exists("Screenshots"))
				Directory.CreateDirectory("Screenshots");

			var filename = $"Screenshots/{DateTime.Now:yyyy-MM-dd_HHmmss}.png";

			TextureImage.WritePng(filename, size.X, size.Y, pixels);

			DisplayTimedMessage($"Screenshot saved as {filename}", 30 * 5, BoF3.Render.TextColour.ChartreuseYellow);
		} else if (key == Key.ShiftLeft)
			window.FramesPerSecond = 90;
	}

	static void OnKeyboardKeyUp(IKeyboard keyboard, Key key, int keyCode) {
		if (key == Key.ShiftLeft)
			window.FramesPerSecond = 30;
	}


	static void SetDefDrawEnv(ref PsyQ.DRAWENV draw, short x, short y, short width, short height) {
		draw.Clip.X = x;
		draw.Clip.Y = y;
		draw.Clip.W = width;
		draw.Clip.H = height;

		draw.Dtd = true;
		draw.Dfe = true;

		draw.IsBg = false;
		draw.R = draw.G = draw.B = 0;

		draw.TextureWindow = new(0, 0, 256, 256);
	}

	static void UpdateInput() {
		var mappings = BoF3.Input.CurrentButtonMappings;
		mappings[(int)BoF3.Input.ButtonMappingId.Confirm] = mappings[(int)BoF3.Input.ButtonMappingId.Speak];
		mappings[(int)BoF3.Input.ButtonMappingId.Cancel] = mappings[(int)BoF3.Input.ButtonMappingId.Action];

		var inputMgr = InputManager.Instance;
		inputMgr.Update();

		BoF3.Input.HeldButtons = inputMgr.HeldButtons;
		BoF3.Input.PressedButtons = inputMgr.PressedButtons;
	}

	static void PutDrawEnv(ref PsyQ.DRAWENV draw) {
		ref var currentDraw = ref BoF3.Render.DrawEnv;

		if (currentDraw.R != draw.R || currentDraw.G != draw.G || currentDraw.B != draw.B)
			gl!.ClearColor(draw.R / 255.0f, draw.G / 255.0f, draw.B / 255.0f, 1);

		currentDraw = draw;
	}

	static unsafe void DrawOTag(ref nint orderingTable) {
		ref var env = ref BoF3.Render.DrawEnv;

		if (!env.Dfe)
			return;

		var renderer = Renderer.Instance;
		var address = orderingTable;

		while (address != -1) {
			var terrain = TerrainManager.Instance.IsTerrainPrim((nuint)address);

			if (!terrain && ((nuint)address & 0xFF000000) != 0) {
				address = (nint)((nuint)address & 0xFFFFFF);
			} else if ((nuint)address < 0x9037C0 || (nuint)address >= 0x903800) {
				ref var prim = ref Unsafe.AsRef<PsyQ.PRIM>((void*)address);
				var command = (PsyQ.PrimType)(prim.Value >> 2);

				switch (command) {
					case PsyQ.PrimType.Poly_F3:
						renderer.Process_POLY_F3(ref prim.As<PsyQ.POLY_F3>());
						break;

					case PsyQ.PrimType.Poly_FT3:
						renderer.Process_POLY_FT3(ref prim.As<PsyQ.POLY_FT3>());
						break;

					case PsyQ.PrimType.Poly_F4:
						renderer.Process_POLY_F4(ref prim.As<PsyQ.POLY_F4>());
						break;

					case PsyQ.PrimType.Poly_FT4:
						renderer.Process_POLY_FT4(ref prim.As<PsyQ.POLY_FT4>());
						break;

					case PsyQ.PrimType.Poly_G3:
						renderer.Process_POLY_G3(ref prim.As<PsyQ.POLY_G3>());
						break;

					case PsyQ.PrimType.Poly_GT3:
						renderer.Process_POLY_GT3(ref prim.As<PsyQ.POLY_GT3>());
						break;

					case PsyQ.PrimType.Poly_G4:
						renderer.Process_POLY_G4(ref prim.As<PsyQ.POLY_G4>());
						break;

					case PsyQ.PrimType.Poly_GT4:
						renderer.Process_POLY_GT4(ref prim.As<PsyQ.POLY_GT4>());
						break;

					case PsyQ.PrimType.Line_F2:
						renderer.Process_LINE_F(ref prim.As<PsyQ.LINE_F2>(), 1);
						break;

					case PsyQ.PrimType.Line_F3:
						renderer.Process_LINE_F(ref prim.As<PsyQ.LINE_F2>(), 2);
						break;

					case PsyQ.PrimType.Line_F4:
						renderer.Process_LINE_F(ref prim.As<PsyQ.LINE_F2>(), 3);
						break;

					case PsyQ.PrimType.Line_G2:
						renderer.Process_LINE_G(ref prim.As<PsyQ.LINE_G2>(), 1);
						break;

					case PsyQ.PrimType.Line_G3:
						renderer.Process_LINE_G(ref prim.As<PsyQ.LINE_G2>(), 2);
						break;

					case PsyQ.PrimType.Line_G4:
						renderer.Process_LINE_G(ref prim.As<PsyQ.LINE_G2>(), 3);
						break;

					case PsyQ.PrimType.Tile:
						renderer.Process_TILE(ref prim.As<PsyQ.TILE>());
						break;

					case PsyQ.PrimType.Sprt:
						renderer.Process_SPRT(ref prim.As<PsyQ.SPRT>());
						break;

					case PsyQ.PrimType.Tile_1:
						renderer.Process_TILE_1(ref prim.As<PsyQ.TILE_1>());
						break;

					case PsyQ.PrimType.Pc_Glyph:
						renderer.Process_PC_GLYPH(ref prim.As<PsyQ.PC_GLYPH>());
						break;

					case PsyQ.PrimType.Tile_8:
						renderer.Process_TILE_8(ref prim.As<PsyQ.TILE_8>());
						break;

					case PsyQ.PrimType.Sprt_8:
						renderer.Process_SPRT_8(ref prim.As<PsyQ.SPRT_8>());
						break;

					case PsyQ.PrimType.Tile_16:
						renderer.Process_TILE_16(ref prim.As<PsyQ.TILE_16>());
						break;

					case PsyQ.PrimType.Sprt_16:
						renderer.Process_SPRT_16(ref prim.As<PsyQ.SPRT_16>());
						break;

					case PsyQ.PrimType.Pc_Sprite:
						renderer.Process_PC_SPRITE(ref prim.As<PsyQ.PC_SPRITE>());
						break;

					case PsyQ.PrimType.Pc_Dr_ModeTWin_1:
					case PsyQ.PrimType.Pc_Dr_ModeTWin_2: {
						ref var p = ref prim.As<PsyQ.PC_DR_MODETWIN>();

						env.Dfe = (p.Flags & PsyQ.SetDrawEnvFlags.AllowDraw) != 0;
						env.Dtd = (p.Flags & PsyQ.SetDrawEnvFlags.EnableDither) != 0;
						env.TPage = p.TPage;

						if (p.rect != null)
							env.TextureWindow = *p.rect;

						break;
					}

					case PsyQ.PrimType.Pc_MoveImage:
						renderer.Process_PC_MOVEIMAGE(ref prim.As<PsyQ.PC_MOVEIMAGE>());
						break;

					case PsyQ.PrimType.Pc_Dr_TWin: {
						ref var p = ref prim.As<PsyQ.PC_DR_MODETWIN>();

						env.TextureWindow = *p.rect;

						break;
					}

					case PsyQ.PrimType.Gl_TextureFrame:
						renderer.Process_GL_TEXTUREFRAME(ref prim.As<PsyQ.GL_TEXTUREFRAME>());
						break;

					default:
#if DEBUG
						if (prim.Value != 0 && prim.Value != 0x80) {
							var tag = (nuint)prim.Tag;
							var cmd = (byte)command;

							Console.WriteLine(
								$"prim={address:X8} tag={tag:X8} value={prim.Value:X2} command={cmd} terrain={terrain}"
							);
						}
#endif
						break;
				}
			}

			address = Unsafe.Read<nint>((void*)address);
		}
	}

	static unsafe void DisplayTimedMessage(string message, int frameCount, BoF3.Render.TextColour colour = BoF3.Render.TextColour.White) {
		if (messageBuffer != null) {
			NativeMemory.Free(messageBuffer);
			messageBuffer = null;
		}

		messageBuffer = (byte*)NativeMemory.Alloc((nuint)(message.Length + 1));
		Encoding.ASCII.GetBytes(message.AsSpan(), new Span<byte>(messageBuffer, message.Length));
		messageBuffer[message.Length] = 0;

		messageTimer = frameCount;
		messageColour = colour;
	}


	public static unsafe void Enable() {
		BoF3.Window.HookWinMain(&WinMainHook);
	}
}