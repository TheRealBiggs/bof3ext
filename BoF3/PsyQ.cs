using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

using BoF3Ext.Generators;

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