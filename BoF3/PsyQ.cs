using BoF3Ext.Generators;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace PsyQ;


public enum PrimType : byte {
	Poly_F3 = 8,
	Poly_FT3,
	Poly_F4,
	Poly_FT4,
	Poly_G3,
	Poly_GT3,
	Poly_G4,
	Poly_GT4,
	Line_F2,
	_UNUSED_0,
	Line_F3,
	Line_F4,
	Line_G2,
	_UNUSED_1,
	Line_G3,
	Line_G4,
	Tile,
	Sprt,
	Tile_1,
	Pc_Glyph,
	Tile_8,
	Sprt_8,
	Tile_16,
	Sprt_16,
	_UNUSED_4,
	Pc_Sprite,

	Pc_Dr_ModeTWin_1 = 56,
	Pc_Dr_ModeTWin_2 = 58,
	Pc_MoveImage,
	Pc_Dr_TWin,

	Gl_TextureFrame = 63,
}

public enum SetDrawEnvFlags : byte {
	AllowDraw = 0x1,
	EnableDither = 0x2,
}


[UnmanagedSizeProperty]
public partial record struct RECT(short X, short Y, short W, short H);

public record struct SVECTOR(short Vx, short Vy, short Vz, short Pad = 0);

public unsafe struct DR_ENV {
	public uint* Tag;
	public fixed uint Code[15];
}

public struct DRAWENV {
	public RECT Clip;
	public ushort OffsetX;
	public ushort OffsetY;
	public RECT TextureWindow;
	public ushort TPage;
	public bool Dtd;
	public bool Dfe;
	public bool IsBg;
	public byte R;
	public byte G;
	public byte B;
	public DR_ENV DrEnv;
}

public struct DISPENV {
	public RECT Disp;
	public RECT Screen;
	public bool IsInter;
	public bool IsRgb24;
	byte pad0;
	byte pad1;
}

public struct PRIM {
	public unsafe void* Tag;
	public Maths.Vec3b Colour1;
	public byte Value;

	public readonly bool Abe
		=> (Value & 2) != 0;

	[UnscopedRef]
	public ref T As<T>() where T : unmanaged
		=> ref Unsafe.As<PRIM, T>(ref this);
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct POLY_F3 {
	PRIM @base;

	public Maths.Vec3f Vert1;
	public Maths.Vec3f Vert2;
	public Maths.Vec3f Vert3;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct POLY_FT3 {
	PRIM @base;

	public Maths.Vec3f Vert1;
	public Maths.Vec2b Uv1;
	public ushort Palette;
	public Maths.Vec3f Vert2;
	public Maths.Vec2b Uv2;
	public ushort TPage;
	public Maths.Vec3f Vert3;
	public Maths.Vec2b Uv3;
	readonly ushort _unused_0;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct POLY_F4 {
	POLY_F3 @base;

	public Maths.Vec3f Vert4;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct POLY_FT4 {
	POLY_FT3 @base;

	public Maths.Vec3f Vert4;
	public Maths.Vec2b Uv4;
	readonly ushort _unused_1;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct POLY_G3 {
	PRIM @base;

	public Maths.Vec3f Vert1;
	public Maths.Vec3b Colour2;
	public Maths.Vec3f Vert2;
	public Maths.Vec3b Colour3;
	public Maths.Vec3f Vert3;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct POLY_GT3 {
	PRIM @base;

	public Maths.Vec3f Vert1;
	public Maths.Vec2b Uv1;
	public ushort Palette;
	public Maths.Vec3b Colour2;
	public Maths.Vec3f Vert2;
	public Maths.Vec2b Uv2;
	public ushort TPage;
	public Maths.Vec3b Colour3;
	public Maths.Vec3f Vert3;
	public Maths.Vec2b Uv3;
	readonly ushort _unused_0;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct POLY_G4 {
	POLY_G3 @base;

	public Maths.Vec3b Colour4;
	public Maths.Vec3f Vert4;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct POLY_GT4 {
	POLY_GT3 @base;

	public Maths.Vec3b Colour4;
	public Maths.Vec3f Vert4;
	public Maths.Vec2b Uv4;
	readonly ushort _unused_1;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct LINE_F2 {
	PRIM @base;

	public Maths.Vec3f Vert1;
	public Maths.Vec3f Vert2;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct LINE_F3 {
	LINE_F2 @base;

	public Maths.Vec3f Vert3;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct LINE_F4 {
	LINE_F3 @base;

	public Maths.Vec3f Vert4;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct LINE_G2 {
	PRIM @base;

	public Maths.Vec3f Vert1;
	public Maths.Vec3b Colour2;
	public Maths.Vec3f Vert2;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct LINE_G3 {
	LINE_G2 @base;

	public Maths.Vec3b Colour3;
	public Maths.Vec3f Vert3;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct LINE_G4 {
	LINE_G3 @base;

	public Maths.Vec3b Colour4;
	public Maths.Vec3f Vert4;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct TILE {
	PRIM @base;

	public Maths.Vec3f Vert1;
	public Maths.Vec2f Size;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct TILE_1 {
	PRIM @base;

	public Maths.Vec3f Vert1;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct TILE_8 {
	TILE_1 @base;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct TILE_16 {
	TILE_1 @base;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct SPRT {
	PRIM @base;

	public Maths.Vec3f Vert1;
	public Maths.Vec2b Uv1;
	public ushort Palette;
	public Maths.Vec2us Size;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct SPRT_8 {
	TILE_1 @base;

	public Maths.Vec2b Uv1;
	public ushort Palette;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct SPRT_16 {
	SPRT_8 @base;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct PC_GLYPH {
	PRIM @base;

	public Maths.Vec2s Vert1;
	public Maths.Vec2b Uv1;
	public ushort PaletteIndex;
	public Maths.Vec2s Vert2;
	public Maths.Vec2b Uv2;
	public ushort CharCode;
	public Maths.Vec2s Vert3;
	public Maths.Vec2b Uv3;
	readonly ushort _unused_0;
	public Maths.Vec2s Vert4;
	public Maths.Vec2b Uv4;
	readonly ushort _unused_1;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct PC_SPRITE {
	PRIM @base;

	public Maths.Vec2f Position;
	public Maths.Vec2f Scale;
	public ushort BlockIndex;
	public ushort BlockCount;
	public ushort Palette;
	public ushort TPage;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct PC_MOVEIMAGE {
	PRIM @base;

	public RECT SrcRect;
	public uint DstX;
	public uint DstY;
}

[UnmanagedSizeProperty]
public partial struct PC_DR_MODETWIN {
	unsafe fixed byte gap0[4];
	public ushort TPage;
	public SetDrawEnvFlags Flags;
	public byte Command;
	public unsafe RECT* rect;
}

[CompositeStruct(nameof(@base))]
[UnmanagedSizeProperty]
public partial struct GL_TEXTUREFRAME {
	PRIM @base;

	public Maths.Vec3f Vert1;
	public Maths.Vec2f Size;
	public uint TextureId;
	public Maths.Vec4f SrcRect;
}


public static partial class PsyQ {
	static IPrimProcessor primProcessor = null!;


	[GameFunction(0x59EA70, hookable: true)]
	public static partial void LoadImage2(nint rect, nint data);

	[GameFunction(0x59EB00, hookable: true)]
	public static partial void LoadImage(nint rect, nint data);

	[GameFunction(0x5A7710)]
	public static partial void SetSprt(ref SPRT prim);

	[GameFunction(0x5A77C0)]
	public static partial void SetModeTWin(
		ref PC_DR_MODETWIN prim, int allowDraw, int enableDither, ushort tpage, ref RECT rect
	);

	[GameFunction(0x5A7960)]
	public static partial void ClearOTagR(nint orderingTable, int count);

	[GameFunction(0x5A79A0)]
	public static partial ushort GetTPage(byte tp, byte abr, int tx, int ty);

	[GameFunction(0x5A79E0)]
	public static partial ushort GetClut(ushort x, ushort y);

	[GameFunction(0x5A7AA0)]
	public static partial void InitGeom();

	[GameFunction(0x5A7AE0, hookable: true)]
	public static partial void SetGeomOffset(int x, int y);

	[GameFunction(0x5A7B00)]
	public static partial void SetGeomScreen(int distance);


	[GameVariable(0x7DE790)]
	public static partial int GeomOffsetX { get; set; }

	[GameVariable(0x7DECE0)]
	public static partial ref DISPENV DispEnv { get; }

	[GameVariable(0x7DED00)]
	public static partial ref DRAWENV DrawEnv { get; }


	public static void SetPrimProcessor(IPrimProcessor processor)
		=> primProcessor = processor;

	public static void SetDefDrawEnv(ref DRAWENV draw, short x, short y, short width, short height) {
		draw.Clip.X = x;
		draw.Clip.Y = y;
		draw.Clip.W = width;
		draw.Clip.H = height;

		draw.Dtd = true;
		draw.Dfe = true;

		draw.IsBg = false;
		draw.R = draw.G = draw.B = 0;

		draw.TextureWindow = new(0, 0, 256, 256);
	}

	public static unsafe void DrawOTag(ref nint orderingTable) {
		ref var env = ref DrawEnv;

		if (!env.Dfe)
			return;

		var address = orderingTable;

		while (address != -1) {
			var isTerrain = primProcessor.IsTerrainPrim((nuint)address);

			if (!isTerrain && ((nuint)address & 0xFF000000) != 0) {
				address = (nint)((nuint)address & 0xFFFFFF);
			} else if ((nuint)address < 0x9037C0 || (nuint)address >= 0x903800) {
				ref var prim = ref Unsafe.AsRef<PRIM>((void*)address);
				var command = (PrimType)(prim.Value >> 2);

				switch (command) {
					case PrimType.Poly_F3:
						primProcessor.Process_POLY_F3(ref prim.As<POLY_F3>());
						break;

					case PrimType.Poly_FT3:
						primProcessor.Process_POLY_FT3(ref prim.As<POLY_FT3>());
						break;

					case PrimType.Poly_F4:
						primProcessor.Process_POLY_F4(ref prim.As<POLY_F4>());
						break;

					case PrimType.Poly_FT4:
						primProcessor.Process_POLY_FT4(ref prim.As<POLY_FT4>());
						break;

					case PrimType.Poly_G3:
						primProcessor.Process_POLY_G3(ref prim.As<POLY_G3>());
						break;

					case PrimType.Poly_GT3:
						primProcessor.Process_POLY_GT3(ref prim.As<POLY_GT3>());
						break;

					case PrimType.Poly_G4:
						primProcessor.Process_POLY_G4(ref prim.As<POLY_G4>());
						break;

					case PrimType.Poly_GT4:
						primProcessor.Process_POLY_GT4(ref prim.As<POLY_GT4>());
						break;

					case PrimType.Line_F2:
						primProcessor.Process_LINE_F2(ref prim.As<LINE_F2>());
						break;

					case PrimType.Line_F3:
						primProcessor.Process_LINE_F3(ref prim.As<LINE_F3>());
						break;

					case PrimType.Line_F4:
						primProcessor.Process_LINE_F4(ref prim.As<LINE_F4>());
						break;

					case PrimType.Line_G2:
						primProcessor.Process_LINE_G2(ref prim.As<LINE_G2>());
						break;

					case PrimType.Line_G3:
						primProcessor.Process_LINE_G3(ref prim.As<LINE_G3>());
						break;

					case PrimType.Line_G4:
						primProcessor.Process_LINE_G4(ref prim.As<LINE_G4>());
						break;

					case PrimType.Tile:
						primProcessor.Process_TILE(ref prim.As<TILE>());
						break;

					case PrimType.Sprt:
						primProcessor.Process_SPRT(ref prim.As<SPRT>());
						break;

					case PrimType.Tile_1:
						primProcessor.Process_TILE_1(ref prim.As<TILE_1>());
						break;

					case PrimType.Pc_Glyph:
						primProcessor.Process_PC_GLYPH(ref prim.As<PC_GLYPH>());
						break;

					case PrimType.Tile_8:
						primProcessor.Process_TILE_8(ref prim.As<TILE_8>());
						break;

					case PrimType.Sprt_8:
						primProcessor.Process_SPRT_8(ref prim.As<SPRT_8>());
						break;

					case PrimType.Tile_16:
						primProcessor.Process_TILE_16(ref prim.As<TILE_16>());
						break;

					case PrimType.Sprt_16:
						primProcessor.Process_SPRT_16(ref prim.As<SPRT_16>());
						break;

					case PrimType.Pc_Sprite:
						primProcessor.Process_PC_SPRITE(ref prim.As<PC_SPRITE>());
						break;

					case PrimType.Pc_Dr_ModeTWin_1:
					case PrimType.Pc_Dr_ModeTWin_2: {
						ref var p = ref prim.As<PC_DR_MODETWIN>();

						env.Dfe = (p.Flags & SetDrawEnvFlags.AllowDraw) != 0;
						env.Dtd = (p.Flags & SetDrawEnvFlags.EnableDither) != 0;
						env.TPage = p.TPage;

						if (p.rect != null)
							env.TextureWindow = *p.rect;

						break;
					}

					case PrimType.Pc_MoveImage:
						primProcessor.Process_PC_MOVEIMAGE(ref prim.As<PC_MOVEIMAGE>());
						break;

					case PrimType.Pc_Dr_TWin: {
						ref var p = ref prim.As<PC_DR_MODETWIN>();

						env.TextureWindow = *p.rect;

						break;
					}

					case PrimType.Gl_TextureFrame:
						primProcessor.Process_GL_TEXTUREFRAME(ref prim.As<GL_TEXTUREFRAME>());
						break;

					default:
#if DEBUG
						if (prim.Value != 0 && prim.Value != 0x80) {
							var tag = (nuint)prim.Tag;
							var cmd = (byte)command;

							Console.WriteLine(
								$"prim={address:X8} tag={tag:X8} value={prim.Value:X2} command={cmd} terrain={isTerrain}"
							);
						}
#endif
						break;
				}
			}

			address = Unsafe.Read<nint>((void*)address);
		}
	}
}