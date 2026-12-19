using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using unsafe DrawFishingMarqueeTextSig =
	delegate* unmanaged[Cdecl]<short, short, BoF3.Render.TextColour, byte, BoF3.GameString, nint>;

namespace BoF3Ext.Patches;


static partial class Gui {
	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe nint DrawFishingMarqueeText(
		short x, short y, BoF3.Render.TextColour colour, byte length, BoF3.GameString text
	) {
		var p = text.Pointer;
		var buttonTexts = BoF3.Text.ConfigControllerButtonTexts;
		BoF3.Input.ButtonMappingId? action = text.Pointer == buttonTexts[0].Pointer
			? BoF3.Input.ButtonMappingId.Confirm
			: text.Pointer == buttonTexts[1].Pointer
				? BoF3.Input.ButtonMappingId.Cancel
				: text.Pointer == buttonTexts[2].Pointer ? BoF3.Input.ButtonMappingId.Menu : null;
		char buttonGlyph = '\0';

		if (action.HasValue) {
			var button = BoF3.Input.CurrentButtonMappings[(int)action.Value];
			button &= ~(BoF3.Input.Buttons.L2 | BoF3.Input.Buttons.R2);

			(buttonGlyph, colour) = RendererHelpers.GetButton(button);
		}

		for (; *p != 0 && length != 0; length--) {
			ushort charCode = *p++;

			if ((charCode & 0x80) != 0)
				charCode = (ushort)(((charCode & 0x7F) << 8) | *p++);

			if (buttonGlyph != '\0')
				charCode = buttonGlyph;

			if (charCode != ' ') {
				ref var prim = ref RendererHelpers.GetPrim<PsyQ.PC_GLYPH>();
				prim.CharCode = charCode;

				BoF3.Render.DrawGlyph(x, (short)(y + 1), 12, 12, 0, 0, (ushort)(((byte)colour & 0xF) | 0x7800));

				prim.Vert1 = RendererHelpers.GameToScreen(prim.Vert1.X, prim.Vert1.Y);
				prim.Vert2 = RendererHelpers.GameToScreen(prim.Vert2.X, prim.Vert2.Y);
				prim.Vert3 = RendererHelpers.GameToScreen(prim.Vert3.X, prim.Vert3.Y);
				prim.Vert4 = RendererHelpers.GameToScreen(prim.Vert4.X, prim.Vert4.Y);
			}

			x += 8;
		}

		return (nint)(p + 1);
	}


	static unsafe void ApplyFishingGuiPatches() {
		ReadOnlySpan<nuint> MARQUEE_TEXT_DRAWSTRINGS = [
			0x4661E8, 0x466235, 0x466450, 0x4665B1,
			0x4665D7, 0x466693, 0x4666E1, 0x466721
		];

		foreach (var address in MARQUEE_TEXT_DRAWSTRINGS)
			ProtectedMemory.WriteCall(address, (DrawFishingMarqueeTextSig)(&DrawFishingMarqueeText));

		ReadOnlySpan<nuint> MARQUEE_FRAME_COUNTS = [
			0x4662FB, 0x466368, 0x4663CA, 0x466641,
			0x466738
		];

		foreach (var address in MARQUEE_FRAME_COUNTS)
			ProtectedMemory.Write(address, (byte)4);

		ProtectedMemory.Write(0x46640D, 285);
		ProtectedMemory.Write(0x46649D, 285);
		ProtectedMemory.Write(0x466413, (byte)8);
		ProtectedMemory.Write(0x4664A3, (byte)8);
		ProtectedMemory.Write(0x466637, (short)35);
		ProtectedMemory.Write(0x4665A5, new byte[] { 0xC1, 0xE1, 0x03 });
		ProtectedMemory.Nop(0x4665A9, 3);
		ProtectedMemory.Write(0x4666D5, new byte[] { 0xC1, 0xE0, 0x03 });
		ProtectedMemory.Nop(0x4666D9, 3);
		ProtectedMemory.Write(0x469B02, (byte)0);
		ProtectedMemory.Write(0x469B1A, (byte)8);

		ProtectedMemory.Write(0x52D28B, (byte)255);
	}
}
