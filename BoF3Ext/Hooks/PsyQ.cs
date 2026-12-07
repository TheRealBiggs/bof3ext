using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoF3Ext.Hooks;


static class PsyQHooks {
	static readonly byte[] compassTexture = new byte[112 * 48];


	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void LoadImageHook(nint rect, nint data) {
		ref var _rect = ref Unsafe.AsRef<PsyQ.RECT>((void*)rect);
		Span<byte> _data = new((void*)data, _rect.W * _rect.H * sizeof(ushort));

		if (_rect.X is 768 or 800 && _rect.Y is 256 or 288 && _rect.W == 32 && _rect.H == 32) {
			var x = (_rect.X - 768) * 2;
			var y = _rect.Y - 256;
			var columns = Math.Min(112 - x, 64);
			var rows = Math.Min(48 - y, 32);
			var expectedHash = (x, y) switch {
				(0, 0) => 0xA34096581D01829CUL,
				(64, 0) => 0x61BE79EEB263DCE9UL,
				(0, 32) => 0x53B8B9837682D55AUL,
				_ => 0x7FA05D3427989491UL
			};
			Fnv hash = new();

			for (int i = 0; i < rows; i++)
				hash.Append(_data.Slice(i * 64, columns));

			if (hash.GetHash() == expectedHash) {
				for (int i = 0; i < rows; i++)
					compassTexture.AsSpan((y + i) * 112 + x, columns).CopyTo(_data.Slice(i * 64, columns));
			}
		}

		Renderer.Instance.LoadTexturePageData(ref _rect, ref _data);
	}


	public static unsafe void Enable() {
		using var stream = typeof(PsyQHooks).Assembly.GetManifestResourceStream("BoF3Ext.res.compass.bin")!;
		stream.ReadExactly(compassTexture);

		PsyQ.PsyQ.HookLoadImage2(&LoadImageHook);
		PsyQ.PsyQ.HookLoadImage(&LoadImageHook);
	}
}
