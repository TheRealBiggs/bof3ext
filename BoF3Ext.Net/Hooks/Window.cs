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
	enum MessageColour {
		White,
		PeriwinkleBlue,
		LightRed,
		SkyBlue,
		PineappleYellow,
		Pink,
		Green,
		StoneGrey,
		Gainsboro,
		SlateBlue = 10,
		LightGrey,
		ChartreuseYellow,
		LightBlue,
		Lead,
		Black
	}


	static IWindow window = null!;
	static IInputContext? input;
	static GL? gl;
	static bool rendering = false;
	static int messageTimer = 0;
	static unsafe byte* messageBuffer = null;
	static MessageColour messageColour;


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

		Game.Render.InitGeom();
		Game.Render.SetGeomOffset(160, 120);
		Game.Render.SetGeomScreen(1000);

		Game.Audio.InitialiseAudio(window.Native!.Win32!.Value.Hwnd);

		var envs = Game.Render.Envs;

		SetDefDrawEnv(ref envs[0].Draw, 0, 0, 320, 240);
		SetDefDrawEnv(ref envs[1].Draw, 0, 240, 320, 240);

		Game.Render.ClearOTagR((nint)Unsafe.AsPointer(ref envs[0].OrderingTable), 8);
		envs[0].Draw.IsBg = true;
		envs[0].Draw.R = envs[0].Draw.G = envs[0].Draw.B = 0;

		Game.Render.ClearOTagR((nint)Unsafe.AsPointer(ref envs[1].OrderingTable), 8);
		envs[1].Draw.IsBg = true;
		envs[1].Draw.R = envs[1].Draw.G = envs[1].Draw.B = 0;

		Game.Render.CurrentEnvIndex = 0;
		Game.Render.CurrentEnvPointer = (nint)Unsafe.AsPointer(ref envs[0]);

		Game.Render.ResetPrimBuffers();

		Game.World.InitialiseModeStack();
		Game.World.SetGameMode(0, Game.World.GAMEMODE_FIRST);
	}

	static unsafe void OnRender(double delta) {
		if (rendering)
			return;

		rendering = true;

		UpdateInput();

		var renderer = Renderer.Instance;

		renderer.Begin();
		{
			ref var env = ref Game.Render.CurrentEnv;

			PutDrawEnv(ref env.Draw);

			Game.Render.LoadPalettes();
			Game.Render.LoadTextures();

			DrawOTag(ref env.OrderingTable[7]);
		}
		renderer.End();

		window.GLContext!.SwapBuffers();

		Game.Audio.UpdateAudio();

		Game.Render.CurrentEnvIndex ^= 1;

		ref var nextEnv = ref Game.Render.Envs[Game.Render.CurrentEnvIndex];

		Game.Render.CurrentEnvPointer = (nint)Unsafe.AsPointer(ref nextEnv);

		Game.Render.ClearOTagR((nint)Unsafe.AsPointer(ref nextEnv.OrderingTable), 8);
		Game.Render.ResetPrimBuffers();
		Game.Render.TextureBlockInfoCount = 0;

		Game.World.UpdateScheduler();

		if (messageTimer > 0) {
			Game.Render.DrawStringSmall(
				(short)(4 - ConfigManager.Instance.HalfRenderWidthDiff),
				4,
				(byte)messageColour,
				255,
				new GameString(messageBuffer)
			);

			messageTimer--;
		} else if (messageBuffer != null) {
			NativeMemory.Free(messageBuffer);
			messageBuffer = null;
		}

		Game.Render.LinkPrimBuffers();

		Game.World.FrameCount++;

		rendering = false;
	}

	static void OnFramebufferResize(Vector2D<int> size) {
		if (size.X <= 0 || size.Y <= 0)
			return;

		var cfgMgr = ConfigManager.Instance;

		var scale = size.Y / 240.0f;

		cfgMgr.WindowSize = new(size.X, size.Y);
		cfgMgr.RenderScale = scale;

		Patches.Widescreen.Update();

		Game.Render.TerrainRefreshCounter = 3;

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

			DisplayTimedMessage($"Screenshot saved as {filename}", 30 * 5, MessageColour.ChartreuseYellow);
		} else if (key == Key.ShiftLeft)
			window.FramesPerSecond = 90;
	}

	static void OnKeyboardKeyUp(IKeyboard keyboard, Key key, int keyCode) {
		if (key == Key.ShiftLeft)
			window.FramesPerSecond = 30;
	}


	static void SetDefDrawEnv(ref Game.Render.DRAWENV draw, short x, short y, short width, short height) {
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
		var mappings = Game.Input.CurrentButtonMappings;
		mappings[(int)Game.Input.ButtonMappingId.Confirm] = mappings[(int)Game.Input.ButtonMappingId.Speak];
		mappings[(int)Game.Input.ButtonMappingId.Cancel] = mappings[(int)Game.Input.ButtonMappingId.Action];

		var inputMgr = InputManager.Instance;
		inputMgr.Update();

		Game.Input.HeldButtons = inputMgr.HeldButtons;
		Game.Input.PressedButtons = inputMgr.PressedButtons;
	}

	static void PutDrawEnv(ref Game.Render.DRAWENV draw) {
		ref var currentDraw = ref Game.Render.DrawEnv;

		if (currentDraw.R != draw.R || currentDraw.G != draw.G || currentDraw.B != draw.B)
			gl!.ClearColor(draw.R / 255.0f, draw.G / 255.0f, draw.B / 255.0f, 1);

		currentDraw = draw;
	}

	static unsafe void DrawOTag(ref nint orderingTable) {
		ref var env = ref Game.Render.DrawEnv;

		if (!env.Dfe)
			return;

		var renderer = Renderer.Instance;
		var address = orderingTable;

		while (address != -1) {
			var terrain = TerrainManager.Instance.IsTerrainPrim((nuint)address);

			if (!terrain && ((nuint)address & 0xFF000000) != 0) {
				address = (nint)((nuint)address & 0xFFFFFF);
			} else if ((nuint)address < 0x9037C0 || (nuint)address >= 0x903800) {
				ref var prim = ref Unsafe.AsRef<Game.Render.PrimBase>((void*)address);
				var command = (Game.Render.PrimType)(prim.Value >> 2);

				switch (command) {
					case Game.Render.PrimType.Poly_F3:
						renderer.Process_POLY_F3(ref prim.As<Game.Render.POLY_F3>());
						break;

					case Game.Render.PrimType.Poly_FT3:
						renderer.Process_POLY_FT3(ref prim.As<Game.Render.POLY_FT3>());
						break;

					case Game.Render.PrimType.Poly_F4:
						renderer.Process_POLY_F4(ref prim.As<Game.Render.POLY_F4>());
						break;

					case Game.Render.PrimType.Poly_FT4:
						renderer.Process_POLY_FT4(ref prim.As<Game.Render.POLY_FT4>());
						break;

					case Game.Render.PrimType.Poly_G3:
						renderer.Process_POLY_G3(ref prim.As<Game.Render.POLY_G3>());
						break;

					case Game.Render.PrimType.Poly_GT3:
						renderer.Process_POLY_GT3(ref prim.As<Game.Render.POLY_GT3>());
						break;

					case Game.Render.PrimType.Poly_G4:
						renderer.Process_POLY_G4(ref prim.As<Game.Render.POLY_G4>());
						break;

					case Game.Render.PrimType.Poly_GT4:
						renderer.Process_POLY_GT4(ref prim.As<Game.Render.POLY_GT4>());
						break;

					case Game.Render.PrimType.Line_F2:
						renderer.Process_LINE_F(ref prim.As<Game.Render.LINE_F2>(), 1);
						break;

					case Game.Render.PrimType.Line_F3:
						renderer.Process_LINE_F(ref prim.As<Game.Render.LINE_F2>(), 2);
						break;

					case Game.Render.PrimType.Line_F4:
						renderer.Process_LINE_F(ref prim.As<Game.Render.LINE_F2>(), 3);
						break;

					case Game.Render.PrimType.Line_G2:
						renderer.Process_LINE_G(ref prim.As<Game.Render.LINE_G2>(), 1);
						break;

					case Game.Render.PrimType.Line_G3:
						renderer.Process_LINE_G(ref prim.As<Game.Render.LINE_G2>(), 2);
						break;

					case Game.Render.PrimType.Line_G4:
						renderer.Process_LINE_G(ref prim.As<Game.Render.LINE_G2>(), 3);
						break;

					case Game.Render.PrimType.Tile:
						renderer.Process_TILE(ref prim.As<Game.Render.TILE>());
						break;

					case Game.Render.PrimType.Sprt:
						renderer.Process_SPRT(ref prim.As<Game.Render.SPRT>());
						break;

					case Game.Render.PrimType.Tile_1:
						renderer.Process_TILE_1(ref prim.As<Game.Render.TILE_1>());
						break;

					case Game.Render.PrimType.TextGlyph:
						renderer.ProcessPrim_TextGlyph(ref prim.As<Game.Render.Prim_TextGlyph>());
						break;

					case Game.Render.PrimType.Tile_8:
						renderer.Process_TILE_8(ref prim.As<Game.Render.TILE_8>());
						break;

					case Game.Render.PrimType.Sprt_8:
						renderer.Process_SPRT_8(ref prim.As<Game.Render.SPRT_8>());
						break;

					case Game.Render.PrimType.Tile_16:
						renderer.Process_TILE_16(ref prim.As<Game.Render.TILE_16>());
						break;

					case Game.Render.PrimType.Sprt_16:
						renderer.Process_SPRT_16(ref prim.As<Game.Render.SPRT_16>());
						break;

					case Game.Render.PrimType.Sprite:
						renderer.ProcessPrim_Sprite(ref prim.As<Game.Render.Prim_Sprite>());
						break;

					case Game.Render.PrimType.Dr_ModeTWin_1:
					case Game.Render.PrimType.Dr_ModeTWin_2: {
						ref var p = ref prim.As<Game.Render.DR_MODETWIN>();

						env.Dfe = (p.Flags & Game.Render.SetDrawEnvFlags.AllowDraw) != 0;
						env.Dtd = (p.Flags & Game.Render.SetDrawEnvFlags.EnableDither) != 0;
						env.TPage = p.TPage;

						if (p.rect != null)
							env.TextureWindow = *p.rect;

						break;
					}

					case Game.Render.PrimType.MoveImage_2:
						renderer.ProcessPrim_MOVEIMAGE_2(ref prim.As<Game.Render.MOVEIMAGE_2>());
						break;

					case Game.Render.PrimType.Dr_TWin_2: {
						ref var p = ref prim.As<Game.Render.DR_MODETWIN>();

						env.TextureWindow = *p.rect;

						break;
					}

					case Game.Render.PrimType.EnableTextureAlpha:
						// This doesn't seem to be used at all
						break;

					case Game.Render.PrimType.GlTextureFrame:
						renderer.ProcessPrim_GlTextureFrame(ref prim.As<Game.Render.Prim_GlTextureFrame>());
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

	static unsafe void DisplayTimedMessage(string message, int frameCount, MessageColour colour = MessageColour.White) {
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
		Game.Window.HookWinMain(&WinMainHook);
	}
}