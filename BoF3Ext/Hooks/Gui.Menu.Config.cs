using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using static BoF3Ext.TextManager;

namespace BoF3Ext.Hooks;


static partial class Gui {
	public const int CONFIG_CONTROLLER_TEXT_WIDTH_ADJ = 48;


	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void HandleConfigMenuSettingsHook() {
		ref var data = ref BoF3.World.PersistentStateData;

		BoF3.Gui.DrawMenuBg(data.MenuBg);
		BoF3.Gui.DrawBorderedTextPanel_1(20, 16, 280, 19, data.WindowColour);

		var text = BoF3.Text.GetText((ushort)(BoF3.Gui.ConfigMenuSelectedId + 188));
		var pos = RendererHelpers.GameToScreen(28, 16);
		pos.Y += (short)Math.Round(19 * ConfigManager.Instance.RenderScale / 2);

		RendererHelpers.DrawStringNormalCentered(pos.X, pos.Y, 0, 0xFF, text, horizontal: false);

		BoF3.Gui.DrawConfigMenu(28, 64);
		BoF3.Gui.DrawConfigMenuTabs(BoF3.Gui.ConfigMenuSelectedId, 112, 38);

		var rightPressed = (BoF3.Input.PressedButtons & BoF3.Input.Buttons.DPadRight) != 0;
		var leftPressed = (BoF3.Input.PressedButtons & BoF3.Input.Buttons.DPadLeft) != 0;
		var confirmPressed =
			(BoF3.Input.PressedButtons & BoF3.Input.CurrentButtonMappings[(int)BoF3.Input.ButtonMappingId.Confirm]) != 0;
		var cancelPressed =
			(BoF3.Input.PressedButtons & BoF3.Input.CurrentButtonMappings[(int)BoF3.Input.ButtonMappingId.Cancel]) != 0;
		var startPressed = (BoF3.Input.PressedButtons & BoF3.Input.Buttons.Start) != 0;

		switch (BoF3.Gui.ConfigMenuSelectedId) {
			case 2:
				if (rightPressed && data.MessageSpeed < 3) {
					BoF3.Audio.PlaySound(257);

					data.MessageSpeed++;
				} else if (leftPressed && data.MessageSpeed > 0) {
					BoF3.Audio.PlaySound(257);

					data.MessageSpeed--;
				}

				break;

			case 3:
				if (rightPressed && data.WindowColour < 3) {
					BoF3.Audio.PlaySound(257);

					data.WindowColour++;
				} else if (leftPressed && data.WindowColour > 0) {
					BoF3.Audio.PlaySound(257);

					data.WindowColour--;
				}

				break;

			case 4:
				if (rightPressed && data.MenuBg < 3) {
					BoF3.Audio.PlaySound(257);

					data.MenuBg++;
				} else if (leftPressed && data.MenuBg > 0) {
					BoF3.Audio.PlaySound(257);

					data.MenuBg--;
				}

				break;

			case 5:
				if (rightPressed && data.SoundMode < 1) {
					BoF3.Audio.PlaySound(257);

					data.SoundMode++;
				} else if (leftPressed && data.SoundMode > 0) {
					BoF3.Audio.PlaySound(257);

					data.SoundMode--;
				}

				break;

			case 6:
				if (rightPressed && data.AutoRun < 1) {
					BoF3.Audio.PlaySound(257);

					data.AutoRun++;
				} else if (leftPressed && data.AutoRun > 0) {
					BoF3.Audio.PlaySound(257);

					data.AutoRun--;
				}

				break;

			case 7:
				if (!(confirmPressed || leftPressed || rightPressed))
					break;

				BoF3.Audio.PlaySound(257);

				BoF3.Gui.ConfigMenuSelectedId = 8;
				BoF3.Gui.MenuSubState++;

				return;

			default:
				break;
		}

		var btn = BoF3.Input.GetRepeatButtons((BoF3.Input.Buttons)((int)BoF3.Input.PressedButtons & 0xF000));

		if ((btn & BoF3.Input.Buttons.DPadUp) != 0) {
			BoF3.Audio.PlaySound(256);

			if (--BoF3.Gui.ConfigMenuSelectedId < 2) {
				BoF3.Gui.ConfigMenuSelectedId = 0;
				BoF3.Gui.MenuSubState--;
			}

			BoF3.Gui.MenuAnimTimer = 1;

			return;
		}

		if ((btn & BoF3.Input.Buttons.DPadDown) != 0) {
			BoF3.Audio.PlaySound(256);

			if (++BoF3.Gui.ConfigMenuSelectedId > 7) {
				BoF3.Gui.ConfigMenuSelectedId = 0;
				BoF3.Gui.MenuSubState--;
			}

			BoF3.Gui.MenuAnimTimer = 1;

			return;
		}

		if (cancelPressed || startPressed) {
			BoF3.Audio.PlaySound(262);
			BoF3.Gui.ConfigMenuSelectedId = 0;
			BoF3.Gui.MenuSubState--;
		}

		if (BoF3.Gui.MenuAnimTimer < 3u)
			BoF3.Gui.MenuAnimTimer++;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawConfigCategoryHook(short x, short y, byte index, byte rowExpand) {
		BoF3.Gui.DrawWindowBackground(
			x, (short)(y - rowExpand),
			249, (ushort)(2 * rowExpand + 11),
			0,
			BoF3.World.PersistentStateData.WindowColour
		);

		TextManager.Instance.TryGetGuiText(GuiTextType.ConfigCategory, index, out var text);

		var pos = RendererHelpers.GameToScreen(x + 74, y);
		pos.Y += (short)Math.Round(5.5f * ConfigManager.Instance.RenderScale);

		if (rowExpand == 3) {
			RendererHelpers.DrawStringNormalCentered(pos.X, pos.Y, 0, (byte)text.Length, text.GameString);

			if (BoF3.Gui.MenuSubState != 1)
				BoF3.Gui.OriginalDrawCursor((short)(x + 4), y);
		} else
			RendererHelpers.DrawStringSmallCentered(pos.X, pos.Y, 0, (byte)text.Length, text.GameString);

		RendererHelpers.Draw_TILE(x + 148, y - rowExpand + 2, 1, 2 * rowExpand + 7, new(128, 128, 128), false);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawConfigValuesHook(short x, short y, byte index, byte selectedIndex, int rowExpand) {
		ReadOnlySpan<byte> START_INDICES = [0, 4, 8, 12, 14, 16];
		ReadOnlySpan<byte> COUNTS = [4, 4, 4, 2, 2, 0];

		var startIndex = START_INDICES[index];
		var count = COUNTS[index];

		if (count == 0)
			return;

		var textMgr = TextManager.Instance;
		textMgr.TryGetGuiText(GuiTextType.ConfigValue, (uint)(startIndex + selectedIndex), out var text);

		var scale = ConfigManager.Instance.RenderScale;
		var pos = RendererHelpers.GameToScreen(x + 148 + 50, y);
		pos.Y = (short)Math.Round((y + 5.5f) * scale);

		if (rowExpand == 3) {
			RendererHelpers.DrawStringNormalCentered(
				pos.X, pos.Y,
				BoF3.Render.TextColour.LightRed,
				(byte)text.Length,
				text.GameString
			);

			var c = selectedIndex > 0 ? BoF3.Render.TextColour.White : BoF3.Render.TextColour.StoneGrey;

			Span<ushort> arrow = stackalloc ushort[1];
			arrow[0] = TextManager.EncodeCharacter('‹');
			var arrowOffset = (int)Math.Round(42 * scale);

			RendererHelpers.DrawStringNormalCentered(
				pos.X - arrowOffset, pos.Y,
				c,
				1,
				new((byte*)Unsafe.AsPointer(ref arrow[0]))
			);

			c = selectedIndex < count - 1 ? BoF3.Render.TextColour.White : BoF3.Render.TextColour.StoneGrey;

			arrow[0] = TextManager.EncodeCharacter('›');

			RendererHelpers.DrawStringNormalCentered(
				pos.X + arrowOffset, pos.Y,
				c,
				1,
				new((byte*)Unsafe.AsPointer(ref arrow[0]))
			);
		} else {
			RendererHelpers.DrawStringSmallCentered(
				pos.X, pos.Y,
				BoF3.Render.TextColour.White,
				(byte)text.Length,
				text.GameString
			);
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

		var winColourIdx = BoF3.World.PersistentStateData.WindowColour;

		var rowX = x + 5;
		var bindingX = x + 88;

		var textMgr = TextManager.Instance;

		for (var i = 0; i < 6; i++) {
			var rowY = (short)(y + 6 + i * 18);

			BoF3.Gui.DrawWindowBackground(
				(short)(rowX - CONFIG_CONTROLLER_TEXT_WIDTH_ADJ), rowY,
				104 + CONFIG_CONTROLLER_TEXT_WIDTH_ADJ, 16,
				0,
				winColourIdx
			);

			textMgr.TryGetGuiText(GuiTextType.ConfigAction, (uint)i, out var text);

			var textX = (short)(rowX + 32 - CONFIG_CONTROLLER_TEXT_WIDTH_ADJ / 2 - 1);
			var textY = (short)(rowY + 1);

			var pos = RendererHelpers.GameToScreen(textX, rowY + 8);

			RendererHelpers.DrawStringNormalCentered(pos.X, pos.Y, 0, 0xFF, text.GameString);

			Maths.Vec3b colour = new(128, 128, 128);

			RendererHelpers.Draw_TILE(rowX + 63, rowY + 2, 1, 12, colour, false);
			RendererHelpers.Draw_TILE(rowX + 83, rowY + 2, 1, 12, colour, false);

			var button = BoF3.Input.CurrentButtonMappings[ACTIONS[i]];

			for (int j = 0; j < 6; j++) {
				if ((int)(button & BUTTONS[j]) == 0)
					continue;

				ref var keyTexts = ref BoF3.Text.ConfigControllerKeyTexts[5 - j];
				BoF3.GameString keyText = new((byte*)Unsafe.AsPointer(ref keyTexts[0]));

				var btnText = BoF3.Text.ConfigControllerButtonTexts[j];

				BoF3.Render.DrawStringNormal((short)(bindingX - 14), textY, 0, 3, keyText);
				BoF3.Render.DrawStringNormal((short)(bindingX + 3), textY, (BoF3.Render.TextColour)COLOURS[j], 3, btnText);

				break;
			}
		}
	}


	static unsafe void EnableConfigMenuGuiHooks() {
		BoF3.Gui.HookHandleConfigMenuSettings(&HandleConfigMenuSettingsHook);
		BoF3.Gui.HookDrawConfigCategory(&DrawConfigCategoryHook);
		BoF3.Gui.HookDrawConfigValues(&DrawConfigValuesHook);
		BoF3.Gui.HookDrawConfigControllerWindow(&DrawConfigControllerWindowHook);
	}
}