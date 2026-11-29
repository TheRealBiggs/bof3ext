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
		Game.Render.Init_Prim_SetDrawEnv(ref drawPrim, 0, 0, 156, ref Unsafe.NullRef<Game.Render.PSX_RECT>());
		Game.Render.PushPrim(1, (byte)Game.Render.DR_MODETWIN.UnmanagedSize);

		Game.Render.DrawOverworldUiTextureFrame(x, y, 0);

		var tileX = (short)(Game.Terrain.CameraX >> 16);
		var tileY = (short)(Game.Terrain.CameraY >> 16);
		var tileType = Game.Terrain.GetTerrainCellType(tileX, tileY);
		var controlsDisabled = (Game.World.FieldControlFlags & 0x1000) != 0;
		var speakDisabled = tileType is 0xA0 or 0xA1 or 0xAE || controlsDisabled;
		var actionDisabled = tileType is 0xA0 or 0xA1;
		var mappings = Game.Input.CurrentButtonMappings;

		if (!speakDisabled)
			Game.Render.DrawOverworldUiTextureFrame((short)(x + 48), y, 1);

		DrawOverworldCompassButton(
			(short)(x + 56),
			(short)(y + 8),
			mappings[(int)Game.Input.ButtonMappingId.Speak],
			speakDisabled
		);

		if (!actionDisabled)
			Game.Render.DrawOverworldUiTextureFrame((short)(x + 48), (short)(y + 16), 2);

		DrawOverworldCompassButton(
			(short)(x + 56),
			(short)(y + 16),
			mappings[(int)Game.Input.ButtonMappingId.Action],
			actionDisabled
		);

		if (Game.Terrain.IsCampingBlocked(tileX, tileY) || controlsDisabled
			|| (Game.World.PersistentStateData.CurrentPLIndex & 0x7F) == 12 || (Game.World.FieldStateFlags & 0x4000) != 0)
			Game.Render.DrawOverworldUiTextureFrame((short)(x + 48), (short)(y + 24), 3);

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


	static void DrawOverworldCompassButton(short x, short y, Game.Input.Buttons buttons, bool disabled) {
		foreach (var frame in Game.Gui.OverworldCompassButtonFrames) {
			if ((buttons & frame.Buttons) == 0)
				continue;

			Game.Render.DrawOverworldUiTextureFrame(x, y, (byte)(frame.FrameIndex + (disabled ? 0 : 1)));

			return;
		}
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