using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoF3Ext.Hooks;


static class Overworld {
	public static nint LocationPanelActor;


	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void UpdateLocationPanelHook() {
		LocationPanelActor = (nint)Unsafe.AsPointer(ref BoF3.World.CurrentActor);

		BoF3.Overworld.OriginalUpdateLocationPanel();
	}


	public static unsafe void Enable() {
		BoF3.Overworld.HookUpdateLocationPanel(&UpdateLocationPanelHook);
	}
}