using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoF3Ext.Hooks;


static class Render {
	static readonly byte[] compassTexture = new byte[112 * 48];


	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawCurrentActorSpriteHook() {
		ref var actor = ref Game.World.CurrentActor;

		if ((nint)Unsafe.AsPointer(ref actor) != Hooks.Overworld.LocationPanelActor
			|| actor.Byte_7 != 1
			|| actor.State <= 1) {
			Game.Render.OriginalDrawCurrentActorSprite();

			return;
		}

		var areaId = Game.World.CurrentAreaId;
		var locationId = actor.Dword_18;
		var key = ((uint)areaId << 8) | locationId;

		if (!TextManager.Instance.TryGetLocationName(key, out var name)) {
			Console.WriteLine($"{areaId}, {locationId}");
			Game.Render.OriginalDrawCurrentActorSprite();

			return;
		}

		var scale = actor.ScaleMode != 0 ? actor.ScaleX / 65536f : 1f;
		var advance = GlyphManager.Instance.ScaledGlyphAdvance * 10f / 12f;

		var textureId = Renderer.Instance.LocationNameBgTextureId;
		var width = Math.Max(40f, name.Length * advance + 8f * 2f);
		var stretch = (width - 40f) * 0.5f;

		ReadOnlySpan<float> edges = [
			0f,
			64f / 320f,
			144f / 320f,
			176f / 320f,
			256f / 320f,
			1f
		];

		ReadOnlySpan<float> widths = [
			16f, stretch, 8f, stretch, 16f
		];

		var offset = -width * 0.5f;

		for (var i = 0; i < 5; i++) {
			var left = (int)Math.Round(actor.fX + offset * scale);

			offset += widths[i];

			var right = (int)Math.Round(actor.fX + offset * scale);

			if (right <= left)
				continue;

			RendererHelpers.DrawTextureFrame(
				textureId,
				new(edges[i], 0f, edges[i + 1], 1f),
				left,
				(int)Math.Round(actor.fY),
				right - left,
				16
			);
		}

		var x = actor.fX - name.Length * advance * scale * 0.5f - 1f;
		var y = actor.fY + 2;
		var text = name.GameString.Pointer;

		for (var i = 0; i < name.Length; i++) {
			ushort charCode = *text++;

			if ((charCode & 0x80) != 0)
				charCode = (ushort)((charCode << 8) | *text++);

			if (charCode == ' ')
				continue;

			ref var prim = ref RendererHelpers.GetPrim<Game.Render.Prim_TextGlyph>();
			prim.CharCode = charCode;

			Game.Render.DrawGlyph(
				(short)Math.Round(x + i * advance * scale),
				(short)y,
				(short)(10 * scale),
				10,
				0,
				0,
				0x7800
			);
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void LoadImageHook(nint rect, nint data) {
		ref var _rect = ref Unsafe.AsRef<Game.Render.PSX_RECT>((void*)rect);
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

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe nint DrawStringNormalHook(short x, short y, Game.Render.TextColour colour, byte len, GameString text) {
		var address = (nuint)text.Pointer;

		if (address > 0x803580 && address <= 0x803580 + 0xFFFF) {
			var offsets = (ushort*)0x803580;
			var count = offsets[0] / 2;

			for (var i = 0; i < count; i++) {
				if (0x803580U + offsets[i] != address)
					continue;

				if (TextManager.Instance.TryGetDialogue(Game.World.CurrentAreaId, (uint)i, out var replacement))
					text = replacement.GameString;

				break;
			}
		}

		y++;

		return RendererHelpers.DrawString(ref x, ref y, x, colour, len, text, 12, 12, 12);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static nint DrawStringSmallHook(short x, short y, Game.Render.TextColour colour, byte len, GameString text) {
		y -= 2;

		return RendererHelpers.DrawString(ref x, ref y, x, colour, len, text, 10, 10, 9);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawStringLargeHook(short x, short y, Game.Render.TextColour colour, GameString text) {
		y--;

		RendererHelpers.DrawString(ref x, ref y, x, colour, Int32.MaxValue, text, 16, 16, 12);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawStringNumFontHook(short x, short y, Game.Render.TextColour colour, GameString text) {
		Game.Render.DrawStringSmall(x, (short)(y + 2), colour, 0xFF, text);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawNumTinyHook(short x, short y, Game.Render.TextColour colour, ushort value) {
		Span<char> digits = stackalloc char[5];
		var digitCount = 0;

		if (value == 0xFFFF) {
			digits[0] = '?';
			digitCount = 1;
		} else {
			value.TryFormat(digits, out digitCount);
		}

		var length = value == 0xFFFF ? 1 : Math.Max(4, digitCount);
		var buffer = stackalloc byte[length + 1];
		var padding = length - digitCount;

		new Span<byte>(buffer, padding).Fill((byte)' ');

		for (var i = 0; i < digitCount; i++)
			buffer[padding + i] = (byte)digits[i];

		buffer[length] = 0;

		GameString text = new(buffer);
		y -= 2;

		RendererHelpers.DrawString(ref x, ref y, x, colour, length, text, 8, 8, 9);
	}


	public static unsafe void Enable() {
		using var stream = typeof(Render).Assembly.GetManifestResourceStream("BoF3Ext.res.compass.bin")!;
		stream.ReadExactly(compassTexture);

		Game.Render.HookDrawCurrentActorSprite(&DrawCurrentActorSpriteHook);
		Game.Render.HookLoadImage(&LoadImageHook);
		Game.Render.HookLoadImage2(&LoadImageHook);
		Game.Render.HookDrawStringNormal(&DrawStringNormalHook);
		Game.Render.HookDrawStringSmall(&DrawStringSmallHook);
		Game.Render.HookDrawStringLarge(&DrawStringLargeHook);
		Game.Render.HookDrawStringNumFont(&DrawStringNumFontHook);
		Game.Render.HookDrawNumTiny(&DrawNumTinyHook);
	}
}