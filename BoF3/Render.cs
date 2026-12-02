using System;

using BoF3Ext.Generators;

namespace BoF3;


public static unsafe partial class Render {
	public enum TextColour : byte {
		White,
		PeriwinkleBlue,
		LightRed,
		SkyBlue,
		PineappleYellow,
		Pink,
		Green,
		StoneGrey,
		Gainsboro,
		SlateBlue = 10,
		LightGrey,
		ChartreuseYellow,
		LightBlue,
		Lead,
		Black
	}

	public struct ENV {
		public PsyQ.DISPENV Disp;
		public PsyQ.DRAWENV Draw;
		public Array8<nint> OrderingTable;
	}

	public struct TextureBlockInfo {
		public short RelX;
		public sbyte RelY;
		public byte Size;
		public ushort TPage;
		public byte Tx;
		public byte Ty;
	}

	public struct SkyRenderCommand {
		public uint Command;
		public Maths.Vec4b Bounds;
		public uint Colours;
		public uint AlternateColours;
	}


	[GameFunction(0x404560)]
	public static partial void DrawOverworldUiTextureFrame(short x, short y, byte index);

	[GameFunction(0x444340, hookable: true)]
	public static partial void DrawNumTiny(short x, short y, TextColour colour, ushort value);

	[GameFunction(0x454960)]
	public static partial void LoadPalettes();

	[GameFunction(0x461E50)]
	public static partial void PushPrim(byte index, byte size);

	[GameFunction(0x461F00)]
	public static partial void LoadTextures();

	[GameFunction(0x462560, hookable: true)]
	public static partial nint DrawTitleDemoTextureFrame(
		short x, short y, byte frameIndex, byte drawIndex, byte translucent
	);

	[GameFunction(0x4FD230)]
	public static partial void ResetPrimBuffers();

	[GameFunction(0x4FD290)]
	public static partial void LinkPrimBuffers();

	[GameFunction(0x516B30, hookable: true)]
	public static partial nint DrawStringNormal(short x, short y, TextColour colour, byte len, GameString text);

	[GameFunction(0x516D50)]
	public static partial void DrawGlyph(
		short x, short y, short width, short height, short tx, sbyte ty, ushort paletteIndex
	);

	[GameFunction(0x516E70, hookable: true)]
	public static partial nint DrawStringSmall(short x, short y, TextColour colour, byte len, GameString text);

	[GameFunction(0x516F60, hookable: true)]
	public static partial void DrawStringLarge(short x, short y, TextColour colour, GameString text);

	[GameFunction(0x517090, hookable: true)]
	public static partial void DrawStringNumFont(short x, short y, TextColour colour, GameString text);

	[GameFunction(0x571BE0, hookable: true)]
	public static partial void DrawSky(ref SkyRenderCommand command);

	[GameFunction(0x588C90, hookable: true)]
	public static partial void DrawStartMenuLogo(short x, short y, byte spriteIndex, byte drawIndex);

	[GameFunction(0x5935B0, hookable: true)]
	public static partial void DrawCurrentActorSprite();

	[GameFunction(0x59EA70, hookable: true)]
	public static partial void LoadImage2(nint rect, nint data);

	[GameFunction(0x59EB00, hookable: true)]
	public static partial void LoadImage(nint rect, nint data);

	[GameFunction(0x5A7710)]
	public static partial void Init_SPRT(ref PsyQ.SPRT prim);

	[GameFunction(0x5A77C0)]
	public static partial void Init_DR_MODETWIN(
		ref PsyQ.PC_DR_MODETWIN prim, int allowDraw, int enableDither, ushort tpage, ref PsyQ.RECT rect
	);

	[GameFunction(0x5A7960)]
	public static partial void ClearOTagR(nint orderingTable, int count);

	[GameFunction(0x5A79A0)]
	public static partial ushort GetTPage(byte tp, byte abr, int tx, int ty);

	[GameFunction(0x5A79E0)]
	public static partial ushort CreatePaletteIndex(ushort x, ushort y);

	[GameFunction(0x5A7AA0)]
	public static partial void InitGeom();

	[GameFunction(0x5A7AE0, hookable: true)]
	public static partial void SetGeomOffset(int x, int y);

	[GameFunction(0x5A7B00)]
	public static partial void SetGeomScreen(int distance);


	[GameVariable(0x6BEA18, arrayLength: 2048)]
	public static partial Span<TextureBlockInfo> TextureBlockInfos { get; set; }

	[GameVariable(0x7CC374)]
	public static partial int TextureBlockInfoCount { get; set; }

	[GameVariable(0x7DE790)]
	public static partial int GeomOffsetX { get; set; }

	[GameVariable(0x7DECE0)]
	public static partial ref PsyQ.DISPENV DispEnv { get; }

	[GameVariable(0x7DED00)]
	public static partial ref PsyQ.DRAWENV DrawEnv { get; }

	[GameVariable(0x7E0670, isPointer: true)]
	public static partial ref PsyQ.PRIM Prims { get; }

	[GameVariable(0x7E1BE2)]
	public static partial bool UseAlternateColours { get; set; }

	[GameVariable(0x903880, arrayLength: 2)]
	public static partial Span<ENV> Envs { get; set; }

	[GameVariable(0x905B89)]
	public static partial byte CurrentEnvIndex { get; set; }

	[GameVariable(0x905E69)]
	public static partial byte TerrainRefreshCounter { get; set; }

	[GameVariable(0x937F84, isPointer: true)]
	public static partial ref ENV CurrentEnv { get; }
}