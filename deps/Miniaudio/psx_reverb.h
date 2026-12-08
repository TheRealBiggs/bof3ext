/*
  Copyright 2006-2016 David Robillard <d@drobilla.net>
  Copyright 2006 Steve Harris <steve@plugin.org.uk>
  Copyright 2023 Michael Panzlaff <michael.panlaff@fau.de>

  Permission to use, copy, modify, and/or distribute this software for any
  purpose with or without fee is hereby granted, provided that the above
  copyright notice and this permission notice appear in all copies.

  THIS SOFTWARE IS PROVIDED "AS IS" AND THE AUTHOR DISCLAIMS ALL WARRANTIES
  WITH REGARD TO THIS SOFTWARE INCLUDING ALL IMPLIED WARRANTIES OF
  MERCHANTABILITY AND FITNESS. IN NO EVENT SHALL THE AUTHOR BE LIABLE FOR
  ANY SPECIAL, DIRECT, INDIRECT, OR CONSEQUENTIAL DAMAGES OR ANY DAMAGES
  WHATSOEVER RESULTING FROM LOSS OF USE, DATA OR PROFITS, WHETHER IN AN
  ACTION OF CONTRACT, NEGLIGENCE OR OTHER TORTIOUS ACTION, ARISING OUT OF
  OR IN CONNECTION WITH THE USE OR PERFORMANCE OF THIS SOFTWARE.
*/

#ifndef PSX_REVERB_H
#define PSX_REVERB_H

#include <math.h>
#include <stdint.h>
#include <stdlib.h>
#include <string.h>

#define SPU_REV_RATE 22050
#define SPU_REV_PRESET_LONGEST_COUNT (0x18040 / 2)

typedef struct {
	float       *spu_buffer;
	size_t       spu_buffer_count;
	size_t       spu_buffer_count_mask;

	uint32_t     BufferAddress;

	/* misc things */
	float        rate;

	/* converted reverb parameters */
	uint32_t dAPF1;
	uint32_t dAPF2;
	float    vIIR;
	float    vCOMB1;
	float    vCOMB2;
	float    vCOMB3;
	float    vCOMB4;
	float    vWALL;
	float    vAPF1;
	float    vAPF2;
	uint32_t mLSAME;
	uint32_t mRSAME;
	uint32_t mLCOMB1;
	uint32_t mRCOMB1;
	uint32_t mLCOMB2;
	uint32_t mRCOMB2;
	uint32_t dLSAME;
	uint32_t dRSAME;
	uint32_t mLDIFF;
	uint32_t mRDIFF;
	uint32_t mLCOMB3;
	uint32_t mRCOMB3;
	uint32_t mLCOMB4;
	uint32_t mRCOMB4;
	uint32_t dLDIFF;
	uint32_t dRDIFF;
	uint32_t mLAPF1;
	uint32_t mRAPF1;
	uint32_t mLAPF2;
	uint32_t mRAPF2;
	float    vLIN;
	float    vRIN;
} PsxReverb;

typedef struct PsxReverbPreset {
	uint16_t dAPF1;
	uint16_t dAPF2;
	int16_t  vIIR;
	int16_t  vCOMB1;
	int16_t  vCOMB2;
	int16_t  vCOMB3;
	int16_t  vCOMB4;
	int16_t  vWALL;
	int16_t  vAPF1;
	int16_t  vAPF2;
	uint16_t mLSAME;
	uint16_t mRSAME;
	uint16_t mLCOMB1;
	uint16_t mRCOMB1;
	uint16_t mLCOMB2;
	uint16_t mRCOMB2;
	uint16_t dLSAME;
	uint16_t dRSAME;
	uint16_t mLDIFF;
	uint16_t mRDIFF;
	uint16_t mLCOMB3;
	uint16_t mRCOMB3;
	uint16_t mLCOMB4;
	uint16_t mRCOMB4;
	uint16_t dLDIFF;
	uint16_t dRDIFF;
	uint16_t mLAPF1;
	uint16_t mRAPF1;
	uint16_t mLAPF2;
	uint16_t mRAPF2;
	int16_t  vLIN;
	int16_t  vRIN;
} PsxReverbPreset;


static float s2f(int16_t v) {
	return (float)(v) / 32768.0f;
}

static float alpha2fc(float alpha, float samplerate) {
	const double dt = 1.0 / samplerate;
	const double fc_inv = 2.0 * M_PI * (dt / alpha  - dt);

	return (float)(1.0 / fc_inv);
}

static float fc2alpha(float fc, float samplerate) {
	const double dt = 1.0 / samplerate;
	const double rc = 1.0 / (2.0 * M_PI * fc);

	return (float)(dt / (rc + dt));
}

static uint32_t nextpow2(uint32_t x) {
	x--;
	x |= x >> 1;
	x |= x >> 2;
	x |= x >> 4;
	x |= x >> 8;
	x |= x >> 16;
	x++;

	return x;
}

static const uint16_t roomPreset[0x20];

static void preset_load(PsxReverb *psx_rev) {
	float stretch_factor = psx_rev->rate / SPU_REV_RATE;

	const PsxReverbPreset *preset = (const PsxReverbPreset *)roomPreset;

	psx_rev->dAPF1   = (uint32_t)((preset->dAPF1 << 2) * stretch_factor);
	psx_rev->dAPF2   = (uint32_t)((preset->dAPF2 << 2) * stretch_factor);
	// correct 22050 Hz IIR alpha to our actual rate
	psx_rev->vIIR    = fc2alpha(alpha2fc(s2f(preset->vIIR), SPU_REV_RATE), psx_rev->rate);
	psx_rev->vCOMB1  = s2f(preset->vCOMB1);
	psx_rev->vCOMB2  = s2f(preset->vCOMB2);
	psx_rev->vCOMB3  = s2f(preset->vCOMB3);
	psx_rev->vCOMB4  = s2f(preset->vCOMB4);
	psx_rev->vWALL   = s2f(preset->vWALL);
	psx_rev->vAPF1   = s2f(preset->vAPF1);
	psx_rev->vAPF2   = s2f(preset->vAPF2);
	psx_rev->mLSAME  = (uint32_t)((preset->mLSAME << 2) * stretch_factor);
	psx_rev->mRSAME  = (uint32_t)((preset->mRSAME << 2) * stretch_factor);
	psx_rev->mLCOMB1 = (uint32_t)((preset->mLCOMB1 << 2) * stretch_factor);
	psx_rev->mRCOMB1 = (uint32_t)((preset->mRCOMB1 << 2) * stretch_factor);
	psx_rev->mLCOMB2 = (uint32_t)((preset->mLCOMB2 << 2) * stretch_factor);
	psx_rev->mRCOMB2 = (uint32_t)((preset->mRCOMB2 << 2) * stretch_factor);
	psx_rev->dLSAME  = (uint32_t)((preset->dLSAME << 2) * stretch_factor);
	psx_rev->dRSAME  = (uint32_t)((preset->dRSAME << 2) * stretch_factor);
	psx_rev->mLDIFF  = (uint32_t)((preset->mLDIFF << 2) * stretch_factor);
	psx_rev->mRDIFF  = (uint32_t)((preset->mRDIFF << 2) * stretch_factor);
	psx_rev->mLCOMB3 = (uint32_t)((preset->mLCOMB3 << 2) * stretch_factor);
	psx_rev->mRCOMB3 = (uint32_t)((preset->mRCOMB3 << 2) * stretch_factor);
	psx_rev->mLCOMB4 = (uint32_t)((preset->mLCOMB4 << 2) * stretch_factor);
	psx_rev->mRCOMB4 = (uint32_t)((preset->mRCOMB4 << 2) * stretch_factor);
	psx_rev->dLDIFF  = (uint32_t)((preset->dLDIFF << 2) * stretch_factor);
	psx_rev->dRDIFF  = (uint32_t)((preset->dRDIFF << 2) * stretch_factor);
	psx_rev->mLAPF1  = (uint32_t)((preset->mLAPF1 << 2) * stretch_factor);
	psx_rev->mRAPF1  = (uint32_t)((preset->mRAPF1 << 2) * stretch_factor);
	psx_rev->mLAPF2  = (uint32_t)((preset->mLAPF2 << 2) * stretch_factor);
	psx_rev->mRAPF2  = (uint32_t)((preset->mRAPF2 << 2) * stretch_factor);
	psx_rev->vLIN    = s2f(preset->vLIN);
	psx_rev->vRIN    = s2f(preset->vRIN);

	memset(psx_rev->spu_buffer, 0, psx_rev->spu_buffer_count * sizeof(psx_rev->spu_buffer[0]));
}

static int psx_reverb_init(PsxReverb* rev, uint32_t sample_rate) {
	memset(rev, 0, sizeof(*rev));
	rev->rate = (float)sample_rate;
	rev->spu_buffer_count = nextpow2((uint32_t)ceil(SPU_REV_PRESET_LONGEST_COUNT * (rev->rate / SPU_REV_RATE)));
	rev->spu_buffer_count_mask = rev->spu_buffer_count - 1;
	rev->spu_buffer = calloc(rev->spu_buffer_count, sizeof(float));

	if (rev->spu_buffer == NULL)
		return 0;

	preset_load(rev);

	return 1;
}

static void psx_reverb_uninit(PsxReverb* rev) {
	free(rev->spu_buffer);
}

static void psx_reverb_process(PsxReverb* rev, const float* input, float* output, uint32_t frames, uint32_t channels) {
	for (uint32_t i = 0; i < frames; i++) {
#define mem(idx) (rev->spu_buffer[(unsigned)((idx) + rev->BufferAddress) & rev->spu_buffer_count_mask])
		const float LeftInput  = input[i * channels];
		const float RightInput = (channels > 1 ? input[i * channels + 1] : LeftInput);

		const float Lin = rev->vLIN * LeftInput;
		const float Rin = rev->vRIN * RightInput;

		// same side reflection
		mem(rev->mLSAME) = (Lin + mem(rev->dLSAME) * rev->vWALL - mem(rev->mLSAME-1)) * rev->vIIR + mem(rev->mLSAME-1);
		mem(rev->mRSAME) = (Rin + mem(rev->dRSAME) * rev->vWALL - mem(rev->mRSAME-1)) * rev->vIIR + mem(rev->mRSAME-1);

		// different side reflection
		mem(rev->mLDIFF) = (Lin + mem(rev->dRDIFF) * rev->vWALL - mem(rev->mLDIFF-1)) * rev->vIIR + mem(rev->mLDIFF-1);
		mem(rev->mRDIFF) = (Rin + mem(rev->dLDIFF) * rev->vWALL - mem(rev->mRDIFF-1)) * rev->vIIR + mem(rev->mRDIFF-1);

		// early echo
		float Lout = rev->vCOMB1 * mem(rev->mLCOMB1) + rev->vCOMB2 * mem(rev->mLCOMB2) + rev->vCOMB3 * mem(rev->mLCOMB3) + rev->vCOMB4 * mem(rev->mLCOMB4);
		float Rout = rev->vCOMB1 * mem(rev->mRCOMB1) + rev->vCOMB2 * mem(rev->mRCOMB2) + rev->vCOMB3 * mem(rev->mRCOMB3) + rev->vCOMB4 * mem(rev->mRCOMB4);

		// late reverb APF1
		Lout -= rev->vAPF1 * mem(rev->mLAPF1-rev->dAPF1); mem(rev->mLAPF1) = Lout; Lout = Lout * rev->vAPF1 + mem(rev->mLAPF1-rev->dAPF1);
		Rout -= rev->vAPF1 * mem(rev->mRAPF1-rev->dAPF1); mem(rev->mRAPF1) = Rout; Rout = Rout * rev->vAPF1 + mem(rev->mRAPF1-rev->dAPF1);

		// late reverb APF2
		Lout -= rev->vAPF2 * mem(rev->mLAPF2-rev->dAPF2); mem(rev->mLAPF2) = Lout; Lout = Lout * rev->vAPF2 + mem(rev->mLAPF2-rev->dAPF2);
		Rout -= rev->vAPF2 * mem(rev->mRAPF2-rev->dAPF2); mem(rev->mRAPF2) = Rout; Rout = Rout * rev->vAPF2 + mem(rev->mRAPF2-rev->dAPF2);
#undef mem

		// output to mixer
		const float LeftOutput  = Lout;
		const float RightOutput = Rout;

		rev->BufferAddress = ((rev->BufferAddress + 1) & rev->spu_buffer_count_mask);

		output[i * channels] = channels > 1 ? LeftOutput : (LeftOutput + RightOutput) * 0.5f;

		if (channels > 1)
			output[i * channels + 1] = RightOutput;

		for (uint32_t channel = 2; channel < channels; channel++)
			output[i * channels + channel] = 0;
	}
}

static const uint16_t roomPreset[0x20] = {
	/* Name: Room, SPU mem required: 0x26C0 */
	0x007D, 0x005B, 0x6D80, 0x54B8, 0xBED0, 0x0000, 0x0000, 0xBA80,
	0x5800, 0x5300, 0x04D6, 0x0333, 0x03F0, 0x0227, 0x0374, 0x01EF,
	0x0334, 0x01B5, 0x0000, 0x0000, 0x0000, 0x0000, 0x0000, 0x0000,
	0x0000, 0x0000, 0x01B4, 0x0136, 0x00B8, 0x005C, 0x8000, 0x8000,
};

#endif