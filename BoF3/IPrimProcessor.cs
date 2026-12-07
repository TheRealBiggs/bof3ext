
namespace PsyQ;


public interface IPrimProcessor {
	public void Process_POLY_F3(ref POLY_F3 p);
	public void Process_POLY_FT3(ref POLY_FT3 p);
	public void Process_POLY_F4(ref POLY_F4 p);
	public void Process_POLY_FT4(ref POLY_FT4 p);
	public void Process_POLY_G3(ref POLY_G3 p);
	public void Process_POLY_GT3(ref POLY_GT3 p);
	public void Process_POLY_G4(ref POLY_G4 p);
	public void Process_POLY_GT4(ref POLY_GT4 p);
	public void Process_LINE_F2(ref LINE_F2 p);
	public void Process_LINE_F3(ref LINE_F3 p);
	public void Process_LINE_F4(ref LINE_F4 p);
	public void Process_LINE_G2(ref LINE_G2 p);
	public void Process_LINE_G3(ref LINE_G3 p);
	public void Process_LINE_G4(ref LINE_G4 p);
	public void Process_TILE(ref TILE p);
	public void Process_SPRT(ref SPRT p);
	public void Process_TILE_1(ref TILE_1 p);
	public void Process_PC_GLYPH(ref PC_GLYPH p);
	public void Process_TILE_8(ref TILE_8 p);
	public void Process_SPRT_8(ref SPRT_8 p);
	public void Process_TILE_16(ref TILE_16 p);
	public void Process_SPRT_16(ref SPRT_16 p);
	public void Process_PC_SPRITE(ref PC_SPRITE p);
	public void Process_PC_MOVEIMAGE(ref PC_MOVEIMAGE p);
	public void Process_GL_TEXTUREFRAME(ref GL_TEXTUREFRAME p);

	public bool IsTerrainPrim(nuint address);
}