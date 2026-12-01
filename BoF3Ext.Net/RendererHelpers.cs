using System;
using System.Runtime.CompilerServices;

namespace BoF3Ext;


static class RendererHelpers {
	public static ref T GetPrim<T>() where T : unmanaged
		=> ref Unsafe.As<Game.Render.PrimBase, T>(ref Game.Render.Prims);

	public static void AdvancePrims<T>() where T : unmanaged
		=> Game.Render.PrimsPointer += Unsafe.SizeOf<T>();

	public static void SetDrawEnv(byte tp, byte abr, int tx, int ty) {
		ref var prim = ref GetPrim<Game.Render.DR_MODETWIN>();

		var tpage = Game.Render.GetTPage(tp, abr, tx, ty);
		Game.Render.Init_DR_MODETWIN(ref prim, 0, 0, tpage, ref Unsafe.NullRef<Game.Render.PSX_RECT>());

		Game.Render.PushPrim(1, (byte)Game.Render.DR_MODETWIN.UnmanagedSize);
	}

	public static void Draw_TILE(int x, int y, int width, int height, Vec3b colour, bool blend) {
		ref var prim = ref GetPrim<Game.Render.TILE>();
		prim.Value = (int)Game.Render.PrimType.Tile << 2;

		prim.Colour1 = colour;
		prim.Vert1 = new(x, y, 0.01f);
		prim.Size = new(width, height);

		if (blend)
			prim.Value |= 1 << 1;

		Game.Render.PushPrim(1, (byte)Game.Render.TILE.UnmanagedSize);
	}

	public static void Draw_SPRT(
		int x, int y, int width, int height, int tx, int ty, ushort tpage, ushort palette, Vec3b colour, bool blend
	) {
		ref var drawPrim = ref GetPrim<Game.Render.DR_MODETWIN>();
		Game.Render.Init_DR_MODETWIN(ref drawPrim, 0, 0, tpage, ref Unsafe.NullRef<Game.Render.PSX_RECT>());
		Game.Render.PushPrim(1, (byte)Game.Render.DR_MODETWIN.UnmanagedSize);

		ref var prim = ref GetPrim<Game.Render.SPRT>();
		prim.Value = (int)Game.Render.PrimType.Sprt << 2;

		prim.Palette = palette;
		prim.Colour1 = colour;
		prim.Vert1 = new(x, y, 0.01f);
		prim.Uv1 = new((byte)tx, (byte)ty);
		prim.Size = new((ushort)width, (ushort)height);

		if (blend)
			prim.Value |= 1 << 1;

		Game.Render.PushPrim(1, (byte)Game.Render.SPRT.UnmanagedSize);
	}

	public static void Draw_POLY_F4(Vec2i v1, Vec2i v2, Vec2i v3, Vec2i v4, Vec3b colour, bool blend) {
		ref var prim = ref GetPrim<Game.Render.POLY_F4>();
		prim.Value = (int)Game.Render.PrimType.Poly_F4 << 2;

		prim.Colour1 = colour;
		prim.Vert1 = new(v1.X, v1.Y, 0.01f);
		prim.Vert2 = new(v2.X, v2.Y, 0.01f);
		prim.Vert3 = new(v3.X, v3.Y, 0.01f);
		prim.Vert4 = new(v4.X, v4.Y, 0.01f);

		if (blend)
			prim.Value |= 1 << 1;

		Game.Render.PushPrim(1, (byte)Game.Render.POLY_F4.UnmanagedSize);
	}

	public static void DRAW_POLY_FT4(
		Vec2i v1, Vec2i v2, Vec2i v3, Vec2i v4,
		Vec2b uv1, Vec2b uv2, Vec2b uv3, Vec2b uv4,
		ushort tpage, ushort palette,
		Vec3b colour, bool blend
	) {
		ref var prim = ref GetPrim<Game.Render.POLY_FT4>();
		prim.Value = (int)Game.Render.PrimType.Poly_FT4 << 2;

		prim.Palette = palette;
		prim.TPage = tpage;
		prim.Colour1 = colour;
		prim.Vert1 = new(v1.X, v1.Y, 0.01f);
		prim.Vert2 = new(v2.X, v2.Y, 0.01f);
		prim.Vert3 = new(v3.X, v3.Y, 0.01f);
		prim.Vert4 = new(v4.X, v4.Y, 0.01f);
		prim.Uv1 = uv1;
		prim.Uv2 = uv2;
		prim.Uv3 = uv3;
		prim.Uv4 = uv4;

		if (blend)
			prim.Value |= 1 << 1;

		Game.Render.PushPrim(1, (byte)Game.Render.POLY_FT4.UnmanagedSize);
	}

	public static void DrawBorderedPanel(int x, int y, int width, int height, Vec3b colour, bool blend = true) {
		SetDrawEnv(0, 0, 960, 0);

		// Background
		Draw_TILE(x, y + 2, width, height - 4, colour, blend);

		// Background top
		Draw_POLY_F4(new(x + 2, y), new(x + width - 2, y), new(x, y + 2), new(x + width, y + 2), colour, blend);

		// Background bottom
		Draw_POLY_F4(
			new(x, y + height - 2),
			new(x + width, y + height - 2),
			new(x + 2, y + height),
			new(x + width - 2, y + height),
			colour,
			blend
		);

		SetDrawEnv(0, 1, 960, 0);

		// Top line
		Draw_TILE(x + 2, y + 2, width - 4, 1, colour, true);

		// Left line
		Draw_TILE(x + 2, y + 2, 1, height - 4, colour, true);

		SetDrawEnv(0, 0, 960, 0);

		// Bottom line
		Draw_TILE(x + 2, y + height - 3, width - 4, 1, colour, true);

		// Right line
		Draw_TILE(x + width - 3, y + 2, 1, height - 4, colour, true);
	}

	public static void DrawDialogueBackground(int x, int y, int width, int height) {
		SetDrawEnv(0, 0, 960, 0);

		Draw_TILE(x, y, width + 1, height + 1, new(0, 0, 0), true);

		SetWindowTextureWindow(0, 240, 16, 16, 15);

		ref var prim = ref GetPrim<Game.Render.POLY_GT4>();
		prim.Value = (byte)(((int)Game.Render.PrimType.Poly_GT4 << 2) | 2);

		prim.Colour1 = new(255, 255, 255);
		prim.Colour2 = prim.Colour3 = prim.Colour4 = prim.Colour1;

		prim.Vert1 = new(x, y, 0.01f);
		prim.Vert2 = new(x + width + 1, y, 0.01f);
		prim.Vert3 = new(x, y + height + 1, 0.01f);
		prim.Vert4 = new(x + width + 1, y + height + 1, 0.01f);

		prim.Uv1 = new(0, 0);
		prim.Uv2 = new((byte)width, 0);
		prim.Uv3 = new(0, (byte)height);
		prim.Uv4 = new((byte)width, (byte)height);

		var paletteIdx = Game.World.PersistentStateData.WindowColour;

		prim.Palette = (ushort)((481 << 6) | ((16 + paletteIdx * 32) >> 4));
		prim.TPage = Game.Render.GetTPage(0, 0, 960, 0);

		Game.Render.PushPrim(1, (byte)Game.Render.POLY_GT4.UnmanagedSize);

		SetWindowTextureWindow(0, 0, 256, 256, 5);
	}

	public static void DrawDialogueBorder(int x, int y, int width, int height) {
		var textureId = Renderer.Instance.DialogueBorderTextureId;

		ReadOnlySpan<int> xEdges = [x, x + 2, x + width - 2, x + width];
		ReadOnlySpan<int> yEdges = [y, y + 2, y + height - 2, y + height];

		for (int row = 0; row < 3; row++) {
			for (int col = 0; col < 3; col++) {
				if (row == 1 && col == 1)
					continue;

				var sliceWidth = xEdges[col + 1] - xEdges[col];
				var sliceHeight = yEdges[row + 1] - yEdges[row];

				if (sliceWidth <= 0 || sliceHeight <= 0)
					continue;

				DrawTextureFrame(
					textureId,
					new(col / 3f, row / 3f, (col + 1) / 3f, (row + 1) / 3f),
					xEdges[col],
					yEdges[row],
					sliceWidth,
					sliceHeight
				);
			}
		}
	}

	public static void SetWindowTextureWindow(short x, short y, short width, short height, ushort tpage) {
		ref var rect = ref GetPrim<Game.Render.PSX_RECT>();
		rect = new(x, y, width, height);

		AdvancePrims<Game.Render.PSX_RECT>();

		ref var prim = ref GetPrim<Game.Render.DR_MODETWIN>();

		Game.Render.Init_DR_MODETWIN(ref prim, 0, 0, tpage, ref rect);
		Game.Render.PushPrim(1, (byte)Game.Render.DR_MODETWIN.UnmanagedSize);
	}

	public static void DrawTextureFrame(uint textureId, Vec4f srcRect, int x, int y, int width, int height) {
		ref var prim = ref GetPrim<Game.Render.Prim_GlTextureFrame>();
		prim.Value = (int)Game.Render.PrimType.GlTextureFrame << 2;
		prim.Colour1 = new(128, 128, 128);

		prim.Vert1 = new(x, y, 0.01f);
		prim.Size = new(width, height);
		prim.TextureId = textureId;
		prim.SrcRect = srcRect;

		Game.Render.PushPrim(1, (byte)Game.Render.Prim_GlTextureFrame.UnmanagedSize);
	}

	public static void DrawConfigBackgroundWindow(int x, int y, int columns, int rows) {
		ref var rect = ref GetPrim<Game.Render.PSX_RECT>();
		rect = new(0, 0, 256, 256);

		AdvancePrims<Game.Render.PSX_RECT>();

		var tpage = Game.Render.GetTPage(0, 0, 832, 256);

		ref var drawPrim = ref GetPrim<Game.Render.DR_MODETWIN>();

		Game.Render.Init_DR_MODETWIN(ref drawPrim, 0, 0, tpage, ref rect);
		Game.Render.PushPrim(1, (byte)Game.Render.DR_MODETWIN.UnmanagedSize);

		var x1 = (short)x;
		var y1 = (short)y;
		var x2 = (short)(x + 8 * columns - 16);
		var y2 = (short)(y + 8 * rows - 16);

		// Top-left
		Game.Gui.DrawUiPart(x1, y1, 35, 1);

		// Top-right
		Game.Gui.DrawUiPart(x2, y1, 38, 1);

		// Bottom-left
		Game.Gui.DrawUiPart(x1, y2, 39, 1);

		// Bottom-right
		Game.Gui.DrawUiPart(x2, y2, 41, 1);

		Vec3b colour = new(128, 128, 128);
		var palette = Game.Render.CreatePaletteIndex(176, 481);


		static void DrawRepeating(
			Game.Render.PSX_RECT rect,
			int x,
			int y,
			int width,
			int height,
			int tx,
			int ty,
			ushort tpage,
			Vec3b colour,
			ushort palette
		) {
			ref var rectPrim = ref GetPrim<Game.Render.PSX_RECT>();
			rectPrim = rect;

			AdvancePrims<Game.Render.PSX_RECT>();

			ref var drawPrim = ref GetPrim<Game.Render.DR_MODETWIN>();

			Game.Render.Init_DR_MODETWIN(ref drawPrim, 0, 0, tpage, ref rectPrim);
			Game.Render.PushPrim(1, (byte)Game.Render.DR_MODETWIN.UnmanagedSize);

			ref var prim = ref GetPrim<Game.Render.SPRT>();
			Game.Render.Init_SPRT(ref prim);

			prim.Vert1.X = x;
			prim.Vert1.Y = y;
			prim.Uv1 = new((byte)tx, (byte)ty);
			prim.Size = new((ushort)width, (ushort)height);
			prim.Colour1 = colour;
			prim.Palette = palette;

			Game.Render.PushPrim(1, (byte)Game.Render.SPRT.UnmanagedSize);
		}


		var hWidth = 8 * columns - 32;
		var vHeight = 8 * rows - 32;

		// Top
		DrawRepeating(new(112, 152, 8, 8), x + 16, y, hWidth, 8, 0, 0, tpage, colour, palette);

		// Bottom
		DrawRepeating(new(152, 160, 8, 8), x + 16, y + 8 * rows - 8, hWidth, 8, 0, 0, tpage, colour, palette);

		// Left
		DrawRepeating(new(176, 152, 8, 8), x, y + 16, 8, vHeight, 0, 0, tpage, colour, palette);

		// Right
		DrawRepeating(new(176, 160, 8, 8), x + 8 * columns - 8, y + 16, 8, vHeight, 0, 0, tpage, colour, palette);

		// Middle
		DrawRepeating(new(112, 160, 8, 8), x + 8, y + 8, 8 * columns - 16, 8 * rows - 16, 0, 0, tpage, colour, palette);
	}

	public static unsafe nint DrawString(
		ref short x, ref short y, short startX,
		Game.Render.TextColour colour, int len, GameString text,
		short glyphWidth, short glyphHeight, int lineHeight
	) {
		var p = text.Pointer;

		if (Unsafe.ReadUnaligned<uint>(p) == 0x600DBEEFu)
			p = (byte*)Unsafe.ReadUnaligned<nuint>(p + 4);

		var prevColour = (Game.Render.TextColour)0;
		var advance = (int)Math.Round(
			GlyphManager.Instance.ScaledGlyphAdvance * glyphWidth / 12.0
		);

		for (; *p != 0 && len != 0; --len) {
			ushort charCode = *p++;

			switch (charCode) {
				case 1:
				case '\n': {
					x = startX;
					y = (short)(y + lineHeight);

					continue;
				}

				case 5: {
					prevColour = colour;
					colour = (Game.Render.TextColour)(*p++);

					continue;
				}

				case 6: {
					colour = prevColour;

					continue;
				}

				case 7: {
					ref var buffer = ref Game.Text.TextParameterBuffers[*p++];
					GameString parameter = new((byte*)Unsafe.AsPointer(ref buffer[0]));

					DrawString(ref x, ref y, startX, colour, 32, parameter, glyphWidth, glyphHeight, lineHeight);

					continue;
				}
			}

			if ((charCode & 0x80) != 0)
				charCode = (ushort)(((charCode & 0x7F) << 8) | *p++);

			if (charCode != ' ') {
				ref var prim = ref RendererHelpers.GetPrim<Game.Render.Prim_TextGlyph>();
				prim.CharCode = charCode;

				Game.Render.DrawGlyph(x, y, glyphWidth, glyphHeight, 0, 0, (ushort)(((byte)colour & 0xF) | 0x7800));
			}

			x = (short)(x + advance);
		}

		return (nint)(p + 1);
	}

	public static void DrawString(
		short x, short y, Game.Render.TextColour colour, int len, GameString text, short glyphWidth, short glyphHeight
	) {
		DrawString(ref x, ref y, x, colour, len, text, glyphWidth, glyphHeight, 0);
	}
}