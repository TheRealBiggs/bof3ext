using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

using Silk.NET.Core.Loader;
using Silk.NET.Input;
using Silk.NET.Input.Glfw;
using Silk.NET.Maths;
using Silk.NET.OpenGL;
using Silk.NET.Windowing;
using Silk.NET.Windowing.Glfw;

using BoF3Ext.Wrappers;

namespace BoF3Ext;


class GameWindow : Singleton<GameWindow>, IDisposable {
	readonly IWindow window;

	IInputContext input = null!;
	GL gl = null!;
	bool rendering = false;
	bool movingOrResizing = false;
	nint windowHandle;
	nint frameTimer;
	Vector2D<int>? pendingResize;
	int framesPerSecond = 30;
	int messageTimer = 0;
	unsafe byte* messageBuffer = null;
	unsafe byte* modeStacks = null;
	BoF3.Render.TextColour messageColour;


	public GameWindow() {
		var size = ConfigManager.Instance.WindowSize;

		var options = WindowOptions.Default with {
			Size = new(size.Width, size.Height),
			Title = "Breath of Fire III",
			FramesPerSecond = 0,
			UpdatesPerSecond = 1,
			Samples = 0,
			API = GraphicsAPI.Default with {
				Version = new(4, 3)
			},
			ShouldSwapAutomatically = false,
			VSync = false
		};

		if (ConfigManager.Instance.WindowIsFullscreen)
			options.WindowState = WindowState.Fullscreen;

		Window.ShouldLoadFirstPartyPlatforms(false);
		InputWindowExtensions.ShouldLoadFirstPartyPlatforms(false);

		var resolver = (DefaultPathResolver)PathResolver.Default;

		resolver.Resolvers.Clear();
		resolver.Resolvers.Add(DefaultPathResolver.PassthroughResolver);
		resolver.Resolvers.Add(DefaultPathResolver.BaseDirectoryResolver);

		GlfwWindowing.RegisterPlatform();
		GlfwInput.RegisterPlatform();

		window = Window.Create(options);

		window.Load += OnLoad;
		window.Render += OnRender;
		window.FramebufferResize += OnFramebufferResize;
		window.FocusChanged += InputManager.Instance.SetFocused;
	}

	public void Run() {
		window.Initialize();

		frameTimer = Win32.CreateWaitableTimerExW(0, 0, 0x00000002, 0x00100002);

		var frequency = (double)Stopwatch.Frequency;
		var nextFrame = (double)Stopwatch.GetTimestamp();

		window.Run(() => {
			window.DoEvents();

			if (window.IsClosing)
				return;

			window.DoUpdate();

			if (window.IsClosing)
				return;

			window.DoRender();

			nextFrame += frequency / framesPerSecond;

			var now = Stopwatch.GetTimestamp();

			if (now >= nextFrame)
				nextFrame = now;

			while (!window.IsClosing) {
				var remaining = (nextFrame - Stopwatch.GetTimestamp()) / frequency;

				if (remaining <= 0)
					break;

				if (remaining > 0.002 && frameTimer != 0) {
					var dueTime = -(long)((remaining - 0.002) * 10000000);

					if (Win32.SetWaitableTimerEx(frameTimer, in dueTime, 0, 0, 0, 0, 0))
						Win32.WaitForSingleObject(frameTimer, UInt32.MaxValue);

				} else {
					Thread.SpinWait(64);
				}
			}
		});

		window.DoEvents();
		window.Reset();
	}

	public unsafe void Dispose() {
		if (frameTimer != 0) {
			Win32.CloseHandle(frameTimer);
			frameTimer = 0;
		}

		if (windowHandle != 0) {
			Win32.RemoveWindowSubclass(windowHandle, &WindowSubclassProc, 0);
			windowHandle = 0;
		}

		input.Dispose();
		gl.Dispose();
		window.Dispose();

		if (modeStacks != null) {
			BoF3.World.ModeStackBase = 0;
			NativeMemory.Free(modeStacks);
			modeStacks = null;
		}
	}


	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
	static nint WindowSubclassProc(
		nint window, uint message, nuint wParam, nint lParam, nuint id, nuint data
	) {
		var gameWindow = Instance;

		if (message == 0x0231 && !gameWindow.movingOrResizing) {
			gameWindow.movingOrResizing = true;
			AudioManager.Instance.Pause();
		} else if (message == 0x0232 && gameWindow.movingOrResizing) {
			AudioManager.Instance.Resume();
			gameWindow.movingOrResizing = false;
		}

		return Win32.DefSubclassProc(window, message, wParam, lParam);
	}


	unsafe void OnLoad() {
		GlfwWindowing.GetExistingApi(window)!.SetWindowRefreshCallback(GlfwWindowing.GetHandle(window), null);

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

		OnFramebufferResize(window.FramebufferSize);
		ApplyPendingResize();

		if (!GlyphManager.Instance.GenerateCache(gl)) {
			window.Close();

			return;
		}

		PsyQ.PsyQ.InitGeom();
		PsyQ.PsyQ.SetGeomOffset(160, 120);
		PsyQ.PsyQ.SetGeomScreen(1000);

		if (!AudioManager.Instance.Initialise()) {
			window.Close();

			return;
		}

		windowHandle = window.Native!.Win32!.Value.Hwnd;

		if (!Win32.SetWindowSubclass(windowHandle, &WindowSubclassProc, 0, 0)) {
			windowHandle = 0;
			window.Close();

			return;
		}

		var envs = BoF3.Render.Envs;

		PsyQ.PsyQ.SetDefDrawEnv(ref envs[0].Draw, 0, 0, 320, 240);
		PsyQ.PsyQ.SetDefDrawEnv(ref envs[1].Draw, 0, 240, 320, 240);

		PsyQ.PsyQ.ClearOTagR((nint)Unsafe.AsPointer(ref envs[0].OrderingTable), 8);
		envs[0].Draw.IsBg = true;
		envs[0].Draw.R = envs[0].Draw.G = envs[0].Draw.B = 0;

		PsyQ.PsyQ.ClearOTagR((nint)Unsafe.AsPointer(ref envs[1].OrderingTable), 8);
		envs[1].Draw.IsBg = true;
		envs[1].Draw.R = envs[1].Draw.G = envs[1].Draw.B = 0;

		BoF3.Render.CurrentEnvIndex = 0;
		BoF3.Render.CurrentEnvPointer = (nint)Unsafe.AsPointer(ref envs[0]);

		BoF3.Render.ResetPrimBuffers();

		modeStacks = (byte*)NativeMemory.AllocZeroed(0x10000);
		BoF3.World.ModeStackBase = (nint)(modeStacks + 0x10000);
		BoF3.World.SetGameMode(0, BoF3.World.GAMEMODE_FIRST);
	}

	unsafe void OnRender(double delta) {
		if (rendering || movingOrResizing)
			return;

		rendering = true;

		ApplyPendingResize();

		// Update input
		var mappings = BoF3.Input.CurrentButtonMappings;
		mappings[(int)BoF3.Input.ButtonMappingId.Confirm] = mappings[(int)BoF3.Input.ButtonMappingId.Speak];
		mappings[(int)BoF3.Input.ButtonMappingId.Cancel] = mappings[(int)BoF3.Input.ButtonMappingId.Action];

		var inputMgr = InputManager.Instance;
		inputMgr.Update();

		BoF3.Input.HeldButtons = inputMgr.HeldButtons;
		BoF3.Input.PressedButtons = inputMgr.PressedButtons;

		var renderer = Renderer.Instance;

		renderer.Begin();
		{
			ref var env = ref BoF3.Render.CurrentEnv;

			PutDrawEnv(ref env.Draw);

			BoF3.Render.LoadPalettes();
			BoF3.Render.LoadTextures();

			PsyQ.PsyQ.DrawOTag(ref env.OrderingTable[7]);
		}
		renderer.End();

		window.GLContext!.SwapBuffers();

		Hooks.Audio.Update();

		BoF3.Render.CurrentEnvIndex ^= 1;

		ref var nextEnv = ref BoF3.Render.Envs[BoF3.Render.CurrentEnvIndex];

		BoF3.Render.CurrentEnvPointer = (nint)Unsafe.AsPointer(ref nextEnv);

		PsyQ.PsyQ.ClearOTagR((nint)Unsafe.AsPointer(ref nextEnv.OrderingTable), 8);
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

	void OnFramebufferResize(Vector2D<int> size) {
		if (size.X <= 0 || size.Y <= 0)
			return;

		pendingResize = size;
	}

	void OnKeyboardKeyDown(IKeyboard keyboard, Key key, int keyCode) {
		if (key == Key.Enter && (keyboard.IsKeyPressed(Key.AltLeft) || keyboard.IsKeyPressed(Key.AltRight))) {
			window.WindowState = window.WindowState == WindowState.Fullscreen
				? WindowState.Normal
				: WindowState.Fullscreen;

			input.Mice[0].Cursor.CursorMode = window.WindowState == WindowState.Fullscreen
				? CursorMode.Hidden
				: CursorMode.Normal;
#if DEBUG
		} else if (key == Key.F5) {
			TextManager.Instance.Initialise();
#endif
		} else if (key == Key.F10) {
			var size = window.FramebufferSize;
			var pixels = new byte[size.X * size.Y * 4];

			gl.ReadBuffer(ReadBufferMode.Front);
			gl.ReadPixels(0, 0, (uint)size.X, (uint)size.Y, PixelFormat.Rgba, PixelType.UnsignedByte, pixels.AsSpan());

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
			framesPerSecond = 90;
	}

	void OnKeyboardKeyUp(IKeyboard keyboard, Key key, int keyCode) {
		if (key == Key.ShiftLeft)
			framesPerSecond = 30;
	}


	void PutDrawEnv(ref PsyQ.DRAWENV draw) {
		ref var currentDraw = ref PsyQ.PsyQ.DrawEnv;

		if (currentDraw.R != draw.R || currentDraw.G != draw.G || currentDraw.B != draw.B)
			gl.ClearColor(draw.R / 255.0f, draw.G / 255.0f, draw.B / 255.0f, 1);

		currentDraw = draw;
	}

	unsafe void DisplayTimedMessage(string message, int frameCount, BoF3.Render.TextColour colour = BoF3.Render.TextColour.White) {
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

	void ApplyPendingResize() {
		if (pendingResize is not { } size)
			return;

		pendingResize = null;

		var cfgMgr = ConfigManager.Instance;

		cfgMgr.WindowSize = new(size.X, size.Y);

		Patches.Widescreen.Update();

		BoF3.Render.TerrainRefreshCounter = 3;

		Renderer.Instance.SetViewport(0, 0, size.X, size.Y);
	}
}