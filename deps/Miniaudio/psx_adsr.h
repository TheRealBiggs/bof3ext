#ifndef PSX_ADSR_H
#define PSX_ADSR_H

#include <stdint.h>

/*
 * https://psx-spx.consoledev.net/soundprocessingunitspu/#spu-volume-and-adsr-generator
 */

enum { ADSR_ATTACK, ADSR_DECAY, ADSR_SUSTAIN, ADSR_RELEASE, ADSR_OFF };

typedef struct {
	uint16_t adsr1;
	uint16_t adsr2;
	uint32_t counter;
	int32_t level;
	int phase;
} PsxAdsr;

static void psx_adsr_key_on(PsxAdsr* adsr) {
	adsr->counter = 0;
	adsr->level = 0;
	adsr->phase = ADSR_ATTACK;
}

static void psx_adsr_key_off(PsxAdsr* adsr) {
	if (adsr->phase != ADSR_OFF) {
		adsr->counter = 0;
		adsr->phase = ADSR_RELEASE;
	}
}

static void psx_adsr_tick(PsxAdsr* adsr) {
	if (adsr->phase == ADSR_OFF)
		return;

	uint32_t shift;
	uint32_t step_value = 0;
	int decreasing;
	int exponential;
	int frozen;

	switch (adsr->phase) {
		case ADSR_ATTACK:
			shift = (adsr->adsr1 >> 10) & 31;
			step_value = (adsr->adsr1 >> 8) & 3;
			decreasing = 0;
			exponential = (adsr->adsr1 & 0x8000) != 0;
			frozen = shift == 31 && step_value == 3;
			break;
		case ADSR_DECAY:
			shift = (adsr->adsr1 >> 4) & 15;
			decreasing = 1;
			exponential = 1;
			frozen = 0;
			break;
		case ADSR_SUSTAIN:
			shift = (adsr->adsr2 >> 8) & 31;
			step_value = (adsr->adsr2 >> 6) & 3;
			decreasing = (adsr->adsr2 & 0x4000) != 0;
			exponential = (adsr->adsr2 & 0x8000) != 0;
			frozen = shift == 31 && step_value == 3;
			break;
		default:
			shift = adsr->adsr2 & 31;
			decreasing = 1;
			exponential = (adsr->adsr2 & 0x20) != 0;
			frozen = shift == 31;
			break;
	}

	int32_t step = decreasing ? -8 + (int32_t)step_value : 7 - (int32_t)step_value;
	step *= 1 << (shift < 11 ? 11 - shift : 0);
	uint32_t increment = 0x8000u >> (shift > 11 ? shift - 11 : 0);

	if (exponential && !decreasing && adsr->level > 0x6000) {
		if (shift < 10)
			step >>= 2;
		else if (shift >= 11)
			increment >>= 2;
		else {
			step >>= 1;
			increment >>= 1;
		}
	} else if (exponential && decreasing)
		step = (step * adsr->level) >> 15;

	if (!frozen && increment == 0)
		increment = 1;

	adsr->counter += increment;

	if ((adsr->counter & 0x8000) == 0)
		return;

	adsr->counter = 0;
	adsr->level += step;

	if (adsr->level < 0)
		adsr->level = 0;
	else if (adsr->level > 0x7FFF)
		adsr->level = 0x7FFF;

	if (adsr->phase == ADSR_ATTACK && adsr->level == 0x7FFF)
		adsr->phase = ADSR_DECAY;
	else if (adsr->phase == ADSR_DECAY && adsr->level <= ((adsr->adsr1 & 15) + 1) * 0x800)
		adsr->phase = ADSR_SUSTAIN;
	else if (decreasing && adsr->phase >= ADSR_SUSTAIN && adsr->level == 0)
		adsr->phase = ADSR_OFF;
}

#endif