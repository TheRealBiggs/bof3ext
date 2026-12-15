using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using unsafe DialogueDrawButtonGlyphFixSig =
	delegate* unmanaged[Cdecl]<short, short, BoF3.Render.TextColour, byte, BoF3.GameString, nint>;

namespace BoF3Ext.Patches; 


static partial class Gui {
	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe nint DialogueDrawButtonGlyphFix(
		short x, short y, BoF3.Render.TextColour colour, byte length, BoF3.GameString text
	) {
		var result = BoF3.Render.DrawStringNormal(x, y, colour, length, text);

		if (*text.Pointer is >= 0x1C and <= 0x1F)
			BoF3.Text.DialogueDrawX += (short)Math.Round(GlyphManager.Instance.ScaledGlyphAdvance);

		return result;
	}


	public static unsafe void Apply() {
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

		ProtectedMemory.Nop(0x47EC88, 5);

		ProtectedMemory.WriteCall(0x497A22, (DialogueDrawButtonGlyphFixSig)(&DialogueDrawButtonGlyphFix));

		ApplyBattleGuiPatches();
		ApplyFishingGuiPatches();
		ApplyMenuGuiPatches();
	}
}