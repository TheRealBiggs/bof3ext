using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using unsafe DrawFishingMarqueeTextSig =
	delegate* unmanaged[Cdecl]<short, short, BoF3.Render.TextColour, byte, BoF3.GameString, nint>;

using unsafe DrawFishingMarqueeGlyphSig =
	delegate* unmanaged[Cdecl]<BoF3.Render.TextColour, BoF3.GameString, byte, short, void>;

namespace BoF3Ext.Patches;


static partial class Gui {
	static unsafe char GetFishingMarqueeButtonGlyph(BoF3.GameString text, ref BoF3.Render.TextColour colour) {
		var buttonTexts = BoF3.Text.ConfigControllerButtonTexts;
		BoF3.Input.ButtonMappingId? action = text.Pointer == buttonTexts[0].Pointer
			? BoF3.Input.ButtonMappingId.Confirm
			: text.Pointer == buttonTexts[1].Pointer
				? BoF3.Input.ButtonMappingId.Cancel
				: text.Pointer == buttonTexts[2].Pointer ? BoF3.Input.ButtonMappingId.Menu : null;

		if (!action.HasValue)
			return '\0';

		var button = BoF3.Input.CurrentButtonMappings[(int)action.Value];
		button &= ~(BoF3.Input.Buttons.L2 | BoF3.Input.Buttons.R2);

		var (glyph, buttonColour) = RendererHelpers.GetButton(button);
		colour = buttonColour;

		return glyph;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe nint DrawFishingMarqueeText(
		short x, short y, BoF3.Render.TextColour colour, byte length, BoF3.GameString text
	) {
		var p = text.Pointer;
		var buttonGlyph = GetFishingMarqueeButtonGlyph(text, ref colour);
		var glyphSize = (short)Math.Round(12 * ConfigManager.Instance.RenderScale);
		var advance = (int)Math.Round(GlyphManager.Instance.ScaledGlyphAdvance * glyphSize / 12.0);
		var pos = RendererHelpers.GameToScreen(29, y + 1);
		pos.X += (short)Math.Floor((x - 29) * advance / 8.0 + 0.5);

		if (text.Pointer[0] == ',' && text.Pointer[1] == 0)
			pos.X += (short)(advance / 2);

		var index = 0;

		for (; *p != 0 && length != 0; length--) {
			ushort charCode = *p++;

			if ((charCode & 0x80) != 0)
				charCode = (ushort)(((charCode & 0x7F) << 8) | *p++);

			if (buttonGlyph != '\0')
				charCode = buttonGlyph;

			if (charCode != ' ') {
				ref var prim = ref RendererHelpers.GetPrim<PsyQ.PC_GLYPH>();
				prim.CharCode = charCode;

				var drawX = (short)(pos.X + index * advance);

				BoF3.Render.DrawGlyph(drawX, pos.Y, glyphSize, glyphSize, 0, 0, (ushort)(((byte)colour & 0xF) | 0x7800));
			}

			index++;
		}

		return (nint)(p + 1);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawFishingMarqueeGlyph(
		BoF3.Render.TextColour colour, BoF3.GameString text, byte clip, short x
	) {
		var p = text.Pointer;
		ushort charCode = *p++;

		if ((charCode & 0x80) != 0)
			charCode = (ushort)(((charCode & 0x7F) << 8) | *p);

		var buttonGlyph = GetFishingMarqueeButtonGlyph(text, ref colour);

		if (buttonGlyph != '\0')
			charCode = buttonGlyph;

		if (charCode == ' ')
			return;

		var glyphSize = (short)Math.Round(12 * ConfigManager.Instance.RenderScale);
		var advance = (int)Math.Round(GlyphManager.Instance.ScaledGlyphAdvance * glyphSize / 12.0);
		var pos = RendererHelpers.GameToScreen(29, BoF3.Gui.FishingMarqueePanel.Y + 3);
		pos.X += (short)Math.Floor((x - 29) * advance / 8.0 + 0.5);

		if (text.Pointer[0] == ',' && text.Pointer[1] == 0)
			pos.X += (short)(advance / 2);

		var width = (byte)Math.Round((clip & 0x7F) * GlyphManager.Instance.ScaledGlyphAdvance / 8);
		var start = (byte)((clip & 0x80) != 0
			? Math.Round((8 - (clip & 0x7F)) * GlyphManager.Instance.ScaledGlyphAdvance / 8)
			: 0);

		if (width == 0)
			return;

		ref var prim = ref RendererHelpers.GetPrim<PsyQ.PC_GLYPH>();
		prim.CharCode = charCode;

		BoF3.Render.DrawGlyph(pos.X, pos.Y, glyphSize, glyphSize, 0, 0, (ushort)(((byte)colour & 0xF) | 0x7800));

		prim.Uv1.X = prim.Uv3.X = start;
		prim.Uv2.X = prim.Uv4.X = (byte)(start + width);
		prim.Vert2.X = prim.Vert4.X = (short)(pos.X + (int)Math.Round(width * glyphSize / 12.0));
	}


	static unsafe void ApplyFishingGuiPatches() {
		ReadOnlySpan<nuint> MARQUEE_TEXT_DRAWSTRINGS = [
			0x4661E8, 0x466235, 0x466450, 0x4665B1,
			0x4665D7, 0x466693, 0x4666E1, 0x466721
		];

		foreach (var address in MARQUEE_TEXT_DRAWSTRINGS)
			ProtectedMemory.WriteCall(address, (DrawFishingMarqueeTextSig)(&DrawFishingMarqueeText));

		ReadOnlySpan<nuint> MARQUEE_CLIPPED_GLYPHS = [
			0x46641D, 0x4664B6, 0x466669, 0x46678E
		];

		foreach (var address in MARQUEE_CLIPPED_GLYPHS)
			ProtectedMemory.WriteCall(address, (DrawFishingMarqueeGlyphSig)(&DrawFishingMarqueeGlyph));

		ReadOnlySpan<nuint> MARQUEE_FRAME_COUNTS = [
			0x4662FB, 0x466368, 0x4663CA, 0x466641,
			0x466738
		];

		foreach (var address in MARQUEE_FRAME_COUNTS)
			ProtectedMemory.Write(address, (byte)4);

		var right = 29 + (int)Math.Round(256 * 8 / GlyphManager.Instance.ScaledGlyphAdvance);

		ProtectedMemory.Write(0x466305, (short)(right + 8));
		ProtectedMemory.Write(0x46640D, right);
		ProtectedMemory.Write(0x46649D, right);
		ProtectedMemory.Write(0x466413, (byte)8);
		ProtectedMemory.Write(0x4664A3, (byte)8);
		ProtectedMemory.Write(0x466637, (short)35);
		ProtectedMemory.Write(0x4665A5, new byte[] { 0xC1, 0xE1, 0x03 });
		ProtectedMemory.Nop(0x4665A9, 3);
		ProtectedMemory.Write(0x4666D5, new byte[] { 0xC1, 0xE0, 0x03 });
		ProtectedMemory.Nop(0x4666D9, 3);

		ProtectedMemory.Write(0x52D28B, (byte)255);
	}
}
