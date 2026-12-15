using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using unsafe DrawCenteredTextSig = delegate* unmanaged[Cdecl]<short, short, uint, byte, BoF3.GameString, nint>;
using unsafe DrawConfigBackgroundWindowSig = delegate* unmanaged[Cdecl]<short, short, byte, byte, void>;
using unsafe DrawConfigDescriptionSig =
	delegate* unmanaged[Cdecl]<short, short, BoF3.Render.TextColour, byte, BoF3.GameString, nint>;
using unsafe DrawFormationNameFixSig = delegate* unmanaged[Cdecl]<short, short, byte, byte, BoF3.GameString, nint>;
using unsafe RefreshSaveEntriesFixSig = delegate* unmanaged[Cdecl]<void>;

namespace BoF3Ext.Patches;


static partial class Gui {
	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	public static void DrawConfigBackgroundWindow(short x, short y, byte columns, byte rows)
		=> RendererHelpers.DrawConfigBackgroundWindow(x, y, columns, rows);

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static nint DrawConfigDescriptionFix(
		short x, short y, BoF3.Render.TextColour colour, byte len, BoF3.GameString text
	) {
		var pos = RendererHelpers.GameToScreen(x, y - 3);
		pos.Y += (short)Math.Round(19 * ConfigManager.Instance.RenderScale / 2);

		return RendererHelpers.DrawStringNormalCentered(pos.X, pos.Y, colour, len, text, horizontal: false);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static nint DrawFormationNameFix(short x, short y, byte colour, byte len, BoF3.GameString text) {
		var index = BoF3.Gui.CurrentWindow.StateParamsU8[2];

		if (TextManager.Instance.TryGetGuiText(TextManager.GuiTextType.Formation, index, out var name))
			text = name.GameString;

		var pos = RendererHelpers.GameToScreen(x + 16, y + 4);

		return RendererHelpers.DrawStringSmallCentered(
			pos.X, pos.Y,
			(BoF3.Render.TextColour)colour,
			len,
			text
		);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static nint DrawCenteredText(short x, short y, uint colour, byte len, BoF3.GameString text)
		=> DrawCenteredTextFix(x, y, colour, len, text, 0);

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static nint DrawCenteredText_Sub2(short x, short y, uint colour, byte len, BoF3.GameString text)
		=> DrawCenteredTextFix(x, y, colour, len, text, -2);

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void RefreshSaveEntriesFix() {
		BoF3.World.GetSaveFileCount();
		BoF3.Gui.RefreshSaveEntries();
	}


	static nint DrawCenteredTextFix(short x, short y, uint colour, byte len, BoF3.GameString text, short offset) {
		var textLen = BoF3.Text.GetStringLength(text);

		x += (short)(textLen * 6 + offset);

		var pos = RendererHelpers.GameToScreen(x, y + 7);

		return RendererHelpers.DrawStringNormalCentered(
			pos.X,
			pos.Y,
			(BoF3.Render.TextColour)colour,
			len,
			text
		);
	}


	static unsafe void ApplyMenuGuiPatches() {
		// Increase width of status window selection outline
		BoF3.Gui.MenuOutlineSizes[0].X = 288;

		// Fix missing config background
		ProtectedMemory.WriteCall(0x461778, (DrawConfigBackgroundWindowSig)(&DrawConfigBackgroundWindow));

		ProtectedMemory.WriteCall(0x460E5B, (DrawConfigDescriptionSig)(&DrawConfigDescriptionFix));
		ProtectedMemory.WriteCall(0x461428, (DrawConfigDescriptionSig)(&DrawConfigDescriptionFix));

		// Translate formation names
		ProtectedMemory.WriteCall(0x573FD4, (DrawFormationNameFixSig)(&DrawFormationNameFix));

		// Fix text centering for category in inventory window
		ProtectedMemory.WriteCall(0x575C8B, (DrawCenteredTextSig)(&DrawCenteredText_Sub2));

		// Fix text centering for category in skill window
		ProtectedMemory.WriteCall(0x576112, (DrawCenteredTextSig)(&DrawCenteredText_Sub2));

		// Fix text centering for category in equip window
		ProtectedMemory.WriteCall(0x5766FB, (DrawCenteredTextSig)(&DrawCenteredText_Sub2));

		// Fix new saves in empty slots not showing until a restart
		ProtectedMemory.WriteCall(0x57FDE0, (RefreshSaveEntriesFixSig)(&RefreshSaveEntriesFix));

		// Fix text centering for submenu text in pause menu
		ProtectedMemory.WriteCall(0x59A025, (DrawCenteredTextSig)(&DrawCenteredText));

		// Fix text centering for Master title text
		ProtectedMemory.WriteCall(0x59C5E0, (DrawCenteredTextSig)(&DrawCenteredText));

		// Fix text centering for unique item count in inventory window
		var advance = GlyphManager.Instance.ScaledGlyphAdvance;
		var ofs = advance * (10.0f / 12.0f) / 2 * 7; // 7 = strlen("xxx/yyy")
		ofs = (float)Math.Floor(113 - ofs);

		ProtectedMemory.Write(0x575CE4, (byte)ofs);

		// TODO: Fix text alignment for item count in item info

		// Fix text centering for submenu text in pause menu
		ProtectedMemory.Write(0x59A023, (byte)36);

		// Align the controller cursor with the expanded window
		ProtectedMemory.Write(0x461450, 176 - Hooks.Gui.CONFIG_CONTROLLER_TEXT_WIDTH_ADJ);

		// Remove draw of 2nd ':' in time text for save entries
		ProtectedMemory.Nop(0x576ACD, 5);
	}
}