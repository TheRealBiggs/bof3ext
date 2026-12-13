using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoF3Ext.Hooks;


static partial class Gui {
	public const int CONFIG_CONTROLLER_TEXT_WIDTH_ADJ = 48;


	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawConfigCategoryHook(short x, short y, byte index, byte rowExpand) {
		BoF3.Gui.DrawWindowBackground(
			x, (short)(y - rowExpand),
			249, (ushort)(2 * rowExpand + 11),
			0,
			BoF3.World.PersistentStateData.WindowColour
		);

		TextManager.Instance.TryGetGuiText(TextManager.GuiTextType.ConfigCategory, index, out var text);

		if (rowExpand == 3) {
			RendererHelpers.DrawStringNormalCentered(
				(short)(x + 56), (short)(y - 1),
				0,
				(byte)text.Length,
				text.GameString
			);

			if (BoF3.Gui.ConfigMenuState != 1)
				BoF3.Gui.OriginalDrawCursor((short)(x + 4), y);
		} else
			RendererHelpers.DrawStringSmallCentered((short)(x + 56), (short)(y + 3), 0, (byte)text.Length, text.GameString);

		RendererHelpers.Draw_TILE(x + 116, y - rowExpand + 2, 1, 2 * rowExpand + 7, new(128, 128, 128), false);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawConfigValuesHook(short x, short y, byte index, byte selectedIndex, int rowExpand) {
		ReadOnlySpan<int> xOffsets = [
			13, 65, 117,
			15, 50, 81, 116,
			15, 50, 81, 116,
			13, 85,
			13, 85
		];

		var startIndex = BoF3.Gui.ConfigValueStartIndices[index];
		var count = BoF3.Gui.ConfigValueCounts[index];

		for (var i = 0; i < count; i++) {
			var _x = x + 116 + xOffsets[startIndex + i];

			var colour = (byte)(i == selectedIndex ? 2 : 0);

			TextManager.Instance.TryGetGuiText(TextManager.GuiTextType.ConfigValue, (uint)(startIndex + i), out var text);
			var advance = GlyphManager.Instance.ScaledGlyphAdvance;

			if (i == selectedIndex && rowExpand == 3) {

				if (index < 3 && i > 0 && i < count - 1) {
					RendererHelpers.DrawStringNormalCentered(
						(short)_x, (short)(y - 1),
						(BoF3.Render.TextColour)colour,
						(byte)text.Length,
						text.GameString
					);
				} else {

					if (index < 3 && i == count - 1)
						_x -= (short)(advance * text.Length);

					BoF3.Render.DrawStringNormal(
						(short)_x, (short)(y - 1),
						(BoF3.Render.TextColour)colour,
						(byte)text.Length,
						text.GameString
					);
				}

			} else {

				if (index < 3 && i > 0 && i < count - 1) {
					RendererHelpers.DrawStringSmallCentered(
						(short)_x, (short)(y + 3),
						(BoF3.Render.TextColour)colour,
						(byte)text.Length,
						text.GameString
					);
				} else {

					if (index < 3 && i == count - 1)
						_x -= (short)(advance * (10f / 12f) * text.Length);

					BoF3.Render.DrawStringSmall(
						(short)_x, (short)(y + 3),
						(BoF3.Render.TextColour)colour,
						(byte)text.Length,
						text.GameString
					);
				}

			}
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawConfigControllerWindowHook(short x, short y) {
		ReadOnlySpan<byte> ACTIONS = [
			0,	// Speak
			1,	// Move
			6,	// Action
			2,	// Menu
			3,	// View
			4	// Change
		];

		ReadOnlySpan<BoF3.Input.Buttons> BUTTONS = [
			BoF3.Input.Buttons.Circle,
			BoF3.Input.Buttons.Cross,
			BoF3.Input.Buttons.Triangle,
			BoF3.Input.Buttons.Square,
			BoF3.Input.Buttons.L1,
			BoF3.Input.Buttons.R1
		];

		ReadOnlySpan<byte> COLOURS = [
			2,	// Red
			1,	// Blue
			6,	// Green
			5,	// Pink
			0,	// White
			0
		];

		RendererHelpers.DrawConfigBackgroundWindow(
			(short)(x - CONFIG_CONTROLLER_TEXT_WIDTH_ADJ), y,
			15 + CONFIG_CONTROLLER_TEXT_WIDTH_ADJ / 8, 15
		);

		var paletteIdx = BoF3.World.PersistentStateData.WindowColour;

		var rowX = x + 5;
		var bindingX = x + 88;

		var textMgr = TextManager.Instance;

		for (var i = 0; i < 6; i++) {
			var rowY = (short)(y + 6 + i * 18);

			BoF3.Gui.DrawWindowBackground(
				(short)(rowX - CONFIG_CONTROLLER_TEXT_WIDTH_ADJ), rowY,
				104 + CONFIG_CONTROLLER_TEXT_WIDTH_ADJ, 16,
				0,
				paletteIdx
			);

			textMgr.TryGetGuiText(TextManager.GuiTextType.ConfigAction, (uint)i, out var text);

			var textX = (short)(rowX + 32 - CONFIG_CONTROLLER_TEXT_WIDTH_ADJ / 2 - 1);
			var textY = (short)(rowY + 1);

			RendererHelpers.DrawStringNormalCentered(textX, textY, 0, 0xFF, text.GameString);

			Maths.Vec3b colour = new(128, 128, 128);

			RendererHelpers.Draw_TILE(rowX + 63, rowY + 2, 1, 12, colour, false);
			RendererHelpers.Draw_TILE(rowX + 83, rowY + 2, 1, 12, colour, false);

			var button = BoF3.Input.CurrentButtonMappings[ACTIONS[i]];

			for (int j = 0; j < 6; j++) {
				if ((int)(button & BUTTONS[j]) == 0)
					continue;

				ref var keyTextArray = ref BoF3.Text.ConfigControllerKeyTexts[5 - j];
				BoF3.GameString keyText = new((byte*)Unsafe.AsPointer(ref keyTextArray[0]));

				var btnText = BoF3.Text.ConfigControllerButtonTexts[j];

				BoF3.Render.DrawStringNormal((short)(bindingX - 14), textY, 0, 3, keyText);
				BoF3.Render.DrawStringNormal((short)(bindingX + 3), textY, (BoF3.Render.TextColour)COLOURS[j], 3, btnText);

				break;
			}
		}
	}


	static unsafe void EnableConfigMenuGuiHooks() {
		BoF3.Gui.HookDrawConfigCategory(&DrawConfigCategoryHook);
		BoF3.Gui.HookDrawConfigValues(&DrawConfigValuesHook);
		BoF3.Gui.HookDrawConfigControllerWindow(&DrawConfigControllerWindowHook);
	}
}