using System;
using System.Runtime.InteropServices;

using Silk.NET.OpenGL;

namespace BoF3Ext;


unsafe partial class Renderer {
	uint copyFbo, copyTexture;
	byte[] imageCopyPixels = [];
	byte[] framebufferPixels = [];


	void InitialiseCopyFramebuffer() {
		copyFbo = gl.GenFramebuffer();
		copyTexture = gl.GenTexture();

		gl.BindTexture(TextureTarget.Texture2D, copyTexture);
		gl.TexImage2D(
			TextureTarget.Texture2D, 0, InternalFormat.Rgba8,
			320, 240, 0, PixelFormat.Rgba, PixelType.UnsignedByte, null
		);
		gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
		gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);

		gl.BindFramebuffer(FramebufferTarget.Framebuffer, copyFbo);
		gl.FramebufferTexture2D(
			FramebufferTarget.Framebuffer, FramebufferAttachment.ColorAttachment0,
			TextureTarget.Texture2D, copyTexture, 0
		);
	}

	void MoveImage(PsyQ.RECT source, int dx, int dy) {
		int sx = source.X;
		int sy = source.Y;
		var left = Math.Max(0, Math.Max(-sx, -dx));
		var top = Math.Max(0, Math.Max(-sy, -dy));

		sx += left;
		dx += left;
		sy += top;
		dy += top;

		var w = Math.Min(source.W - left, Math.Min(1024 - sx, 1024 - dx));
		var h = Math.Min(source.H - top, Math.Min(512 - sy, 512 - dy));

		if (w <= 0 || h <= 0)
			return;

		FlushDrawCommands();

		var size = w * h * sizeof(ushort);

		if (imageCopyPixels.Length < size)
			Array.Resize(ref imageCopyPixels, size);

		for (var y = 0; y < h; y++)
			cpuTPages.AsSpan((sy + y) * 2048 + sx * 2, w * 2).CopyTo(imageCopyPixels.AsSpan(y * w * 2));

		if (sx < 320) {
			var width = Math.Min(w, 320 - sx);

			for (var i = 0; i < fbos.Length; i++) {
				var y = Math.Max(sy, i * 240);
				var height = Math.Min(sy + h, (i + 1) * 240) - y;

				if (height <= 0)
					continue;

				ReadFramebufferPixels(i, sx, y - i * 240, width, height);

				var pixels = MemoryMarshal.Cast<byte, ushort>(imageCopyPixels.AsSpan());

				for (var row = 0; row < height; row++) {
					for (var x = 0; x < width; x++) {
						var offset = ((height - row - 1) * width + x) * 4;
						var r = framebufferPixels[offset] >> 3;
						var g = framebufferPixels[offset + 1] >> 3;
						var b = framebufferPixels[offset + 2] >> 3;

						pixels[(y - sy + row) * w + x] = (ushort)(r | (g << 5) | (b << 10));
					}
				}
			}
		}

		gl.BindBuffer(BufferTargetARB.ShaderStorageBuffer, ssboTPages);

		for (var y = 0; y < h; y++) {
			var row = imageCopyPixels.AsSpan(y * w * 2, w * 2);
			var offset = (dy + y) * 2048 + dx * 2;

			row.CopyTo(cpuTPages.AsSpan(offset, row.Length));
			gl.BufferSubData(BufferTargetARB.ShaderStorageBuffer, offset, row);
		}

		gl.BindBuffer(BufferTargetARB.ShaderStorageBuffer, 0);
	}

	void ReadFramebufferPixels(int index, int x, int y, int width, int height) {
		var scale = ConfigManager.Instance.RenderScale;
		var offset = ConfigManager.Instance.HalfRenderWidthDiff;
		var size = width * height * 4;

		if (framebufferPixels.Length < size)
			Array.Resize(ref framebufferPixels, size);

		gl.BindFramebuffer(FramebufferTarget.ReadFramebuffer, fbos[index]);
		gl.BindFramebuffer(FramebufferTarget.DrawFramebuffer, copyFbo);
		gl.BlitFramebuffer(
			(int)Math.Round((x + offset) * scale), rtoHeight - (int)Math.Round((y + height) * scale),
			(int)Math.Round((x + width + offset) * scale), rtoHeight - (int)Math.Round(y * scale),
			0, 0, width, height, ClearBufferMask.ColorBufferBit, BlitFramebufferFilter.Nearest
		);

		gl.BindFramebuffer(FramebufferTarget.ReadFramebuffer, copyFbo);
		gl.ReadPixels(
			0, 0, (uint)width, (uint)height,
			PixelFormat.Rgba, PixelType.UnsignedByte, framebufferPixels.AsSpan(0, size)
		);
		gl.BindFramebuffer(FramebufferTarget.Framebuffer, fbos[framebufferIndex]);
	}
}
