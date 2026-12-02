using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoF3Ext.Hooks;


static class Widescreen {
	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawOverworldRegionPanel_Area016Hook(short x, short y) {
		if ((BoF3.World.FieldRenderFlags & 0x1B) == 0)
			return;

		BoF3.Render.DrawOverworldUiTextureFrame(x, y, 4);
		BoF3.Render.DrawOverworldUiTextureFrame((short)(x + 128), y, 5);

		TextManager.Instance.TryGetDialogue(16, 4, out var text);

		// Remove leading spaces
		while (text.GameString.Pointer[0] == ' ')
			text = new(new(text.GameString.Pointer + 1), text.Length - 1, text.ByteCount - 1);

		x += 64;
		x -= (short)Math.Round(text.Length * GlyphManager.Instance.ScaledGlyphAdvance / 2.0f);

		BoF3.Render.DrawStringNormal(x, (short)(y + 3), 0, 0xFF, text.GameString);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe nint DrawTitleDemoTextureFrameHook(short x, short y, byte frameIndex, byte drawIndex, byte translucent) {
		if (frameIndex == 10)		// 10 = Demo logo
			x += (short)ConfigManager.Instance.HalfRenderWidthDiff;

		return BoF3.Render.OriginalDrawTitleDemoTextureFrame(x, y, frameIndex, drawIndex, translucent);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawTapestryHook() {
		if (BoF3.Intro.TapestryState == 0)
			return;

		var scroll = (short)(BoF3.Intro.TapestryScroll + 2);
		BoF3.Intro.TapestryScroll = scroll;

		var fade = (int)BoF3.Intro.TapestryFade;
		var fadeStep = Math.Clamp(4 - scroll / 640, 0, 4);

		switch (BoF3.Intro.TapestryState) {
			case 1:
				fade = Math.Min(128, fade + fadeStep);

				if (fade == 128)
					BoF3.Intro.TapestryState = 2;

				break;

			case 3:
				fade = Math.Max(0, fade - fadeStep);

				if (fade == 0)
					BoF3.Intro.TapestryState = 0;

				break;

			default:
				fade = 128;

				break;
		}

		BoF3.Intro.TapestryFade = (byte)fade;

		if (BoF3.Intro.TapestryState == 0)
			return;

		for (var section = 0; section < 4; section++)
			DrawTapestrySection(section, scroll, (byte)fade);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawDialoguePageIndicatorHook(short x, short y) {
		BoF3.Gui.OriginalDrawDialoguePageIndicator(x, (short)(y + 2));
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawSkyHook(BoF3.Render.SkyRenderCommand* command) {
		if (BoF3.Terrain.BackgroundDrawFlags == 0)
			return;

		var x = (uint)(0x7FFF - BoF3.Terrain.PositionX) >> 8;
		var y = (uint)(0x8000 - BoF3.Terrain.PositionY) >> 8;
		var bounds = command->Bounds;

		if (x < bounds.X || y < bounds.Y || x > bounds.Z || y > bounds.W)
			return;

		RendererHelpers.SetMode(7, false, true, 149);

		var colours = BoF3.Render.UseAlternateColours ? command->AlternateColours : command->Colours;

		Maths.Vec3b cStart = new(
			(byte)((colours & 31) * 8),
			(byte)(((colours >> 5) & 31) * 8),
			(byte)(((colours >> 10) & 31) * 8)
		);

		Maths.Vec3b cEnd = new(
			(byte)(((colours >> 16) & 31) * 8),
			(byte)(((colours >> 21) & 31) * 8),
			(byte)(((colours >> 26) & 31) * 8)
		);

		ref var prim = ref RendererHelpers.GetPrim<PsyQ.POLY_G4>();
		prim.Value = (int)PsyQ.PrimType.Poly_G4 << 2;
		prim.Vert1 = new(0, 0, 0.01f);
		prim.Vert2 = new(320, 0, 0.01f);
		prim.Vert3 = new(0, 240, 0.01f);
		prim.Vert4 = new(320, 240, 0.01f);
		prim.Colour1 = prim.Colour2 = cStart;
		prim.Colour3 = prim.Colour4 = cEnd;

		BoF3.Render.PushPrim(7, (byte)PsyQ.POLY_G4.UnmanagedSize);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawSelectedFrameOutlineHook(short x, short y, ushort width, ushort height, int pulse, int colour) {
		ref var window = ref BoF3.Gui.CurrentWindow;

		if (!Unsafe.IsNullRef(ref window) && window.Type == 6 && window.State == 11) {
			var col = window.StateParamsU8[3] & 1;
			var panelX = Gui.GetSlidingWindowX(window.X, 150 + 75 * col, 320 + 75 * col);
			x += (short)(panelX - window.X);
		}

		// TODO: Replace the hooked function entirely to use quads instead of lines

		var cfgMgr = ConfigManager.Instance;
		var scale = cfgMgr.RenderScale;

		x -= (short)Math.Round(scale / 4.0f);
		y -= (short)Math.Round(scale / 4.0f);
		width += (ushort)Math.Round(scale / 2.0f);
		height += (ushort)Math.Round(scale);

		BoF3.Gui.OriginalDrawSelectedFrameOutline(x, y, width, height, pulse, colour);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawStartMenuItemHook(short y, byte index, bool greyed) {
		var x = (320 - 254) / 2;
		var whiteness = BoF3.Gui.StartMenuItemWhiteness[index];

		if (greyed) {
			var c = (byte)(whiteness * 2);

			RendererHelpers.Draw_SPRT(
				x, y, 254, 32, 0, index * 32,
				BoF3.Render.GetTPage(0, 2, 896, 0), BoF3.Render.CreatePaletteIndex(0, 491),
				new(c, c, c), true
			);
		}

		RendererHelpers.Draw_SPRT(
			x, y, 254, 32, 0, index * 32,
			BoF3.Render.GetTPage(0, 1, 896, 0), BoF3.Render.CreatePaletteIndex(32, 483),
			new(whiteness, whiteness, whiteness), greyed
		);
	}


	static unsafe void DrawTapestrySection(int section, short scroll, byte fade) {
		var texturePageX = 320 + section * 128;
		var tpage = BoF3.Render.GetTPage(1, 0, texturePageX, 0);

		RendererHelpers.SetMode(2, false, false, tpage);

		var x = (short)(320 - scroll + 255 * section);
		var textureIndex = (byte)(11 + section);
		var pPrim = BoF3.Render.DrawTitleDemoTextureFrame(x, 24, textureIndex, 2, 0);

		ref var prim = ref Unsafe.AsRef<PsyQ.SPRT>((void*)pPrim);
		prim.Colour1 = new(fade, fade, fade);
	}


	public static unsafe void Enable() {
		BoF3.Gui.HookDrawOverworldRegionPanel(&DrawOverworldRegionPanel_Area016Hook);
		BoF3.Render.HookDrawTitleDemoTextureFrame(&DrawTitleDemoTextureFrameHook);
		BoF3.Intro.HookDrawTapestry(&DrawTapestryHook);
		BoF3.Gui.HookDrawDialoguePageIndicator(&DrawDialoguePageIndicatorHook);
		BoF3.Render.HookDrawSky(&DrawSkyHook);
		BoF3.Gui.HookDrawSelectedFrameOutline(&DrawSelectedFrameOutlineHook);
		BoF3.Gui.HookDrawStartMenuItem(&DrawStartMenuItemHook);
	}
}