#version 430 core

layout(std430, binding = 2) buffer TexturePages {
	uint tpagebuffer[];
};

out vec4 FragColor;

noperspective in vec2 TexCoord;
in vec4 VertColor;
flat in int TexPage;
flat in int Palette;

uniform int Pass;
uniform int BlendMode;
uniform bool Dither;
uniform ivec4 TextureWindow;

layout(binding = 1) uniform sampler2D BlueNoise;

uint readByte(uint index) {
	uint word = tpagebuffer[index >> 2];
	uint shift = (index & 3u) * 8u;
	return (word >> shift) & 0xFFu;
}

void main() {
	uint tx = (TexPage & 0xF) * 64;
	uint ty = ((TexPage >> 4) & 0x1) * 256;

	uint x = uint(floor(TexCoord.x));
	uint y = uint(floor(TexCoord.y));

	x = (x & ~(uint(TextureWindow.z) * 8u)) | ((uint(TextureWindow.x) & uint(TextureWindow.z)) * 8u);
	y = (y & ~(uint(TextureWindow.w) * 8u)) | ((uint(TextureWindow.y) & uint(TextureWindow.w)) * 8u);

	ty += y;

	uint f = (TexPage >> 7) & 3;
	uint t = ty * 2048 + tx * 2;

	uint cx = (Palette & 0x3F) * 16;
	uint cy = Palette >> 6;

	if (TexPage != -1 && f <= 2) {
		uint pp;

		if (f <= 1) {
			if (f == 0)
				t += uint(floor(x / 2.0));
			else
				t += x;

			uint tp = readByte(t);

			if (f == 0) {
				uint tr = x % 2;
				tp = (tp >> (tr * 4)) & 0xF;
			}

			uint pt = cy * 2048 + (cx + tp) * 2;
			pp = readByte(pt);
			pp |= uint(readByte(pt + 1)) << 8;
		} else {
			t += x * 2u;
			pp = readByte(t) | (readByte(t + 1u) << 8);
		}

		if (pp == 0)
			discard;

		uint r = pp & 0x1F;
		uint g = (pp >> 5) & 0x1F;
		uint b = (pp >> 10) & 0x1F;
		uint blend = (pp >> 15) & 0x1;

		if (Pass == 1 && blend != 0)
			discard;

		if (Pass == 2 && blend == 0)
			discard;

		FragColor = vec4(r / 31.0, g / 31.0, b / 31.0, 1.0) * vec4(VertColor.rgb * 2, VertColor.a);
	} else {
		if (Pass == 1)
			discard;

		FragColor = VertColor;
	}

	// Dither support
	vec3 delta = abs(dFdx(VertColor.rgb)) + abs(dFdy(VertColor.rgb));

	if (Dither && TexPage == -1 && any(greaterThan(delta, vec3(0.0)))) {
		ivec2 pos = ivec2(gl_FragCoord.xy) & ivec2(63);
		float noise = texelFetch(BlueNoise, pos, 0).r;
		noise = noise * 2.0 - 1.0;
		noise = sign(noise) * (1.0 - sqrt(1.0 - abs(noise)));

		FragColor.rgb = floor(FragColor.rgb * 255.0 + noise * 2.0 + 0.5) / 255.0;
	}
}