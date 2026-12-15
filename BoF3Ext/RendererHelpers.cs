using System;
using System.Runtime.CompilerServices;

namespace BoF3Ext;


static class RendererHelpers {
	public static ref T GetPrim<T>() where T : unmanaged
		=> ref Unsafe.As<PsyQ.PRIM, T>(ref BoF3.Render.Prims);

	public static void AdvancePrims<T>() where T : unmanaged
		=> BoF3.Render.PrimsPointer += Unsafe.SizeOf<T>();

	public static void SetDrawEnv(byte tp, byte abr, int tx, int ty) {
		var tpage = PsyQ.PsyQ.GetTPage(tp, abr, tx, ty);

		SetMode(1, false, false, tpage);
	}

	public static void Draw_TILE(int x, int y, int width, int height, Maths.Vec3b colour, bool blend) {
		ref var prim = ref GetPrim<PsyQ.TILE>();
		prim.Value = (int)PsyQ.PrimType.Tile << 2;

		prim.Colour1 = colour;
		prim.Vert1 = new(x, y, 0.01f);
		prim.Size = new(width, height);

		if (blend)
			prim.Value |= 1 << 1;

		BoF3.Render.PushPrim(1, (byte)PsyQ.TILE.UnmanagedSize);
	}

	public static void Draw_SPRT(
		int x, int y, int width, int height, int tx, int ty, ushort tpage, ushort palette, Maths.Vec3b colour, bool blend
	) {
		SetMode(1, false, false, tpage);

		ref var prim = ref GetPrim<PsyQ.SPRT>();
		prim.Value = (int)PsyQ.PrimType.Sprt << 2;

		prim.Palette = palette;
		prim.Colour1 = colour;
		prim.Vert1 = new(x, y, 0.01f);
		prim.Uv1 = new((byte)tx, (byte)ty);
		prim.Size = new((ushort)width, (ushort)height);

		if (blend)
			prim.Value |= 1 << 1;

		BoF3.Render.PushPrim(1, (byte)PsyQ.SPRT.UnmanagedSize);
	}

	public static void Draw_POLY_F4(
		Maths.Vec2i v1, Maths.Vec2i v2, Maths.Vec2i v3, Maths.Vec2i v4, Maths.Vec3b colour, bool blend
	) {
		ref var prim = ref GetPrim<PsyQ.POLY_F4>();
		prim.Value = (int)PsyQ.PrimType.Poly_F4 << 2;

		prim.Colour1 = colour;
		prim.Vert1 = new(v1.X, v1.Y, 0.01f);
		prim.Vert2 = new(v2.X, v2.Y, 0.01f);
		prim.Vert3 = new(v3.X, v3.Y, 0.01f);
		prim.Vert4 = new(v4.X, v4.Y, 0.01f);

		if (blend)
			prim.Value |= 1 << 1;

		BoF3.Render.PushPrim(1, (byte)PsyQ.POLY_F4.UnmanagedSize);
	}

	public static void Draw_POLY_FT4(
		Maths.Vec2i v1, Maths.Vec2i v2, Maths.Vec2i v3, Maths.Vec2i v4,
		Maths.Vec2b uv1, Maths.Vec2b uv2, Maths.Vec2b uv3, Maths.Vec2b uv4,
		ushort tpage, ushort palette,
		Maths.Vec3b colour, bool blend
	) {
		ref var prim = ref GetPrim<PsyQ.POLY_FT4>();
		prim.Value = (int)PsyQ.PrimType.Poly_FT4 << 2;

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

		BoF3.Render.PushPrim(1, (byte)PsyQ.POLY_FT4.UnmanagedSize);
	}

	public static void DrawBorderedPanel(int x, int y, int width, int height, Maths.Vec3b colour, bool blend = true) {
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

		SetTextureWindow(0, 240, 16, 16, 15);

		ref var prim = ref GetPrim<PsyQ.POLY_GT4>();
		prim.Value = ((int)PsyQ.PrimType.Poly_GT4 << 2) | 2;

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

		var paletteIdx = BoF3.World.PersistentStateData.WindowColour;

		prim.Palette = (ushort)((481 << 6) | ((16 + paletteIdx * 32) >> 4));
		prim.TPage = PsyQ.PsyQ.GetTPage(0, 0, 960, 0);

		BoF3.Render.PushPrim(1, (byte)PsyQ.POLY_GT4.UnmanagedSize);

		SetTextureWindow(0, 0, 256, 256, 5);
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

	public static void SetTextureWindow(short x, short y, short width, short height, ushort tpage) {
		ref var rect = ref GetPrim<PsyQ.RECT>();
		rect = new(x, y, width, height);

		AdvancePrims<PsyQ.RECT>();

		ref var prim = ref GetPrim<PsyQ.PC_DR_MODETWIN>();

		PsyQ.PsyQ.SetModeTWin(ref prim, 0, 0, tpage, ref rect);
		BoF3.Render.PushPrim(1, (byte)PsyQ.PC_DR_MODETWIN.UnmanagedSize);
	}

	public static void SetMode(int otIdx, bool allowDraw, bool enableDither, ushort tpage) {
		ref var prim = ref GetPrim<PsyQ.PC_DR_MODETWIN>();

		PsyQ.PsyQ.SetModeTWin(
			ref prim,
			allowDraw ? 1 : 0,
			enableDither ? 1 : 0,
			tpage,
			ref Unsafe.NullRef<PsyQ.RECT>()
		);

		BoF3.Render.PushPrim((byte)otIdx, (byte)PsyQ.PC_DR_MODETWIN.UnmanagedSize);
	}

	public static void DrawTextureFrame(uint textureId, Maths.Vec4f srcRect, int x, int y, int width, int height) {
		ref var prim = ref GetPrim<PsyQ.GL_TEXTUREFRAME>();
		prim.Value = (int)PsyQ.PrimType.Gl_TextureFrame << 2;
		prim.Colour1 = new(128, 128, 128);

		prim.Vert1 = new(x, y, 0.01f);
		prim.Size = new(width, height);
		prim.TextureId = textureId;
		prim.SrcRect = srcRect;

		BoF3.Render.PushPrim(1, (byte)PsyQ.GL_TEXTUREFRAME.UnmanagedSize);
	}

	public static void DrawConfigBackgroundWindow(int x, int y, int columns, int rows) {
		ref var rect = ref GetPrim<PsyQ.RECT>();
		rect = new(0, 0, 256, 256);

		AdvancePrims<PsyQ.RECT>();

		var tpage = PsyQ.PsyQ.GetTPage(0, 0, 832, 256);

		ref var drawPrim = ref GetPrim<PsyQ.PC_DR_MODETWIN>();

		PsyQ.PsyQ.SetModeTWin(ref drawPrim, 0, 0, tpage, ref rect);
		BoF3.Render.PushPrim(1, (byte)PsyQ.PC_DR_MODETWIN.UnmanagedSize);

		var x1 = (short)x;
		var y1 = (short)y;
		var x2 = (short)(x + 8 * columns - 16);
		var y2 = (short)(y + 8 * rows - 16);

		// Top-left
		BoF3.Gui.DrawUiPart(x1, y1, 35, 1);

		// Top-right
		BoF3.Gui.DrawUiPart(x2, y1, 38, 1);

		// Bottom-left
		BoF3.Gui.DrawUiPart(x1, y2, 39, 1);

		// Bottom-right
		BoF3.Gui.DrawUiPart(x2, y2, 41, 1);

		Maths.Vec3b colour = new(128, 128, 128);
		var palette = PsyQ.PsyQ.GetClut(176, 481);


		static void DrawRepeating(
			PsyQ.RECT rect,
			int x,
			int y,
			int width,
			int height,
			int tx,
			int ty,
			ushort tpage,
			Maths.Vec3b colour,
			ushort palette
		) {
			ref var rectPrim = ref GetPrim<PsyQ.RECT>();
			rectPrim = rect;

			AdvancePrims<PsyQ.RECT>();

			ref var drawPrim = ref GetPrim<PsyQ.PC_DR_MODETWIN>();

			PsyQ.PsyQ.SetModeTWin(ref drawPrim, 0, 0, tpage, ref rectPrim);
			BoF3.Render.PushPrim(1, (byte)PsyQ.PC_DR_MODETWIN.UnmanagedSize);

			ref var prim = ref GetPrim<PsyQ.SPRT>();
			PsyQ.PsyQ.SetSprt(ref prim);

			prim.Vert1.X = x;
			prim.Vert1.Y = y;
			prim.Uv1 = new((byte)tx, (byte)ty);
			prim.Size = new((ushort)width, (ushort)height);
			prim.Colour1 = colour;
			prim.Palette = palette;

			BoF3.Render.PushPrim(1, (byte)PsyQ.SPRT.UnmanagedSize);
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

	public static Maths.Vec2s GameToScreen(int x, int y) {
		var scale = ConfigManager.Instance.RenderScale;

		return new((short)Math.Round(x * scale), (short)Math.Round(y * scale));
	}

	public static unsafe nint DrawString(
		ref int x, ref int y, int startX,
		BoF3.Render.TextColour colour, int len, BoF3.GameString text,
		short glyphWidth, short glyphHeight, int lineHeight,
		short clipTop = 0, sbyte clipBottom = 0
	) {
		var p = text.Pointer;

		if (Unsafe.ReadUnaligned<uint>(p) == 0x600DBEEFu)
			p = (byte*)Unsafe.ReadUnaligned<nuint>(p + 4);

		var prevColour = (BoF3.Render.TextColour)0;
		var advance = (int)Math.Round(GlyphManager.Instance.ScaledGlyphAdvance * glyphWidth / 12.0f);
		var top = (int)Math.Round(clipTop * glyphHeight / 12.0f);
		var bottom = (int)Math.Round(clipBottom * glyphHeight / 12.0f);

		for (; *p != 0 && len != 0; --len) {
			ushort charCode = *p++;

			switch (charCode) {
				case 1:
				case '\n': {
					x = startX;
					y += lineHeight;

					continue;
				}

				case 5: {
					prevColour = colour;
					colour = (BoF3.Render.TextColour)(*p++);

					continue;
				}

				case 6: {
					colour = prevColour;

					continue;
				}

				case 7: {
					ref var buffer = ref BoF3.Text.TextParameterBuffers[*p++];
					BoF3.GameString parameter = new((byte*)Unsafe.AsPointer(ref buffer[0]));

					DrawString(
						ref x,
						ref y,
						startX,
						colour,
						32,
						parameter,
						glyphWidth,
						glyphHeight,
						lineHeight,
						clipTop,
						clipBottom
					);

					continue;
				}

				case 0x1C:
				case 0x1D:
				case 0x1E:
				case 0x1F: {
					Span<BoF3.Input.ButtonMappingId> ACTIONS = [
						BoF3.Input.ButtonMappingId.Move,
						BoF3.Input.ButtonMappingId.Confirm,
						BoF3.Input.ButtonMappingId.Action,
						BoF3.Input.ButtonMappingId.Menu
					];

					var btn = BoF3.Input.CurrentButtonMappings[(int)ACTIONS[charCode - 0x1C]];
					btn &= ~(BoF3.Input.Buttons.L2 | BoF3.Input.Buttons.R2);

					var (btnGlyph, btnColour) = GetButton(btn);

					ref var prim = ref GetPrim<PsyQ.PC_GLYPH>();
					prim.CharCode = btnGlyph;

					BoF3.Render.DrawGlyph(
						(short)x,
						(short)(y + top - clipTop),
						glyphWidth,
						(short)(glyphHeight - bottom),
						clipTop,
						clipBottom,
						(ushort)(((byte)btnColour & 0xF) | 0x7800)
					);

					x += advance;

					continue;
				}
			}

			if ((charCode & 0x80) != 0)
				charCode = (ushort)(((charCode & 0x7F) << 8) | *p++);

			if (charCode == '‡') {
				var renderScale = ConfigManager.Instance.RenderScale;
				x += (int)Math.Round(4 * renderScale);

				DrawTextureFrame(
					Renderer.Instance.ExTextureId, new(0, 0, 1, 1),
					(int)Math.Round(x / renderScale),
					(int)Math.Round(y / renderScale),
					12, 12
				);
			} else if (charCode != ' ') {
				ref var prim = ref GetPrim<PsyQ.PC_GLYPH>();
				prim.CharCode = charCode;

				BoF3.Render.DrawGlyph(
					(short)x,
					(short)(y + top - clipTop),
					glyphWidth,
					(short)(glyphHeight - bottom),
					clipTop,
					clipBottom,
					(ushort)(((byte)colour & 0xF) | 0x7800)
				);
			}

			x += advance;
		}

		return (nint)(p + 1);
	}

	public static void DrawString(
		int x, int y, BoF3.Render.TextColour colour, int len, BoF3.GameString text,
		int glyphWidth, int glyphHeight,
		int lineHeight = 0,
		int clipTop = 0, int clipBottom = 0
	) {
		DrawString(
			ref x, ref y,
			x,
			colour,
			len,
			text,
			(short)glyphWidth, (short)glyphHeight,
			lineHeight,
			(short)clipTop, (sbyte)clipBottom
		);
	}

	public static nint DrawStringNormalCentered(
		int x, int y, BoF3.Render.TextColour colour, byte len, BoF3.GameString text,
		bool horizontal = true, bool vertical = true
	) {
		var glyphSize = (short)Math.Round(12 * ConfigManager.Instance.RenderScale);
		var glyphMgr = GlyphManager.Instance;

		if (horizontal) {
			var length = Math.Min(len, BoF3.Text.GetStringLength(text));
			var advance = (int)Math.Round(glyphMgr.ScaledGlyphAdvance * glyphSize / 12.0f);

			x -= length * advance / 2;
		}

		if (vertical)
			y -= (int)Math.Round((glyphMgr.ScaledGlyphBaseline - glyphMgr.ScaledCapHeight / 2) * glyphSize / 12.0f);

		var clip = BoF3.Render.GlyphClipOffsets[(byte)colour >> 4];

		return DrawString(
			ref x, ref y, x, colour, len, text, glyphSize, glyphSize, glyphSize, clip.X, (sbyte)clip.Y
		);
	}

	public static nint DrawStringSmallCentered(
		int x, int y, BoF3.Render.TextColour colour, byte len, BoF3.GameString text,
		bool horizontal = true, bool vertical = true
	) {
		var scale = ConfigManager.Instance.RenderScale;
		var glyphSize = (short)Math.Round(10 * scale);
		var glyphMgr = GlyphManager.Instance;

		if (horizontal) {
			var length = Math.Min(len, BoF3.Text.GetStringLength(text));
			var advance = (int)Math.Round(glyphMgr.ScaledGlyphAdvance * glyphSize / 12.0f);

			x -= length * advance / 2;
		}

		if (vertical)
			y -= (int)Math.Round((glyphMgr.ScaledGlyphBaseline - glyphMgr.ScaledCapHeight / 2) * glyphSize / 12.0f);

		return DrawString(ref x, ref y, x, colour, len, text, glyphSize, glyphSize, (int)Math.Round(9 * scale));
	}

	public static (char glyph, BoF3.Render.TextColour colour) GetButton(BoF3.Input.Buttons button)
		=> button switch {
			BoF3.Input.Buttons.Circle => ('◯', BoF3.Render.TextColour.LightRed),
			BoF3.Input.Buttons.Cross => ('☓', BoF3.Render.TextColour.PeriwinkleBlue),
			BoF3.Input.Buttons.Square => ('⬜', BoF3.Render.TextColour.Pink),
			BoF3.Input.Buttons.Triangle => ('△', BoF3.Render.TextColour.Green),
			BoF3.Input.Buttons.L1 => ('⮪', BoF3.Render.TextColour.White),
			BoF3.Input.Buttons.R1 => ('⮫', BoF3.Render.TextColour.White),
			BoF3.Input.Buttons.Start => ('▭', BoF3.Render.TextColour.White),
			_ => ('?', BoF3.Render.TextColour.White)
		};
}