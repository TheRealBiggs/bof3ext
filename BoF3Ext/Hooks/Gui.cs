using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Unicode;

using static BoF3Ext.TextManager;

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


		static unsafe void DrawAction(bool disabled, BoF3.Input.Buttons btn, CompassTextIndex textId, int x, int y) {
			btn &= ~(BoF3.Input.Buttons.L2 | BoF3.Input.Buttons.R2);
			var (glyphChar, colour) = RendererHelpers.GetButton(btn);
			var glyph = TextManager.EncodeCharacter(glyphChar);

			ushort * glyphBuf = stackalloc ushort[1];
			glyphBuf[0] = glyph;

			var pos = RendererHelpers.GameToScreen(x, y);

			RendererHelpers.DrawString(
				pos.X,
				pos.Y,
				disabled ? BoF3.Render.TextColour.StoneGrey : colour,
				1,
				new((byte*)glyphBuf),
				(short)Math.Round(9 * ConfigManager.Instance.RenderScale),
				(short)Math.Round(9 * ConfigManager.Instance.RenderScale)
			);

			glyphBuf[0] = TextManager.EncodeCharacter('·');

			pos = RendererHelpers.GameToScreen(x + 11, y);

			RendererHelpers.DrawString(
				pos.X,
				pos.Y,
				disabled ? BoF3.Render.TextColour.StoneGrey : BoF3.Render.TextColour.White,
				1,
				new((byte*)glyphBuf),
				(short)Math.Round(9 * ConfigManager.Instance.RenderScale),
				(short)Math.Round(9 * ConfigManager.Instance.RenderScale)
			);

			pos = RendererHelpers.GameToScreen(x + 13, y);

			RendererHelpers.DrawString(
				pos.X,
				pos.Y,
				disabled ? BoF3.Render.TextColour.StoneGrey : BoF3.Render.TextColour.White,
				1,
				new((byte*)glyphBuf),
				(short)Math.Round(9 * ConfigManager.Instance.RenderScale),
				(short)Math.Round(9 * ConfigManager.Instance.RenderScale)
			);

			var textMgr = TextManager.Instance;

			textMgr.TryGetGuiText(TextManager.GuiTextType.Compass, textId, out var text);

			var glyphWidth = (short)Math.Floor(64.0f / textMgr.CompassTextMaxLength);

			pos = RendererHelpers.GameToScreen(x + 20, y);

			RendererHelpers.DrawString(
				pos.X,
				pos.Y,
				disabled ? BoF3.Render.TextColour.StoneGrey : BoF3.Render.TextColour.White,
				0xFF,
				text.GameString,
				(short)Math.Round(glyphWidth * ConfigManager.Instance.RenderScale),
				(short)Math.Round(9 * ConfigManager.Instance.RenderScale)
			);
		}


		DrawAction(enterDisabled, mappings[(int)BoF3.Input.ButtonMappingId.Confirm], CompassTextIndex.Enter, x + 50, y + 7);
		DrawAction(guideDisabled, mappings[(int)BoF3.Input.ButtonMappingId.Action], CompassTextIndex.Guide, x + 50, y + 15);
		DrawAction(campDisabled, BoF3.Input.Buttons.Start, CompassTextIndex.Camp, x + 50, y + 23);

		BoF3.Gui.DrawOverworldCompassNeedle((short)(x + 24), (short)(y + 24));
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawWoodChoppingTimerHook() {
		BoF3.Gui.DrawBorderedTextPanel_2(120, 56, 70, 20, 1);

		ref var data = ref BoF3.Gui.WoodChoppingState;
		var hundredths = 100 * data.Frames / 30;

		var buffer = stackalloc byte[6];
		Span<byte> formatted = new(buffer, 5);

		Utf8.TryWrite(formatted, $"{data.Seconds:D2}:{hundredths:D2}", out var length);
		buffer[length] = 0;

		BoF3.Render.DrawStringLarge(125, 59, 0, new(buffer));
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawBorderedTextPanelWithModeHook(short x, short y, ushort width, ushort height, byte mode) {
		var whiteness = mode != 0 ? (byte)255 : (byte)172;

		Maths.Vec3b c = new(whiteness, whiteness, whiteness);

		RendererHelpers.DrawBorderedPanel(x, y, width, height, c);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawBorderedTextPanelWithPaletteHook(short x, short y, ushort width, ushort height, byte paletteIndex) {
		var colourVal = BoF3.Dat.Palettes.Rows[1].Colours[paletteIndex * 32 + 20];

		Maths.Vec3b c = new(
			(byte)(8 * (colourVal & 0x1F)),
			(byte)(8 * ((colourVal >> 5) & 0x1F)),
			(byte)(8 * ((colourVal >> 10) & 0x1F))
		);

		RendererHelpers.DrawBorderedPanel(x, y, width, height, c);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void AdvanceDialogueTextHook() {
		ref var data = ref BoF3.World.PersistentStateData;
		var speed = data.MessageSpeed;

		if (speed != 3) {
			BoF3.Gui.OriginalAdvanceDialogueText();

			return;
		}

		data.MessageSpeed = 0;

		do {
			BoF3.Gui.OriginalAdvanceDialogueText();
		} while (BoF3.Text.DialogueState == 0 && BoF3.Text.DialogueEffect == 0);

		data.MessageSpeed = speed;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawDialogueEffectGlyphHook(byte colour, BoF3.GameString text) {
		ref var prim = ref RendererHelpers.GetPrim<PsyQ.PC_GLYPH>();

		BoF3.Gui.OriginalDrawDialogueEffectGlyph(colour, text);

		prim.Vert1 = RendererHelpers.GameToScreen(prim.Vert1.X, prim.Vert1.Y);
		prim.Vert2 = RendererHelpers.GameToScreen(prim.Vert2.X, prim.Vert2.Y);
		prim.Vert3 = RendererHelpers.GameToScreen(prim.Vert3.X, prim.Vert3.Y);
		prim.Vert4 = RendererHelpers.GameToScreen(prim.Vert4.X, prim.Vert4.Y);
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
		BoF3.Gui.HookDrawWoodChoppingTimer(&DrawWoodChoppingTimerHook);
		BoF3.Gui.HookDrawBorderedTextPanel_0(&DrawBorderedTextPanelWithModeHook);
		BoF3.Gui.HookDrawBorderedTextPanel_1(&DrawBorderedTextPanelWithPaletteHook);
		BoF3.Gui.HookDrawBorderedTextPanel_2(&DrawBorderedTextPanelWithPaletteHook);
		BoF3.Gui.HookAdvanceDialogueText(&AdvanceDialogueTextHook);
		BoF3.Gui.HookDrawDialogueEffectGlyph(&DrawDialogueEffectGlyphHook);
		BoF3.Gui.HookDrawDialogueWindow(&DrawDialogueWindowHook);
		BoF3.Gui.HookDrawDialogueWindowBorder(&DrawDialogueWindowBorderHook);

		EnableBattleGuiHooks();
		EnableFishingGuiHooks();
		EnableMenuGuiHooks();
	}
}