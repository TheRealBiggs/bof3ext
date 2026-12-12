using System;
using System.Runtime.CompilerServices;

using Silk.NET.OpenGL;

namespace BoF3Ext;


partial class Renderer : PsyQ.IPrimProcessor {
	public void Process_POLY_F3(ref PsyQ.POLY_F3 p) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		GetBlendAndAlpha(ref p, env.TPage, out bool blendEnabled, out int blendMode, out float alpha);

		var cmd = CreateOrGetDrawCommand(DrawCommandType.Psx, -1, blendEnabled, blendMode, env.TextureWindow);

		Maths.Vec4f c = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, alpha);

		var count = (uint)cmd.Verts.Count;

		cmd.Verts.Add(new(p.Vert1, c, new(0, 0), -1, 0));
		cmd.Verts.Add(new(p.Vert2, c, new(0, 0), -1, 0));
		cmd.Verts.Add(new(p.Vert3, c, new(0, 0), -1, 0));

		cmd.Indices.Add(count); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 2);
	}

	public void Process_POLY_FT3(ref PsyQ.POLY_FT3 p) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		int mintx = Math.Min(p.Uv1.X, Math.Min(p.Uv2.X, p.Uv3.X));
		int maxtx = Math.Max(p.Uv1.X, Math.Max(p.Uv2.X, p.Uv3.X));
		int minty = Math.Min(p.Uv1.Y, Math.Min(p.Uv2.Y, p.Uv3.Y));
		int maxty = Math.Max(p.Uv1.Y, Math.Max(p.Uv2.Y, p.Uv3.Y));
		int tw = maxtx - mintx;
		int th = maxty - minty;

#if DEBUG
		if (ConfigManager.Instance.DumpTextures)
			TextureReplacer.Instance.DumpFrame(mintx, minty, tw, th, p.TPage, p.Palette);
#endif

		var rtex = TextureReplacer.Instance.GetReplacementTexture(
			mintx, minty, tw, th, p.TPage, p.Palette
		);

		GetBlendAndAlpha(ref p, p.TPage, out bool blendEnabled, out int blendMode, out float alpha);

		ref var textureWindow = ref env.TextureWindow;

		DrawCommand cmd;

		if (rtex.Atlas != null) {
			cmd = CreateOrGetDrawCommand(
				DrawCommandType.ReplacedTexture,
				(int)rtex.Atlas.Id,
				blendEnabled,
				blendMode,
				textureWindow
			);
		} else
			cmd = CreateOrGetDrawCommand(DrawCommandType.Psx, -1, blendEnabled, blendMode, textureWindow);

		Maths.Vec4f c = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, alpha);

		var count = (uint)cmd.Verts.Count;

		if (rtex.Atlas != null) {
			float t1x = p.Uv1.X - mintx, t1y = p.Uv1.Y - minty;
			float t2x = p.Uv2.X - mintx, t2y = p.Uv2.Y - minty;
			float t3x = p.Uv3.X - mintx, t3y = p.Uv3.Y - minty;

			t1x /= tw; t1y /= th;
			t2x /= tw; t2y /= th;
			t3x /= tw; t3y /= th;

			t1x *= rtex.Width; t1y *= rtex.Height;
			t2x *= rtex.Width; t2y *= rtex.Height;
			t3x *= rtex.Width; t3y *= rtex.Height;

			t1x += rtex.X; t1y += rtex.Y;
			t2x += rtex.X; t2y += rtex.Y;
			t3x += rtex.X; t3y += rtex.Y;

			t1x /= rtex.Atlas.Width; t1y /= rtex.Atlas.Height;
			t2x /= rtex.Atlas.Width; t2y /= rtex.Atlas.Height;
			t3x /= rtex.Atlas.Width; t3y /= rtex.Atlas.Height;

			cmd.Verts.Add(new(p.Vert1, c, new(t1x, t1y)));
			cmd.Verts.Add(new(p.Vert2, c, new(t2x, t2y)));
			cmd.Verts.Add(new(p.Vert3, c, new(t3x, t3y)));
		} else {
			var tpage = p.TPage;
			var palette = p.Palette;

			cmd.Verts.Add(new(p.Vert1, c, new(p.Uv1.X, p.Uv1.Y), tpage, palette));
			cmd.Verts.Add(new(p.Vert2, c, new(p.Uv2.X, p.Uv2.Y), tpage, palette));
			cmd.Verts.Add(new(p.Vert3, c, new(p.Uv3.X, p.Uv3.Y), tpage, palette));
		}

		cmd.Indices.Add(count); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 2);
	}

	public void Process_POLY_F4(ref PsyQ.POLY_F4 p) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		GetBlendAndAlpha(ref p, env.TPage, out bool blendEnabled, out int blendMode, out float alpha);

		var cmd = CreateOrGetDrawCommand(DrawCommandType.Psx, -1, blendEnabled, blendMode, env.TextureWindow);

		var v1 = p.Vert1;
		var v2 = p.Vert2;
		var v3 = p.Vert3;
		var v4 = p.Vert4;

		// Widescreen fix for fullscreen rects
		var fullscreen = v1.X == 0 && v1.Y == 0
			&& v2.X is >= 319 and <= 321 && v2.Y == 0
			&& v3.X == 0 && v3.Y is >= 239 and <= 241
			&& v4.X is >= 319 and <= 321 && v4.Y is >= 239 and <= 241;

		if (fullscreen) {
			var cfgMgr = ConfigManager.Instance;
			var left = -cfgMgr.HalfRenderWidthDiff;
			var right = cfgMgr.ScaledRenderWidth + left;

			v1.X = v3.X = left;
			v2.X = v4.X = right;
		}

		Maths.Vec4f c = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, alpha);

		var count = (uint)cmd.Verts.Count;

		cmd.Verts.Add(new(v1, c, new(0, 0), -1, 0));
		cmd.Verts.Add(new(v2, c, new(0, 0), -1, 0));
		cmd.Verts.Add(new(v3, c, new(0, 0), -1, 0));
		cmd.Verts.Add(new(v4, c, new(0, 0), -1, 0));

		cmd.Indices.Add(count); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 2);
		cmd.Indices.Add(count + 2); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 3);
	}

	public void Process_POLY_FT4(ref PsyQ.POLY_FT4 p) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		int mintx = Math.Min(p.Uv1.X, Math.Min(p.Uv2.X, Math.Min(p.Uv3.X, p.Uv4.X)));
		int maxtx = Math.Max(p.Uv1.X, Math.Max(p.Uv2.X, Math.Max(p.Uv3.X, p.Uv4.X)));
		int minty = Math.Min(p.Uv1.Y, Math.Min(p.Uv2.Y, Math.Min(p.Uv3.Y, p.Uv4.Y)));
		int maxty = Math.Max(p.Uv1.Y, Math.Max(p.Uv2.Y, Math.Max(p.Uv3.Y, p.Uv4.Y)));
		int tw = maxtx - mintx;
		int th = maxty - minty;

#if DEBUG
		if (ConfigManager.Instance.DumpTextures)
			TextureReplacer.Instance.DumpFrame(mintx, minty, tw, th, p.TPage, p.Palette);
#endif

		var rtex = TextureReplacer.Instance.GetReplacementTexture(
			mintx, minty, tw, th, p.TPage, p.Palette
		);

		GetBlendAndAlpha(ref p, p.TPage, out bool blendEnabled, out int blendMode, out float alpha);

		ref var textureWindow = ref env.TextureWindow;

		DrawCommand cmd;

		if (rtex.Atlas != null) {
			cmd = CreateOrGetDrawCommand(
				DrawCommandType.ReplacedTexture,
				(int)rtex.Atlas.Id,
				blendEnabled,
				blendMode,
				textureWindow
			);
		} else
			cmd = CreateOrGetDrawCommand(DrawCommandType.Psx, -1, blendEnabled, blendMode, textureWindow);

		Maths.Vec4f c = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, alpha);

		var count = (uint)cmd.Verts.Count;

		if (rtex.Atlas != null) {
			float t1x = p.Uv1.X - mintx, t1y = p.Uv1.Y - minty;
			float t2x = p.Uv2.X - mintx, t2y = p.Uv2.Y - minty;
			float t3x = p.Uv3.X - mintx, t3y = p.Uv3.Y - minty;
			float t4x = p.Uv4.X - mintx, t4y = p.Uv4.Y - minty;

			t1x /= tw; t1y /= th;
			t2x /= tw; t2y /= th;
			t3x /= tw; t3y /= th;
			t4x /= tw; t4y /= th;

			t1x *= rtex.Width; t1y *= rtex.Height;
			t2x *= rtex.Width; t2y *= rtex.Height;
			t3x *= rtex.Width; t3y *= rtex.Height;
			t4x *= rtex.Width; t4y *= rtex.Height;

			t1x += rtex.X; t1y += rtex.Y;
			t2x += rtex.X; t2y += rtex.Y;
			t3x += rtex.X; t3y += rtex.Y;
			t4x += rtex.X; t4y += rtex.Y;

			t1x /= rtex.Atlas.Width; t1y /= rtex.Atlas.Height;
			t2x /= rtex.Atlas.Width; t2y /= rtex.Atlas.Height;
			t3x /= rtex.Atlas.Width; t3y /= rtex.Atlas.Height;
			t4x /= rtex.Atlas.Width; t4y /= rtex.Atlas.Height;

			cmd.Verts.Add(new(p.Vert1, c, new(t1x, t1y)));
			cmd.Verts.Add(new(p.Vert2, c, new(t2x, t2y)));
			cmd.Verts.Add(new(p.Vert3, c, new(t3x, t3y)));
			cmd.Verts.Add(new(p.Vert4, c, new(t4x, t4y)));
		} else {
			var tpage = p.TPage;
			var palette = p.Palette;
			var uvOffset = GetQuadUvOffset(p.Vert1, p.Vert2, p.Vert3, p.Vert4, p.Uv1, p.Uv2, p.Uv3, p.Uv4);

			cmd.Verts.Add(new(p.Vert1, c, new(p.Uv1.X + uvOffset.X, p.Uv1.Y + uvOffset.Y), tpage, palette));
			cmd.Verts.Add(new(p.Vert2, c, new(p.Uv2.X + uvOffset.X, p.Uv2.Y + uvOffset.Y), tpage, palette));
			cmd.Verts.Add(new(p.Vert3, c, new(p.Uv3.X + uvOffset.X, p.Uv3.Y + uvOffset.Y), tpage, palette));
			cmd.Verts.Add(new(p.Vert4, c, new(p.Uv4.X + uvOffset.X, p.Uv4.Y + uvOffset.Y), tpage, palette));
		}

		cmd.Indices.Add(count); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 2);
		cmd.Indices.Add(count + 2); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 3);
	}

	public void Process_POLY_G3(ref PsyQ.POLY_G3 p) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		GetBlendAndAlpha(ref p, env.TPage, out bool blendEnabled, out int blendMode, out float alpha);

		var cmd = CreateOrGetDrawCommand(DrawCommandType.Psx, -1, blendEnabled, blendMode, env.TextureWindow);

		Maths.Vec4f c1 = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, alpha);
		Maths.Vec4f c2 = new(p.Colour2.X / 255f, p.Colour2.Y / 255f, p.Colour2.Z / 255f, alpha);
		Maths.Vec4f c3 = new(p.Colour3.X / 255f, p.Colour3.Y / 255f, p.Colour3.Z / 255f, alpha);

		var count = (uint)cmd.Verts.Count;

		cmd.Verts.Add(new(p.Vert1, c1, new(0, 0), -1, 0));
		cmd.Verts.Add(new(p.Vert2, c2, new(0, 0), -1, 0));
		cmd.Verts.Add(new(p.Vert3, c3, new(0, 0), -1, 0));

		cmd.Indices.Add(count); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 2);
	}

	public void Process_POLY_GT3(ref PsyQ.POLY_GT3 p) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		int mintx = Math.Min(p.Uv1.X, Math.Min(p.Uv2.X, p.Uv3.X));
		int maxtx = Math.Max(p.Uv1.X, Math.Max(p.Uv2.X, p.Uv3.X));
		int minty = Math.Min(p.Uv1.Y, Math.Min(p.Uv2.Y, p.Uv3.Y));
		int maxty = Math.Max(p.Uv1.Y, Math.Max(p.Uv2.Y, p.Uv3.Y));
		int tw = maxtx - mintx;
		int th = maxty - minty;

#if DEBUG
		if (ConfigManager.Instance.DumpTextures)
			TextureReplacer.Instance.DumpFrame(mintx, minty, tw, th, p.TPage, p.Palette);
#endif

		var rtex = TextureReplacer.Instance.GetReplacementTexture(
			mintx, minty, tw, th, p.TPage, p.Palette
		);

		GetBlendAndAlpha(ref p, p.TPage, out bool blendEnabled, out int blendMode, out float alpha);

		ref var textureWindow = ref env.TextureWindow;

		DrawCommand cmd;

		if (rtex.Atlas != null) {
			cmd = CreateOrGetDrawCommand(
				DrawCommandType.ReplacedTexture,
				(int)rtex.Atlas.Id,
				blendEnabled,
				blendMode,
				textureWindow
			);
		} else
			cmd = CreateOrGetDrawCommand(DrawCommandType.Psx, -1, blendEnabled, blendMode, textureWindow);

		Maths.Vec4f c1 = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, alpha);
		Maths.Vec4f c2 = new(p.Colour2.X / 255f, p.Colour2.Y / 255f, p.Colour2.Z / 255f, alpha);
		Maths.Vec4f c3 = new(p.Colour3.X / 255f, p.Colour3.Y / 255f, p.Colour3.Z / 255f, alpha);

		var count = (uint)cmd.Verts.Count;

		if (rtex.Atlas != null) {
			float t1x = p.Uv1.X - mintx, t1y = p.Uv1.Y - minty;
			float t2x = p.Uv2.X - mintx, t2y = p.Uv2.Y - minty;
			float t3x = p.Uv3.X - mintx, t3y = p.Uv3.Y - minty;

			t1x /= tw; t1y /= th;
			t2x /= tw; t2y /= th;
			t3x /= tw; t3y /= th;

			t1x *= rtex.Width; t1y *= rtex.Height;
			t2x *= rtex.Width; t2y *= rtex.Height;
			t3x *= rtex.Width; t3y *= rtex.Height;

			t1x += rtex.X; t1y += rtex.Y;
			t2x += rtex.X; t2y += rtex.Y;
			t3x += rtex.X; t3y += rtex.Y;

			t1x /= rtex.Atlas.Width; t1y /= rtex.Atlas.Height;
			t2x /= rtex.Atlas.Width; t2y /= rtex.Atlas.Height;
			t3x /= rtex.Atlas.Width; t3y /= rtex.Atlas.Height;

			cmd.Verts.Add(new(p.Vert1, c1, new(t1x, t1y)));
			cmd.Verts.Add(new(p.Vert2, c2, new(t2x, t2y)));
			cmd.Verts.Add(new(p.Vert3, c3, new(t3x, t3y)));
		} else {
			var tpage = p.TPage;
			var palette = p.Palette;

			cmd.Verts.Add(new(p.Vert1, c1, new(p.Uv1.X, p.Uv1.Y), tpage, palette));
			cmd.Verts.Add(new(p.Vert2, c2, new(p.Uv2.X, p.Uv2.Y), tpage, palette));
			cmd.Verts.Add(new(p.Vert3, c3, new(p.Uv3.X, p.Uv3.Y), tpage, palette));
		}

		cmd.Indices.Add(count); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 2);
	}

	public void Process_POLY_G4(ref PsyQ.POLY_G4 p) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		GetBlendAndAlpha(ref p, env.TPage, out bool blendEnabled, out int blendMode, out float alpha);

		var cmd = CreateOrGetDrawCommand(DrawCommandType.Psx, -1, blendEnabled, blendMode, env.TextureWindow);

		Maths.Vec4f c1 = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, alpha);
		Maths.Vec4f c2 = new(p.Colour2.X / 255f, p.Colour2.Y / 255f, p.Colour2.Z / 255f, alpha);
		Maths.Vec4f c3 = new(p.Colour3.X / 255f, p.Colour3.Y / 255f, p.Colour3.Z / 255f, alpha);
		Maths.Vec4f c4 = new(p.Colour4.X / 255f, p.Colour4.Y / 255f, p.Colour4.Z / 255f, alpha);

		var v1 = p.Vert1;
		var v2 = p.Vert2;
		var v3 = p.Vert3;
		var v4 = p.Vert4;

		// Widescreen fix for fullscreen rects
		var fullscreen = v1.X == 0 && v1.Y == 0
			&& v2.X is >= 319 and <= 321 && v2.Y == 0
			&& v3.X == 0 && v3.Y is >= 239 and <= 241
			&& v4.X is >= 319 and <= 321 && v4.Y is >= 239 and <= 241;

		if (fullscreen) {
			var cfgMgr = ConfigManager.Instance;
			var left = -cfgMgr.HalfRenderWidthDiff;
			var right = cfgMgr.ScaledRenderWidth + left;

			v1.X = v3.X = left;
			v2.X = v4.X = right;
		}

		var count = (uint)cmd.Verts.Count;

		cmd.Verts.Add(new(v1, c1, new(0, 0), -1, 0));
		cmd.Verts.Add(new(v2, c2, new(0, 0), -1, 0));
		cmd.Verts.Add(new(v3, c3, new(0, 0), -1, 0));
		cmd.Verts.Add(new(v4, c4, new(0, 0), -1, 0));

		cmd.Indices.Add(count); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 2);
		cmd.Indices.Add(count + 2); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 3);
	}

	public void Process_POLY_GT4(ref PsyQ.POLY_GT4 p) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		int mintx = Math.Min(p.Uv1.X, Math.Min(p.Uv2.X, Math.Min(p.Uv3.X, p.Uv4.X)));
		int maxtx = Math.Max(p.Uv1.X, Math.Max(p.Uv2.X, Math.Max(p.Uv3.X, p.Uv4.X)));
		int minty = Math.Min(p.Uv1.Y, Math.Min(p.Uv2.Y, Math.Min(p.Uv3.Y, p.Uv4.Y)));
		int maxty = Math.Max(p.Uv1.Y, Math.Max(p.Uv2.Y, Math.Max(p.Uv3.Y, p.Uv4.Y)));
		int tw = maxtx - mintx;
		int th = maxty - minty;

#if DEBUG
		if (ConfigManager.Instance.DumpTextures)
			TextureReplacer.Instance.DumpFrame(mintx, minty, tw, th, p.TPage, p.Palette);
#endif

		var rtex = TextureReplacer.Instance.GetReplacementTexture(
			mintx, minty, tw, th, p.TPage, p.Palette
		);

		GetBlendAndAlpha(ref p, p.TPage, out bool blendEnabled, out int blendMode, out float alpha);

		ref var textureWindow = ref env.TextureWindow;

		DrawCommand cmd;

		if (rtex.Atlas != null) {
			cmd = CreateOrGetDrawCommand(
				DrawCommandType.ReplacedTexture,
				(int)rtex.Atlas.Id,
				blendEnabled,
				blendMode,
				textureWindow
			);
		} else
			cmd = CreateOrGetDrawCommand(DrawCommandType.Psx, -1, blendEnabled, blendMode, textureWindow);

		Maths.Vec4f c1 = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, alpha);
		Maths.Vec4f c2 = new(p.Colour2.X / 255f, p.Colour2.Y / 255f, p.Colour2.Z / 255f, alpha);
		Maths.Vec4f c3 = new(p.Colour3.X / 255f, p.Colour3.Y / 255f, p.Colour3.Z / 255f, alpha);
		Maths.Vec4f c4 = new(p.Colour4.X / 255f, p.Colour4.Y / 255f, p.Colour4.Z / 255f, alpha);

		var count = (uint)cmd.Verts.Count;

		if (rtex.Atlas != null) {
			float t1x = p.Uv1.X - mintx, t1y = p.Uv1.Y - minty;
			float t2x = p.Uv2.X - mintx, t2y = p.Uv2.Y - minty;
			float t3x = p.Uv3.X - mintx, t3y = p.Uv3.Y - minty;
			float t4x = p.Uv4.X - mintx, t4y = p.Uv4.Y - minty;

			t1x /= tw; t1y /= th;
			t2x /= tw; t2y /= th;
			t3x /= tw; t3y /= th;
			t4x /= tw; t4y /= th;

			t1x *= rtex.Width; t1y *= rtex.Height;
			t2x *= rtex.Width; t2y *= rtex.Height;
			t3x *= rtex.Width; t3y *= rtex.Height;
			t4x *= rtex.Width; t4y *= rtex.Height;

			t1x += rtex.X; t1y += rtex.Y;
			t2x += rtex.X; t2y += rtex.Y;
			t3x += rtex.X; t3y += rtex.Y;
			t4x += rtex.X; t4y += rtex.Y;

			t1x /= rtex.Atlas.Width; t1y /= rtex.Atlas.Height;
			t2x /= rtex.Atlas.Width; t2y /= rtex.Atlas.Height;
			t3x /= rtex.Atlas.Width; t3y /= rtex.Atlas.Height;
			t4x /= rtex.Atlas.Width; t4y /= rtex.Atlas.Height;

			cmd.Verts.Add(new(p.Vert1, c1, new(t1x, t1y)));
			cmd.Verts.Add(new(p.Vert2, c2, new(t2x, t2y)));
			cmd.Verts.Add(new(p.Vert3, c3, new(t3x, t3y)));
			cmd.Verts.Add(new(p.Vert4, c4, new(t4x, t4y)));
		} else {
			var tpage = p.TPage;
			var palette = p.Palette;
			var uvOffset = GetQuadUvOffset(p.Vert1, p.Vert2, p.Vert3, p.Vert4, p.Uv1, p.Uv2, p.Uv3, p.Uv4);

			cmd.Verts.Add(new(p.Vert1, c1, new(p.Uv1.X + uvOffset.X, p.Uv1.Y + uvOffset.Y), tpage, palette));
			cmd.Verts.Add(new(p.Vert2, c2, new(p.Uv2.X + uvOffset.X, p.Uv2.Y + uvOffset.Y), tpage, palette));
			cmd.Verts.Add(new(p.Vert3, c3, new(p.Uv3.X + uvOffset.X, p.Uv3.Y + uvOffset.Y), tpage, palette));
			cmd.Verts.Add(new(p.Vert4, c4, new(p.Uv4.X + uvOffset.X, p.Uv4.Y + uvOffset.Y), tpage, palette));
		}

		cmd.Indices.Add(count); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 2);
		cmd.Indices.Add(count + 2); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 3);
	}

	public void Process_LINE_F2(ref PsyQ.LINE_F2 p)
		=> Process_LINE_F(ref p, 1);

	public void Process_LINE_F3(ref PsyQ.LINE_F3 p)
		=> Process_LINE_F(ref Unsafe.As<PsyQ.LINE_F3, PsyQ.LINE_F2>(ref p), 2);

	public void Process_LINE_F4(ref PsyQ.LINE_F4 p)
		=> Process_LINE_F(ref Unsafe.As<PsyQ.LINE_F4, PsyQ.LINE_F2>(ref p), 3);

	public void Process_LINE_G2(ref PsyQ.LINE_G2 p)
		=> Process_LINE_G(ref p, 1);

	public void Process_LINE_G3(ref PsyQ.LINE_G3 p)
		=> Process_LINE_G(ref Unsafe.As<PsyQ.LINE_G3, PsyQ.LINE_G2>(ref p), 2);

	public void Process_LINE_G4(ref PsyQ.LINE_G4 p)
		=> Process_LINE_G(ref Unsafe.As<PsyQ.LINE_G4, PsyQ.LINE_G2>(ref p), 3);

	public void Process_TILE(ref PsyQ.TILE p) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		GetBlendAndAlpha(ref p, env.TPage, out bool blendEnabled, out int blendMode, out float alpha);

		DrawCommand cmd = CreateOrGetDrawCommand(DrawCommandType.Psx, -1, blendEnabled, blendMode, env.TextureWindow);

		Maths.Vec4f c = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, alpha);

		float x = p.Vert1.X;
		float y = p.Vert1.Y;
		float z = p.Vert1.Z;

		var w = (int)p.Size.X;
		var h = (int)p.Size.Y;

		// Widescreen fix for fullscreen rects
		var fullscreen = x == 0 && y == 0
			&& w is >= 319 and <= 321 && h is >= 239 and <= 241;

		if (fullscreen) {
			var cfgMgr = ConfigManager.Instance;

			x = -cfgMgr.HalfRenderWidthDiff;
			w = cfgMgr.ScaledRenderWidth;
		}

		var v = cmd.Verts;

		var count = (uint)v.Count;

		v.Add(new(new(x, y, z), c, new(0, 0), -1, 0));
		v.Add(new(new(x + w, y, z), c, new(0, 0), -1, 0));
		v.Add(new(new(x, y + h, z), c, new(0, 0), -1, 0));
		v.Add(new(new(x + w, y + h, z), c, new(0, 0), -1, 0));

		cmd.Indices.Add(count); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 2);
		cmd.Indices.Add(count + 2); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 3);
	}

	public void Process_SPRT(ref PsyQ.SPRT p) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		int tx = p.Uv1.X;
		int ty = p.Uv1.Y;
		int w = p.Size.X;
		int h = p.Size.Y;
		var tpage = (ushort)(env.TPage & ~0x3000);
		var flipV = (env.TPage & 0x2000) != 0;

#if DEBUG
		if (ConfigManager.Instance.DumpTextures)
			TextureReplacer.Instance.DumpFrame(tx, ty, w, h, tpage, p.Palette);
#endif

		var rtex = TextureReplacer.Instance.GetReplacementTexture(
			tx, ty, w, h, tpage, p.Palette
		);

		GetBlendAndAlpha(ref p, tpage, out bool blendEnabled, out int blendMode, out float alpha);

		ref var textureWindow = ref env.TextureWindow;

		DrawCommand cmd;

		if (rtex.Atlas != null) {
			cmd = CreateOrGetDrawCommand(
				DrawCommandType.ReplacedTexture,
				(int)rtex.Atlas.Id,
				blendEnabled,
				blendMode,
				textureWindow
			);
		} else
			cmd = CreateOrGetDrawCommand(DrawCommandType.Psx, -1, blendEnabled, blendMode, textureWindow);

		Maths.Vec4f c = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, alpha);

		float x = p.Vert1.X;
		float y = p.Vert1.Y;
		float z = p.Vert1.Z;

		var ftx = (float)tx;
		var fty = (float)ty;

		var v = cmd.Verts;

		var count = (uint)v.Count;

		if (rtex.Atlas != null) {
			var tx1 = (float)rtex.X / rtex.Atlas.Width;
			var tx2 = ((float)rtex.X + rtex.Width) / rtex.Atlas.Width;
			var ty1 = (float)rtex.Y / rtex.Atlas.Height;
			var ty2 = ((float)rtex.Y + rtex.Height) / rtex.Atlas.Height;

			if (flipV)
				(ty1, ty2) = (ty2, ty1);

			v.Add(new(new(x, y, z), c, new(tx1, ty1)));
			v.Add(new(new(x + w, y, z), c, new(tx2, ty1)));
			v.Add(new(new(x, y + h, z), c, new(tx1, ty2)));
			v.Add(new(new(x + w, y + h, z), c, new(tx2, ty2)));
		} else {
			var palette = p.Palette;

			var tx1 = ftx;
			var ty1 = fty;
			var tx2 = ftx + w;
			var ty2 = fty + h;

			if (flipV)
				(ty1, ty2) = (ty2, ty1);

			v.Add(new(new(x, y, z), c, new(tx1, ty1), tpage, palette));
			v.Add(new(new(x + w, y, z), c, new(tx2, ty1), tpage, palette));
			v.Add(new(new(x, y + h, z), c, new(tx1, ty2), tpage, palette));
			v.Add(new(new(x + w, y + h, z), c, new(tx2, ty2), tpage, palette));
		}

		cmd.Indices.Add(count); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 2);
		cmd.Indices.Add(count + 2); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 3);
	}

	public void Process_TILE_1(ref PsyQ.TILE_1 p) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		GetBlendAndAlpha(ref p, env.TPage, out bool blendEnabled, out int blendMode, out float alpha);

		DrawCommand cmd = CreateOrGetDrawCommand(DrawCommandType.Psx, -1, blendEnabled, blendMode, env.TextureWindow);

		Maths.Vec4f c = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, alpha);

		float x = p.Vert1.X;
		float y = p.Vert1.Y;
		float z = p.Vert1.Z;

		var v = cmd.Verts;

		var count = (uint)v.Count;

		v.Add(new(new(x, y, z), c, new(0, 0), -1, 0));
		v.Add(new(new(x + 1, y, z), c, new(0, 0), -1, 0));
		v.Add(new(new(x, y + 1, z), c, new(0, 0), -1, 0));
		v.Add(new(new(x + 1, y + 1, z), c, new(0, 0), -1, 0));

		cmd.Indices.Add(count); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 2);
		cmd.Indices.Add(count + 2); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 3);
	}

	public void Process_PC_GLYPH(ref PsyQ.PC_GLYPH p) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		var glyphMgr = GlyphManager.Instance;
		var glyphUv = glyphMgr.GetGlyphUv(p.CharCode);

		var cmd = CreateOrGetDrawCommand(DrawCommandType.Text, (int)glyphMgr.TextureId, true, 0, env.TextureWindow);

		var width = p.Vert4.X - p.Vert1.X;
		var height = p.Vert4.Y - p.Vert1.Y;

		if (width == 0 || height == 0)
			return;

		var uvw = p.Uv2.X - p.Uv1.X;
		var uvh = p.Uv3.Y - p.Uv1.Y;

		var isWidthCropped = uvw is > 0 and < 12;
		var sx = width / (isWidthCropped ? uvw : 12.0f);

		var isHeightCropped = uvh is > 0 and < 12;
		var sy = height / (isHeightCropped ? uvh : 12.0f);

		var pX = (p.PaletteIndex & 0x3F) << 4;
		var pY = p.PaletteIndex >> 6;

		var clutX = pY * 2048 + (pX + 1) * 2;

		var pC = cpuTPages[clutX] | (cpuTPages[clutX + 1] << 8);

		Maths.Vec4f c = new(
			(pC & 31) / 31.0f * (p.Colour1.X / 128.0f),
			((pC >> 5) & 31) / 31.0f * (p.Colour1.Y / 128.0f),
			((pC >> 10) & 31) / 31.0f * (p.Colour1.Z / 128.0f),
			1f
		);

		float x1 = p.Vert1.X;
		float y1 = p.Vert1.Y - (2.0f * sy);
		float x2 = p.Vert1.X + GlyphManager.CELL_SIZE / GlyphManager.FONT_SCALE * sx;
		float y2 = p.Vert1.Y - (2.0f * sy) + GlyphManager.CELL_SIZE / GlyphManager.FONT_SCALE * sy;
		float z = 0.99000001f;

		var tx1 = glyphUv.X;
		var ty1 = glyphUv.Y;
		var tx2 = glyphUv.Z;
		var ty2 = glyphUv.W;

		if (isWidthCropped) {
			x1 -= p.Uv1.X * sx;
			x2 -= p.Uv1.X * sx;

			var left = Math.Max(x1, p.Vert1.X);
			var right = Math.Min(x2, p.Vert2.X);
			var du = (tx2 - tx1) / (x2 - x1);

			tx2 = tx1 + (right - x1) * du;
			tx1 += (left - x1) * du;
			x1 = left;
			x2 = right;
		}

		if (isHeightCropped) {
			y1 -= p.Uv1.Y * sy;
			y2 -= p.Uv1.Y * sy;

			var top = Math.Max(y1, p.Vert1.Y);
			var bottom = Math.Min(y2, p.Vert3.Y);
			var dv = (ty2 - ty1) / (y2 - y1);

			ty2 = ty1 + (bottom - y1) * dv;
			ty1 += (top - y1) * dv;
			y1 = top;
			y2 = bottom;
		}

		var count = (uint)cmd.Verts.Count;

		cmd.Verts.Add(new(new(x1, y1, z), c, new(tx1, ty1), 0, 0));
		cmd.Verts.Add(new(new(x2, y1, z), c, new(tx2, ty1), 0, 0));
		cmd.Verts.Add(new(new(x2, y2, z), c, new(tx2, ty2), 0, 0));
		cmd.Verts.Add(new(new(x1, y2, z), c, new(tx1, ty2), 0, 0));

		cmd.Indices.Add(count); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 2);
		cmd.Indices.Add(count + 2); cmd.Indices.Add(count + 3); cmd.Indices.Add(count);
	}

	public void Process_TILE_8(ref PsyQ.TILE_8 p) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		GetBlendAndAlpha(ref p, env.TPage, out bool blendEnabled, out int blendMode, out float alpha);

		DrawCommand cmd = CreateOrGetDrawCommand(DrawCommandType.Psx, -1, blendEnabled, blendMode, env.TextureWindow);

		Maths.Vec4f c = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, alpha);

		float x = p.Vert1.X;
		float y = p.Vert1.Y;
		float z = p.Vert1.Z;

		var v = cmd.Verts;

		var count = (uint)v.Count;

		v.Add(new(new(x, y, z), c, new(0, 0), -1, 0));
		v.Add(new(new(x + 8, y, z), c, new(0, 0), -1, 0));
		v.Add(new(new(x, y + 8, z), c, new(0, 0), -1, 0));
		v.Add(new(new(x + 8, y + 8, z), c, new(0, 0), -1, 0));

		cmd.Indices.Add(count); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 2);
		cmd.Indices.Add(count + 2); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 3);
	}

	public void Process_SPRT_8(ref PsyQ.SPRT_8 p) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		int tx = p.Uv1.X;
		int ty = p.Uv1.Y;
		var tpage = (ushort)(env.TPage & ~0x3000);
		var flipV = (env.TPage & 0x2000) != 0;

#if DEBUG
		if (ConfigManager.Instance.DumpTextures)
			TextureReplacer.Instance.DumpFrame(tx, ty, 8, 8, tpage, p.Palette);
#endif

		var rtex = TextureReplacer.Instance.GetReplacementTexture(
			tx, ty, 8, 8, tpage, p.Palette
		);

		GetBlendAndAlpha(ref p, tpage, out bool blendEnabled, out int blendMode, out float alpha);

		ref var textureWindow = ref env.TextureWindow;

		DrawCommand cmd;

		if (rtex.Atlas != null) {
			cmd = CreateOrGetDrawCommand(
				DrawCommandType.ReplacedTexture,
				(int)rtex.Atlas.Id,
				blendEnabled,
				blendMode,
				textureWindow
			);
		} else
			cmd = CreateOrGetDrawCommand(DrawCommandType.Psx, -1, blendEnabled, blendMode, textureWindow);

		Maths.Vec4f c = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, alpha);

		float x = p.Vert1.X;
		float y = p.Vert1.Y;
		float z = p.Vert1.Z;

		var ftx = (float)tx;
		var fty = (float)ty;

		var v = cmd.Verts;

		var count = (uint)v.Count;

		if (rtex.Atlas != null) {
			var tx1 = (float)rtex.X / rtex.Atlas.Width;
			var tx2 = ((float)rtex.X + rtex.Width) / rtex.Atlas.Width;
			var ty1 = (float)rtex.Y / rtex.Atlas.Height;
			var ty2 = ((float)rtex.Y + rtex.Height) / rtex.Atlas.Height;

			if (flipV)
				(ty1, ty2) = (ty2, ty1);

			v.Add(new(new(x, y, z), c, new(tx1, ty1)));
			v.Add(new(new(x + 8, y, z), c, new(tx2, ty1)));
			v.Add(new(new(x, y + 8, z), c, new(tx1, ty2)));
			v.Add(new(new(x + 8, y + 8, z), c, new(tx2, ty2)));
		} else {
			var palette = p.Palette;

			var tx1 = ftx;
			var ty1 = fty;
			var tx2 = ftx + 8f;
			var ty2 = fty + 8f;

			if (flipV)
				(ty1, ty2) = (ty2, ty1);

			v.Add(new(new(x, y, z), c, new(tx1, ty1), tpage, palette));
			v.Add(new(new(x + 8, y, z), c, new(tx2, ty1), tpage, palette));
			v.Add(new(new(x, y + 8, z), c, new(tx1, ty2), tpage, palette));
			v.Add(new(new(x + 8, y + 8, z), c, new(tx2, ty2), tpage, palette));
		}

		cmd.Indices.Add(count); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 2);
		cmd.Indices.Add(count + 2); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 3);
	}

	public void Process_TILE_16(ref PsyQ.TILE_16 p) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		GetBlendAndAlpha(ref p, env.TPage, out bool blendEnabled, out int blendMode, out float alpha);

		DrawCommand cmd = CreateOrGetDrawCommand(DrawCommandType.Psx, -1, blendEnabled, blendMode, env.TextureWindow);

		Maths.Vec4f c = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, alpha);

		float x = p.Vert1.X;
		float y = p.Vert1.Y;
		float z = p.Vert1.Z;

		var v = cmd.Verts;

		var count = (uint)v.Count;

		v.Add(new(new(x, y, z), c, new(0, 0), -1, 0));
		v.Add(new(new(x + 16, y, z), c, new(0, 0), -1, 0));
		v.Add(new(new(x, y + 16, z), c, new(0, 0), -1, 0));
		v.Add(new(new(x + 16, y + 16, z), c, new(0, 0), -1, 0));

		cmd.Indices.Add(count); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 2);
		cmd.Indices.Add(count + 2); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 3);
	}

	public void Process_SPRT_16(ref PsyQ.SPRT_16 p) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		int tx = p.Uv1.X;
		int ty = p.Uv1.Y;
		var tpage = (ushort)(env.TPage & ~0x3000);
		var flipV = (env.TPage & 0x2000) != 0;

#if DEBUG
		if (ConfigManager.Instance.DumpTextures)
			TextureReplacer.Instance.DumpFrame(tx, ty, 16, 16, tpage, p.Palette);
#endif

		var rtex = TextureReplacer.Instance.GetReplacementTexture(
			tx, ty, 16, 16, tpage, p.Palette
		);

		GetBlendAndAlpha(ref p, tpage, out bool blendEnabled, out int blendMode, out float alpha);

		ref var textureWindow = ref env.TextureWindow;

		DrawCommand cmd;

		if (rtex.Atlas != null) {
			cmd = CreateOrGetDrawCommand(
				DrawCommandType.ReplacedTexture,
				(int)rtex.Atlas.Id,
				blendEnabled,
				blendMode,
				textureWindow
			);
		} else
			cmd = CreateOrGetDrawCommand(DrawCommandType.Psx, -1, blendEnabled, blendMode, textureWindow);

		Maths.Vec4f c = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, alpha);

		float x = p.Vert1.X;
		float y = p.Vert1.Y;
		float z = p.Vert1.Z;

		var ftx = (float)tx;
		var fty = (float)ty;

		var v = cmd.Verts;

		var count = (uint)v.Count;

		if (rtex.Atlas != null) {
			var tx1 = (float)rtex.X / rtex.Atlas.Width;
			var tx2 = ((float)rtex.X + rtex.Width) / rtex.Atlas.Width;
			var ty1 = (float)rtex.Y / rtex.Atlas.Height;
			var ty2 = ((float)rtex.Y + rtex.Height) / rtex.Atlas.Height;

			if (flipV)
				(ty1, ty2) = (ty2, ty1);

			v.Add(new(new(x, y, z), c, new(tx1, ty1)));
			v.Add(new(new(x + 16, y, z), c, new(tx2, ty1)));
			v.Add(new(new(x, y + 16, z), c, new(tx1, ty2)));
			v.Add(new(new(x + 16, y + 16, z), c, new(tx2, ty2)));
		} else {
			var palette = p.Palette;

			var tx1 = ftx;
			var ty1 = fty;
			var tx2 = ftx + 16f;
			var ty2 = fty + 16f;

			if (flipV)
				(ty1, ty2) = (ty2, ty1);

			v.Add(new(new(x, y, z), c, new(tx1, ty1), tpage, palette));
			v.Add(new(new(x + 16, y, z), c, new(tx2, ty1), tpage, palette));
			v.Add(new(new(x, y + 16, z), c, new(tx1, ty2), tpage, palette));
			v.Add(new(new(x + 16, y + 16, z), c, new(tx2, ty2), tpage, palette));
		}

		cmd.Indices.Add(count); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 2);
		cmd.Indices.Add(count + 2); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 3);
	}

	public void Process_PC_SPRITE(ref PsyQ.PC_SPRITE p) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		GetBlendAndAlpha(ref p, p.TPage, out bool blendEnabled, out int blendMode, out float alpha);

		Maths.Vec4f c = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, alpha);

		for (int i = p.BlockIndex; i < p.BlockIndex + p.BlockCount; i++) {
			ref var block = ref BoF3.Render.TextureBlockInfos[i];

			int tx = block.Tx;
			int ty = block.Ty;

			int w = 8 * (block.Size & 0xF);
			int h = (block.Size >> 1) & 0x78;

#if DEBUG
			if (ConfigManager.Instance.DumpTextures)
				TextureReplacer.Instance.DumpFrame(tx, ty, w, h, block.TPage, p.Palette);
#endif

			var rtex = TextureReplacer.Instance.GetReplacementTexture(
				tx, ty, w, h, block.TPage, p.Palette
			);

			var x = p.Position.X;
			var y = p.Position.Y;

			float x1, x2;

			if ((p.TPage & 0x400) != 0) {
				x1 = x - block.RelX * p.Scale.X;
				x2 = x1 - w * p.Scale.X;
			} else {
				x1 = x + block.RelX * p.Scale.X;
				x2 = x1 + w * p.Scale.X;
			}

			var y1 = y + block.RelY * p.Scale.Y;
			var y2 = y + (block.RelY + h) * p.Scale.Y;

			float tx1, tx2;
			float ty1, ty2;

			if (rtex.Atlas != null) {
				tx1 = (float)rtex.X / rtex.Atlas.Width;
				tx2 = ((float)rtex.X + rtex.Width) / rtex.Atlas.Width;
				ty1 = (float)rtex.Y / rtex.Atlas.Height;
				ty2 = ((float)rtex.Y + rtex.Height) / rtex.Atlas.Height;
			} else {
				tx1 = block.Tx;
				tx2 = block.Tx + w;
				ty1 = block.Ty;
				ty2 = block.Ty + h;
			}

			if ((block.TPage & 0x200) != 0)
				(tx1, tx2) = (tx2, tx1);

			ref var textureWindow = ref env.TextureWindow;

			DrawCommand cmd;

			if (rtex.Atlas != null) {
				cmd = CreateOrGetDrawCommand(
					DrawCommandType.ReplacedTexture,
					(int)rtex.Atlas.Id,
					blendEnabled,
					blendMode,
					textureWindow
				);
			} else
				cmd = CreateOrGetDrawCommand(DrawCommandType.Psx, -1, blendEnabled, blendMode, textureWindow);

			var v = cmd.Verts;

			var count = (uint)v.Count;

			var tpage = block.TPage;
			var palette = p.Palette;

			v.Add(new(new(x1, y1, 0.99f), c, new(tx1, ty1), tpage, palette));
			v.Add(new(new(x2, y1, 0.99f), c, new(tx2, ty1), tpage, palette));
			v.Add(new(new(x2, y2, 0.99f), c, new(tx2, ty2), tpage, palette));
			v.Add(new(new(x1, y2, 0.99f), c, new(tx1, ty2), tpage, palette));

			cmd.Indices.Add(count); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 2);
			cmd.Indices.Add(count + 2); cmd.Indices.Add(count + 3); cmd.Indices.Add(count);
		}
	}

	public void Process_PC_MOVEIMAGE(ref PsyQ.PC_MOVEIMAGE p) {
		int w = p.SrcRect.W;
		int h = p.SrcRect.H;

		if (w == 0 || h == 0)
			return;

		int sx = p.SrcRect.X;
		int sy = p.SrcRect.Y;
		int dx = (int)p.DstX;
		int dy = (int)p.DstY;

		if (sx >= 0) {
			if (w + sx > 1024)
				w = 1024 - sx;
		} else {
			w = sx + w;
			dx += sx;
			sx = 0;
		}

		if (sy >= 0) {
			if (h + sy > 512)
				h = 512 - sy;
		} else {
			h = sy + h;
			dy += sy;
			sy = 0;
		}

		if (w <= 0 || h <= 0)
			return;

		gl.BindBuffer(BufferTargetARB.CopyReadBuffer, ssboTPages);
		gl.BindBuffer(BufferTargetARB.CopyWriteBuffer, ssboTPages);

		nint sofs = sy * 2048 + sx * 2;
		nint dofs = dy * 2048 + dx * 2;

		for (int i = 0; i < h; i++) {
			gl.CopyBufferSubData(
				GLEnum.CopyReadBuffer,
				GLEnum.CopyWriteBuffer,
				sofs + i * 2048,
				dofs + i * 2048,
				(nuint)(w * 2)
			);

			Unsafe.CopyBlockUnaligned(ref cpuTPages[dofs + i * 2048], ref cpuTPages[sofs + i * 2048], (uint)(w * 2));
		}
	}

	public void Process_GL_TEXTUREFRAME(ref PsyQ.GL_TEXTUREFRAME p) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		var cmd = CreateOrGetDrawCommand(DrawCommandType.ReplacedTexture, (int)p.TextureId, true, 0, env.TextureWindow);

		var x1 = p.Vert1.X;
		var y1 = p.Vert1.Y;
		var x2 = x1 + p.Size.X;
		var y2 = y1 + p.Size.Y;

		Maths.Vec4f colour = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, 1f);

		var tx1 = p.SrcRect.X;
		var tx2 = p.SrcRect.Z;
		var ty1 = p.SrcRect.Y;
		var ty2 = p.SrcRect.W;

		var count = (uint)cmd.Verts.Count;

		cmd.Verts.Add(new(new(x1, y1, 0.99000001f), colour, new(tx1, ty1)));
		cmd.Verts.Add(new(new(x2, y1, 0.99000001f), colour, new(tx2, ty1)));
		cmd.Verts.Add(new(new(x2, y2, 0.99000001f), colour, new(tx2, ty2)));
		cmd.Verts.Add(new(new(x1, y2, 0.99000001f), colour, new(tx1, ty2)));

		cmd.Indices.Add(count); cmd.Indices.Add(count + 1); cmd.Indices.Add(count + 2);
		cmd.Indices.Add(count + 2); cmd.Indices.Add(count + 3); cmd.Indices.Add(count);
	}

	public bool IsTerrainPrim(nuint address)
		=> TerrainManager.Instance.IsTerrainPrim(address);


	static Maths.Vec2f GetQuadUvOffset(
		Maths.Vec3f v1, Maths.Vec3f v2, Maths.Vec3f v3, Maths.Vec3f v4,
		Maths.Vec2b t1, Maths.Vec2b t2, Maths.Vec2b t3, Maths.Vec2b t4
	) {
		if (v1.Z != v2.Z || v1.Z != v3.Z || v1.Z != v4.Z)
			return Maths.Vec2f.Zero;

		if (v1.Y != v2.Y || v3.Y != v4.Y || v1.X != v3.X || v2.X != v4.X)
			return Maths.Vec2f.Zero;

		if (v1.X == v2.X || v1.Y == v3.Y)
			return Maths.Vec2f.Zero;

		var aligned = t1.Y == t2.Y && t3.Y == t4.Y && t1.X == t3.X && t2.X == t4.X;
		var rotated = t1.X == t2.X && t3.X == t4.X && t1.Y == t3.Y && t2.Y == t4.Y;

		if ((!aligned && !rotated) || (t1.X == t2.X && t1.X == t3.X) || (t1.Y == t2.Y && t1.Y == t3.Y))
			return Maths.Vec2f.Zero;

		var dx = v2.X - v1.X;
		var dy = v3.Y - v1.Y;
		var ofsX = (t2.X - t1.X) * dx < 0.0f || (t3.X - t1.X) * dy < 0.0f ? 1 : 0;
		var ofsY = (t2.Y - t1.Y) * dx < 0.0f || (t3.Y - t1.Y) * dy < 0.0f ? 1 : 0;

		return new(ofsX, ofsY);
	}


	void Process_LINE_F(ref PsyQ.LINE_F2 p, int count) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		GetBlendAndAlpha(ref p, env.TPage, out bool blendEnabled, out int blendMode, out float alpha);

		var cmd = CreateOrGetDrawCommand(DrawCommandType.Lines, -1, blendEnabled, blendMode, env.TextureWindow);

		Maths.Vec4f c = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, alpha);

		var vcount = (uint)cmd.Verts.Count;

		cmd.Verts.Add(new(p.Vert1, c, new(0, 0), -1, 0));
		cmd.Verts.Add(new(p.Vert2, c, new(0, 0), -1, 0));

		cmd.Indices.Add(vcount); cmd.Indices.Add(vcount + 1);

		if (count > 1) {
			ref var _p = ref Unsafe.As<PsyQ.LINE_F2, PsyQ.LINE_F3>(ref p);

			cmd.Verts.Add(new(_p.Vert3, c, new(0, 0), -1, 0));

			cmd.Indices.Add(vcount + 2);
		}

		if (count > 2) {
			ref var _p = ref Unsafe.As<PsyQ.LINE_F2, PsyQ.LINE_F4>(ref p);

			cmd.Verts.Add(new(_p.Vert4, c, new(0, 0), -1, 0));

			cmd.Indices.Add(vcount + 3);
		}
	}

	void Process_LINE_G(ref PsyQ.LINE_G2 p, int count) {
		ref var env = ref PsyQ.PsyQ.DrawEnv;

		GetBlendAndAlpha(ref p, env.TPage, out bool blendEnabled, out int blendMode, out float alpha);

		var cmd = CreateOrGetDrawCommand(DrawCommandType.Lines, -1, blendEnabled, blendMode, env.TextureWindow);

		Maths.Vec4f c1 = new(p.Colour1.X / 255f, p.Colour1.Y / 255f, p.Colour1.Z / 255f, alpha);
		Maths.Vec4f c2 = new(p.Colour2.X / 255f, p.Colour2.Y / 255f, p.Colour2.Z / 255f, alpha);

		var vcount = (uint)cmd.Verts.Count;

		cmd.Verts.Add(new(p.Vert1, c1, new(0, 0), -1, 0));
		cmd.Verts.Add(new(p.Vert2, c2, new(0, 0), -1, 0));

		cmd.Indices.Add(vcount); cmd.Indices.Add(vcount + 1);

		if (count > 1) {
			ref var _p = ref Unsafe.As<PsyQ.LINE_G2, PsyQ.LINE_G3>(ref p);
			Maths.Vec4f c3 = new(_p.Colour3.X / 255f, _p.Colour3.Y / 255f, _p.Colour3.Z / 255f, alpha);

			cmd.Verts.Add(new(_p.Vert3, c3, new(0, 0), -1, 0));

			cmd.Indices.Add(vcount + 2);
		}

		if (count > 2) {
			ref var _p = ref Unsafe.As<PsyQ.LINE_G2, PsyQ.LINE_G4>(ref p);
			Maths.Vec4f c4 = new(_p.Colour4.X / 255f, _p.Colour4.Y / 255f, _p.Colour4.Z / 255f, alpha);

			cmd.Verts.Add(new(_p.Vert4, c4, new(0, 0), -1, 0));

			cmd.Indices.Add(vcount + 3);
		}
	}
}