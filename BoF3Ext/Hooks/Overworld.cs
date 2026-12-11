using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoF3Ext.Hooks;


static class Overworld {
	public static nint LocationPanelActor;


	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void UpdateLocationPanel_Area016Hook() {
		LocationPanelActor = (nint)Unsafe.AsPointer(ref BoF3.World.CurrentActor);

		BoF3.Overworld.OriginalUpdateLocationPanel_Area016();
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void UpdateLocationPanel_Area033Hook() {
		LocationPanelActor = (nint)Unsafe.AsPointer(ref BoF3.World.CurrentActor);

		BoF3.Overworld.OriginalUpdateLocationPanel_Area033();
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void UpdateLocationPanel_Area045Hook() {
		LocationPanelActor = (nint)Unsafe.AsPointer(ref BoF3.World.CurrentActor);

		BoF3.Overworld.OriginalUpdateLocationPanel_Area045();
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void UpdateLocationPanel_Area065Hook() {
		LocationPanelActor = (nint)Unsafe.AsPointer(ref BoF3.World.CurrentActor);

		BoF3.Overworld.OriginalUpdateLocationPanel_Area065();
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void UpdateLocationPanel_Area087Hook() {
		LocationPanelActor = (nint)Unsafe.AsPointer(ref BoF3.World.CurrentActor);

		BoF3.Overworld.OriginalUpdateLocationPanel_Area087();
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void UpdateLocationPanel_Area088Hook() {
		LocationPanelActor = (nint)Unsafe.AsPointer(ref BoF3.World.CurrentActor);

		BoF3.Overworld.OriginalUpdateLocationPanel_Area088();
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void UpdateLocationPanel_UnknownHook() {
		LocationPanelActor = (nint)Unsafe.AsPointer(ref BoF3.World.CurrentActor);

		BoF3.Overworld.OriginalUpdateLocationPanel_Unknown();
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void UpdateLocationPanel_Area115Hook() {
		LocationPanelActor = (nint)Unsafe.AsPointer(ref BoF3.World.CurrentActor);

		BoF3.Overworld.OriginalUpdateLocationPanel_Area115();
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void UpdateLocationPanel_Area121Hook() {
		LocationPanelActor = (nint)Unsafe.AsPointer(ref BoF3.World.CurrentActor);

		BoF3.Overworld.OriginalUpdateLocationPanel_Area121();
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void UpdateLocationPanel_Area151Hook() {
		LocationPanelActor = (nint)Unsafe.AsPointer(ref BoF3.World.CurrentActor);

		BoF3.Overworld.OriginalUpdateLocationPanel_Area151();
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void UpdateLocationPanel_Area152Hook() {
		LocationPanelActor = (nint)Unsafe.AsPointer(ref BoF3.World.CurrentActor);

		BoF3.Overworld.OriginalUpdateLocationPanel_Area152();
	}


	public static unsafe void Enable() {
		BoF3.Overworld.HookUpdateLocationPanel_Area016(&UpdateLocationPanel_Area016Hook);
		BoF3.Overworld.HookUpdateLocationPanel_Area033(&UpdateLocationPanel_Area033Hook);
		BoF3.Overworld.HookUpdateLocationPanel_Area045(&UpdateLocationPanel_Area045Hook);
		BoF3.Overworld.HookUpdateLocationPanel_Area065(&UpdateLocationPanel_Area065Hook);
		BoF3.Overworld.HookUpdateLocationPanel_Area087(&UpdateLocationPanel_Area087Hook);
		BoF3.Overworld.HookUpdateLocationPanel_Area088(&UpdateLocationPanel_Area088Hook);
		BoF3.Overworld.HookUpdateLocationPanel_Unknown(&UpdateLocationPanel_UnknownHook);
		BoF3.Overworld.HookUpdateLocationPanel_Area115(&UpdateLocationPanel_Area115Hook);
		BoF3.Overworld.HookUpdateLocationPanel_Area121(&UpdateLocationPanel_Area121Hook);
		BoF3.Overworld.HookUpdateLocationPanel_Area151(&UpdateLocationPanel_Area151Hook);
		BoF3.Overworld.HookUpdateLocationPanel_Area152(&UpdateLocationPanel_Area152Hook);
	}
}
