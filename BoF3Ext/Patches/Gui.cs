using System;
using System.Runtime.CompilerServices;

namespace BoF3Ext.Patches; 


static partial class Gui {
	public static void Apply() {
		// Redirect other areas' compass panels to shared implementation
		ReadOnlySpan<nuint> COMPASS_PANEL_FUNCTIONS = [
			0x4022E0, 0x4082A0, 0x40C020, 0x4103D0, 0x411550,
			0x414D30, 0x419370, 0x41B1E0, 0x424010, 0x4250B0
		];

		byte[] jump = [0xE9, 0, 0, 0, 0];

		foreach (var address in COMPASS_PANEL_FUNCTIONS) {
			Unsafe.WriteUnaligned(ref jump[1], (int)(0x404390 - (nint)address - 5));
			ProtectedMemory.Write(address, jump);
		}

		// Enable blending for overworld compass panel
		ProtectedMemory.Write(0x40459D, (byte)1);

		ApplyMenuGuiPatches();
		ApplyBattleGuiPatches();
	}
}