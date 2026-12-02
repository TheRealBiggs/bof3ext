using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoF3Ext.Hooks;


static partial class Gui {
	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawOverworldCompassPanelHook(short x, short y) {
		if ((BoF3.World.FieldRenderFlags & 0x1B) == 0)
			return;

		x -= (short)ConfigManager.Instance.HalfRenderWidthDiff;

		RendererHelpers.SetMode(1, false, false, 156);

		BoF3.Render.DrawOverworldUiTextureFrame(x, y, 0);

		var tileX = (short)(BoF3.Terrain.CameraX >> 16);
		var tileY = (short)(BoF3.Terrain.CameraY >> 16);
		var tileType = BoF3.Terrain.GetTerrainCellType(tileX, tileY);
		var encounter = (BoF3.World.FieldControlFlags & 0x1000) != 0;
		var enterDisabled = tileType is not (0xA0 or 0xA1 or 0xAE) && !encounter;
		var guideDisabled = tileType is not (0xA0 or 0xA1);
		var campDisabled = BoF3.Terrain.IsCampingBlocked(tileX, tileY)
			|| encounter
			|| (BoF3.World.PersistentStateData.CurrentPLIndex & 0x7F) == 12
			|| (BoF3.World.FieldStateFlags & 0x4000) != 0;
		var mappings = BoF3.Input.CurrentButtonMappings;


		static (ushort glyph, BoF3.Render.TextColour colour) GetButton(BoF3.Input.Buttons button)
			=> button switch {
				BoF3.Input.Buttons.Circle => (TextManager.EncodeCharacter('◯'), BoF3.Render.TextColour.LightRed),
				BoF3.Input.Buttons.Cross => (TextManager.EncodeCharacter('☓'), BoF3.Render.TextColour.PeriwinkleBlue),
				BoF3.Input.Buttons.Square => (TextManager.EncodeCharacter('⬜'), BoF3.Render.TextColour.Pink),
				BoF3.Input.Buttons.Triangle => (TextManager.EncodeCharacter('△'), BoF3.Render.TextColour.Green),
				BoF3.Input.Buttons.L1 => (TextManager.EncodeCharacter('⮪'), BoF3.Render.TextColour.White),
				BoF3.Input.Buttons.R1 => (TextManager.EncodeCharacter('⮫'), BoF3.Render.TextColour.White),
				BoF3.Input.Buttons.Start => (TextManager.EncodeCharacter('▭'), BoF3.Render.TextColour.White),
				_ => ('?', BoF3.Render.TextColour.White)
			};

		static unsafe void DrawAction(bool disabled, BoF3.Input.Buttons btn, uint textId, int x, int y) {
			btn &= ~(BoF3.Input.Buttons.L2 | BoF3.Input.Buttons.R2);
			var (glyph, colour) = GetButton(btn);

			ushort* glyphBuf = stackalloc ushort[1];
			glyphBuf[0] = glyph;

			RendererHelpers.DrawString(
				(short)x,
				(short)y,
				disabled ? BoF3.Render.TextColour.StoneGrey : colour,
				1,
				new((byte*)glyphBuf),
				9,
				9
			);

			glyphBuf[0] = TextManager.EncodeCharacter('·');

			RendererHelpers.DrawString(
				(short)(x + 11),
				(short)y,
				disabled ? BoF3.Render.TextColour.StoneGrey : BoF3.Render.TextColour.White,
				1,
				new((byte*)glyphBuf),
				9,
				9
			);

			RendererHelpers.DrawString(
				(short)(x + 13),
				(short)y,
				disabled ? BoF3.Render.TextColour.StoneGrey : BoF3.Render.TextColour.White,
				1,
				new((byte*)glyphBuf),
				9,
				9
			);

			var textMgr = TextManager.Instance;

			textMgr.TryGetCompassText(textId, out var text);

			var glyphWidth = (short)Math.Floor(63.0f / Math.Max(7, textMgr.CompassTextMaxLength));

			RendererHelpers.DrawString(
				(short)(x + 20),
				(short)y,
				disabled ? BoF3.Render.TextColour.StoneGrey : BoF3.Render.TextColour.White,
				0xFF,
				text.GameString,
				glyphWidth,
				9
			);
		}


		DrawAction(enterDisabled, mappings[(int)BoF3.Input.ButtonMappingId.Confirm], 0, x + 52, y + 7);
		DrawAction(guideDisabled, mappings[(int)BoF3.Input.ButtonMappingId.Action], 1, x + 52, y + 15);
		DrawAction(campDisabled, BoF3.Input.Buttons.Start, 2, x + 52, y + 23);

		BoF3.Gui.DrawOverworldCompassNeedle((short)(x + 24), (short)(y + 24));
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawBorderedTextPanelWithModeHook(short x, short y, ushort width, ushort height, byte mode) {
		var c = mode != 0 ? (byte)255 : (byte)172;

		Maths.Vec3b colour = new(c, c, c);

		RendererHelpers.DrawBorderedPanel(x, y, width, height, colour);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawBorderedTextPanelWithPaletteHook(short x, short y, ushort width, ushort height, byte paletteIndex) {
		var colourVal = BoF3.Dat.Palettes.Rows[1].Colours[paletteIndex * 32 + 20];

		Maths.Vec3b colour = new(
			(byte)(8 * (colourVal & 0x1F)),
			(byte)(8 * ((colourVal >> 5) & 0x1F)),
			(byte)(8 * ((colourVal >> 10) & 0x1F))
		);

		RendererHelpers.DrawBorderedPanel(x, y, width, height, colour);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawDialogueWindowHook(short x, short y, byte width, byte height) {
		RendererHelpers.DrawDialogueBackground(x, y, width, height);
		RendererHelpers.DrawDialogueBorder(x - 2, y - 2, width + 5, height + 5);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawDialogueWindowBorderHook(short x, short y, byte width, byte height) {
		RendererHelpers.DrawDialogueBorder(x - 2, y - 2, width + 5, height + 5);
	}


	public static unsafe void Enable() {
		BoF3.Gui.HookDrawOverworldCompassPanel(&DrawOverworldCompassPanelHook);
		BoF3.Gui.HookDrawBorderedTextPanel_0(&DrawBorderedTextPanelWithModeHook);
		BoF3.Gui.HookDrawBorderedTextPanel_1(&DrawBorderedTextPanelWithPaletteHook);
		BoF3.Gui.HookDrawBorderedTextPanel_2(&DrawBorderedTextPanelWithPaletteHook);
		BoF3.Gui.HookDrawDialogueWindow(&DrawDialogueWindowHook);
		BoF3.Gui.HookDrawDialogueWindowBorder(&DrawDialogueWindowBorderHook);

		EnableBattleGuiHooks();
		EnableMenuGuiHooks();
	}
}