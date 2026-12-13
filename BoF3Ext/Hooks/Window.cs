using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoF3Ext.Hooks;


static class Window {
	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
	static int WinMainHook(nint hInstance, nint hPrevInstance, nint lpCmdLine, int nShowCmd) {
		using var win = GameWindow.Instance;
		win.Run();

		Audio.Dispose();

		return 0;
	}


	public static unsafe void Enable() {
		BoF3.Window.HookWinMain(&WinMainHook);
	}
}