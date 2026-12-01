using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoF3Ext.Hooks;


static partial class Gui {
	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawOverworldCompassPanelHook(short x, short y) {
		if ((Game.World.FieldRenderFlags & 0x1B) == 0)
			return;

		x -= (short)ConfigManager.Instance.HalfRenderWidthDiff;

		ref var drawPrim = ref RendererHelpers.GetPrim<Game.Render.DR_MODETWIN>();
		Game.Render.Init_DR_MODETWIN(ref drawPrim, 0, 0, 156, ref Unsafe.NullRef<Game.Render.PSX_RECT>());
		Game.Render.PushPrim(1, (byte)Game.Render.DR_MODETWIN.UnmanagedSize);

		Game.Render.DrawOverworldUiTextureFrame(x, y, 0);

		var tileX = (short)(Game.Terrain.CameraX >> 16);
		var tileY = (short)(Game.Terrain.CameraY >> 16);
		var tileType = Game.Terrain.GetTerrainCellType(tileX, tileY);
		var encounter = (Game.World.FieldControlFlags & 0x1000) != 0;
		var enterDisabled = tileType is not (0xA0 or 0xA1 or 0xAE) && !encounter;
		var guideDisabled = tileType is not (0xA0 or 0xA1);
		var campDisabled = Game.Terrain.IsCampingBlocked(tileX, tileY)
			|| encounter
			|| (Game.World.PersistentStateData.CurrentPLIndex & 0x7F) == 12
			|| (Game.World.FieldStateFlags & 0x4000) != 0;
		var mappings = Game.Input.CurrentButtonMappings;


		static (ushort glyph, Game.Render.TextColour colour) GetButton(Game.Input.Buttons button)
			=> button switch {
				Game.Input.Buttons.Circle => (TextManager.EncodeCharacter('◯'), Game.Render.TextColour.LightRed),
				Game.Input.Buttons.Cross => (TextManager.EncodeCharacter('☓'), Game.Render.TextColour.PeriwinkleBlue),
				Game.Input.Buttons.Square => (TextManager.EncodeCharacter('⬜'), Game.Render.TextColour.Pink),
				Game.Input.Buttons.Triangle => (TextManager.EncodeCharacter('△'), Game.Render.TextColour.Green),
				Game.Input.Buttons.L1 => (TextManager.EncodeCharacter('⮪'), Game.Render.TextColour.White),
				Game.Input.Buttons.R1 => (TextManager.EncodeCharacter('⮫'), Game.Render.TextColour.White),
				Game.Input.Buttons.Start => (TextManager.EncodeCharacter('▭'), Game.Render.TextColour.White),
				_ => ('?', Game.Render.TextColour.White)
			};

		static unsafe void DrawAction(bool disabled, Game.Input.Buttons btn, uint textId, int x, int y) {
			btn &= ~(Game.Input.Buttons.L2 | Game.Input.Buttons.R2);
			var (glyph, colour) = GetButton(btn);

			ushort* glyphBuf = stackalloc ushort[1];
			glyphBuf[0] = glyph;

			RendererHelpers.DrawString(
				(short)x,
				(short)y,
				disabled ? Game.Render.TextColour.StoneGrey : colour,
				1,
				new((byte*)glyphBuf),
				9,
				9
			);

			glyphBuf[0] = TextManager.EncodeCharacter('·');

			RendererHelpers.DrawString(
				(short)(x + 11),
				(short)y,
				disabled ? Game.Render.TextColour.StoneGrey : Game.Render.TextColour.White,
				1,
				new((byte*)glyphBuf),
				9,
				9
			);

			RendererHelpers.DrawString(
				(short)(x + 13),
				(short)y,
				disabled ? Game.Render.TextColour.StoneGrey : Game.Render.TextColour.White,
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
				disabled ? Game.Render.TextColour.StoneGrey : Game.Render.TextColour.White,
				0xFF,
				text.GameString,
				glyphWidth,
				9
			);
		}


		DrawAction(enterDisabled, mappings[(int)Game.Input.ButtonMappingId.Confirm], 0, x + 52, y + 7);
		DrawAction(guideDisabled, mappings[(int)Game.Input.ButtonMappingId.Action], 1, x + 52, y + 15);
		DrawAction(campDisabled, Game.Input.Buttons.Start, 2, x + 52, y + 23);

		Game.Gui.DrawOverworldCompassNeedle((short)(x + 24), (short)(y + 24));
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawBorderedTextPanelWithModeHook(short x, short y, ushort width, ushort height, byte mode) {
		var c = mode != 0 ? (byte)255 : (byte)172;

		Vec3b colour = new(c, c, c);

		RendererHelpers.DrawBorderedPanel(x, y, width, height, colour);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawBorderedTextPanelWithPaletteHook(short x, short y, ushort width, ushort height, byte paletteIndex) {
		var colourVal = Game.Dat.Palettes.Rows[1].Colours[paletteIndex * 32 + 20];

		Vec3b colour = new(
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
		Game.Gui.HookDrawOverworldCompassPanel(&DrawOverworldCompassPanelHook);
		Game.Gui.HookDrawBorderedTextPanel_0(&DrawBorderedTextPanelWithModeHook);
		Game.Gui.HookDrawBorderedTextPanel_1(&DrawBorderedTextPanelWithPaletteHook);
		Game.Gui.HookDrawBorderedTextPanel_2(&DrawBorderedTextPanelWithPaletteHook);
		Game.Gui.HookDrawDialogueWindow(&DrawDialogueWindowHook);
		Game.Gui.HookDrawDialogueWindowBorder(&DrawDialogueWindowBorderHook);

		EnableBattleGuiHooks();
		EnableMenuGuiHooks();
	}
}