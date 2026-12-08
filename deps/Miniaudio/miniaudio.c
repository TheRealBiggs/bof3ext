#define _USE_MATH_DEFINES
#include <math.h>

#define STB_VORBIS_HEADER_ONLY
#include <stb_vorbis.c>

#define MA_NO_RESOURCE_MANAGER
#define MA_NO_ENCODING
#define MA_NO_GENERATION
#define MINIAUDIO_IMPLEMENTATION
#include <miniaudio.h>

#undef STB_VORBIS_HEADER_ONLY
#include <stb_vorbis.c>

#include <stdlib.h>
#include <string.h>

#include "xz/xz_config.h"
#include "psx_adsr.h"
#include "psx_reverb.h"


typedef struct {
	ma_node_base base;
	ma_sound* sound;
	PsxAdsr adsr;
	uint32_t sample_rate;
	uint32_t clock;
	ma_uint32 command;
	ma_uint32 finished;
} MAEnvelope;

typedef struct {
	ma_node_base base;
	PsxReverb reverb;
} MAReverb;

typedef struct {
	ma_engine engine;
	MAReverb reverb;
} MAEngine;

typedef struct {
	ma_sound sound;
	ma_decoder decoder;
	void* data;
	MAEnvelope envelope;
	ma_bool32 hasEnvelope;
	ma_splitter_node reverbSend;
	ma_bool32 hasReverb;
} MASound;


static void process_envelope(ma_node* node, const float** input, ma_uint32* inputFrames, float** output, ma_uint32* outputFrames) {
	MAEnvelope* env = (MAEnvelope*)node;
	ma_uint32 cmd = ma_atomic_exchange_32(&env->command, 0);

	if (cmd == 1) {
		psx_adsr_key_on(&env->adsr);
		env->clock = 0;
	} else if (cmd == 2)
		psx_adsr_key_off(&env->adsr);

	ma_uint32 channels = ma_node_get_output_channels(node, 0);
	ma_uint32 frames = *inputFrames < *outputFrames ? *inputFrames : *outputFrames;

	for (ma_uint32 i = 0; i < frames; i++) {
		float gain = env->adsr.level / 32768.0f;

		for (ma_uint32 channel = 0; channel < channels; channel++)
			output[0][i * channels + channel] = input[0][i * channels + channel] * gain;

		env->clock += 44100;

		while (env->clock >= env->sample_rate) {
			psx_adsr_tick(&env->adsr);
			env->clock -= env->sample_rate;
		}
	}

	if (env->adsr.phase == ADSR_OFF) {
		ma_sound_stop(env->sound);
		ma_atomic_exchange_32(&env->finished, 1);
	}

	*inputFrames = frames;
	*outputFrames = frames;
}


static const ma_node_vtable envelope_vtable = { process_envelope, NULL, 1, 1, 0 };


ma_result miniaudio_set_adsr(ma_sound* value, ma_uint16 adsr1, ma_uint16 adsr2) {
	MASound* sound = (MASound*)value;
	MAEnvelope* env = &sound->envelope;
	ma_engine* engine = ma_sound_get_engine(value);

	if (!sound->hasEnvelope) {
		ma_uint32 channels = ma_node_get_output_channels(value, 0);
		ma_node_config cfg = ma_node_config_init();
		cfg.vtable = &envelope_vtable;
		cfg.pInputChannels = &channels;
		cfg.pOutputChannels = &channels;
		ma_result res = ma_node_init(ma_engine_get_node_graph(engine), &cfg, NULL, &env->base);

		if (res != MA_SUCCESS)
			return res;

		env->sound = value;
		env->sample_rate = ma_engine_get_sample_rate(engine);
		env->adsr.phase = ADSR_OFF;
		ma_node* output = sound->hasReverb ? (ma_node*)&sound->reverbSend : ma_node_graph_get_endpoint(ma_engine_get_node_graph(engine));
		res = ma_node_attach_output_bus(env, 0, output, 0);

		if (res == MA_SUCCESS)
			res = ma_node_attach_output_bus(value, 0, env, 0);

		if (res != MA_SUCCESS) {
			ma_node_uninit(&env->base, NULL);

			return res;
		}

		sound->hasEnvelope = MA_TRUE;
	}

	env->adsr.adsr1 = adsr1;
	env->adsr.adsr2 = adsr2;

	return MA_SUCCESS;
}

void miniaudio_key_on(ma_sound* value) {
	MASound* sound = (MASound*)value;

	if (sound->hasEnvelope) {
		ma_atomic_exchange_32(&sound->envelope.finished, 0);
		ma_atomic_exchange_32(&sound->envelope.command, 1);
	}
}

void miniaudio_release_sound(ma_sound* value) {
	MASound* sound = (MASound*)value;

	if (sound->hasEnvelope)
		ma_atomic_exchange_32(&sound->envelope.command, 2);
	else
		ma_sound_stop(value);
}

ma_bool32 miniaudio_at_end(ma_sound* value) {
	MASound* sound = (MASound*)value;

	return ma_sound_at_end(value) || (sound->hasEnvelope && ma_atomic_load_32(&sound->envelope.finished));
}

static void process_reverb(ma_node* node, const float** input, ma_uint32* inputFrames, float** output, ma_uint32* outputFrames) {
	MAReverb* reverb = (MAReverb*)node;
	ma_uint32 channels = ma_node_get_output_channels(node, 0);
	psx_reverb_process(&reverb->reverb, input[0], output[0], *outputFrames, channels);

	// BoF3 selects PsyQ Room reverb preset and sets both reverb depths to 40/127
	const float gain = (32767 * 40 / 127) / 32768.0f;

	for (ma_uint32 i = 0; i < *outputFrames * channels; i++)
		output[0][i] *= gain;
}

static const ma_node_vtable reverb_vtable = { process_reverb, NULL, 1, 1, MA_NODE_FLAG_CONTINUOUS_PROCESSING };

ma_result miniaudio_set_reverb_send(ma_sound* value, ma_bool32 enabled) {
	MASound* sound = (MASound*)value;
	MAEngine* engine = (MAEngine*)ma_sound_get_engine(value);

	if (sound->hasReverb) {
		ma_node_set_output_bus_volume(&sound->reverbSend, 1, enabled ? 1.0f : 0.0f);

		return MA_SUCCESS;
	}

	if (!enabled)
		return MA_SUCCESS;

	ma_node_graph* graph = ma_engine_get_node_graph(&engine->engine);
	ma_splitter_node_config cfg = ma_splitter_node_config_init(ma_node_get_output_channels(value, 0));
	ma_result res = ma_splitter_node_init(graph, &cfg, NULL, &sound->reverbSend);

	if (res != MA_SUCCESS)
		return res;

	res = ma_node_attach_output_bus(&sound->reverbSend, 0, ma_node_graph_get_endpoint(graph), 0);

	if (res == MA_SUCCESS)
		res = ma_node_attach_output_bus(&sound->reverbSend, 1, &engine->reverb, 0);

	if (res == MA_SUCCESS) {
		ma_node* source = sound->hasEnvelope ? (ma_node*)&sound->envelope : (ma_node*)value;
		res = ma_node_attach_output_bus(source, 0, &sound->reverbSend, 0);
	}

	if (res != MA_SUCCESS) {
		ma_splitter_node_uninit(&sound->reverbSend, NULL);

		return res;
	}

	sound->hasReverb = MA_TRUE;
	return MA_SUCCESS;
}

ma_result miniaudio_create_engine(ma_engine** engine) {
	xz_crc32_init();
	xz_crc64_init();

	*engine = malloc(sizeof(MAEngine));

	if (*engine == NULL)
		return MA_OUT_OF_MEMORY;

	ma_result res = ma_engine_init(NULL, *engine);

	if (res != MA_SUCCESS) {
		free(*engine);
		*engine = NULL;

		return res;
	}

	MAEngine* state = (MAEngine*)*engine;
	ma_uint32 channels = ma_engine_get_channels(*engine);

	ma_node_config cfg = ma_node_config_init();
	cfg.vtable = &reverb_vtable;
	cfg.pInputChannels = &channels;
	cfg.pOutputChannels = &channels;

	if (!psx_reverb_init(&state->reverb.reverb, ma_engine_get_sample_rate(*engine))) {
		ma_engine_uninit(*engine);
		free(*engine);
		*engine = NULL;

		return MA_OUT_OF_MEMORY;
	}

	res = ma_node_init(ma_engine_get_node_graph(*engine), &cfg, NULL, &state->reverb.base);

	if (res == MA_SUCCESS) {
		res = ma_node_attach_output_bus(&state->reverb, 0, ma_node_graph_get_endpoint(ma_engine_get_node_graph(*engine)), 0);

		if (res != MA_SUCCESS)
			ma_node_uninit(&state->reverb.base, NULL);
	}

	if (res != MA_SUCCESS) {
		psx_reverb_uninit(&state->reverb.reverb);
		ma_engine_uninit(*engine);
		free(*engine);
		*engine = NULL;
	}

	return res;
}

void miniaudio_free_engine(ma_engine* engine) {
	MAEngine* state = (MAEngine*)engine;
	ma_node_uninit(&state->reverb.base, NULL);
	psx_reverb_uninit(&state->reverb.reverb);
	ma_engine_uninit(engine);
	free(engine);
}

static ma_result init_sound(ma_engine* engine, MASound* sound, ma_result result, ma_sound** output) {
	if (result == MA_SUCCESS) {
		result = ma_sound_init_from_data_source(
			engine,
			&sound->decoder,
			MA_SOUND_FLAG_NO_SPATIALIZATION,
			NULL,
			&sound->sound
		);

		if (result != MA_SUCCESS)
			ma_decoder_uninit(&sound->decoder);
	}

	if (result != MA_SUCCESS) {
		free(sound->data);
		free(sound);

		return result;
	}

	*output = &sound->sound;

	return MA_SUCCESS;
}

ma_result miniaudio_load_file(ma_engine* engine, const wchar_t* path, ma_sound** output) {
	*output = NULL;
	MASound* sound = calloc(1, sizeof(MASound));

	if (sound == NULL)
		return MA_OUT_OF_MEMORY;

	return init_sound(engine, sound, ma_decoder_init_file_w(path, NULL, &sound->decoder), output);
}

ma_result miniaudio_load_memory(ma_engine* engine, const void* data, size_t length, ma_sound** output) {
	*output = NULL;
	MASound* sound = calloc(1, sizeof(MASound));

	if (sound == NULL)
		return MA_OUT_OF_MEMORY;

	sound->data = malloc(length);

	if (sound->data == NULL) {
		free(sound);

		return MA_OUT_OF_MEMORY;
	}

	memcpy(sound->data, data, length);

	return init_sound(engine, sound, ma_decoder_init_memory(sound->data, length, NULL, &sound->decoder), output);
}

static int read_xz_vli(const uint8_t** cursor, const uint8_t* end, uint64_t* value) {
	*value = 0;

	for (unsigned int shift = 0; shift < 63 && *cursor < end; shift += 7) {
		uint8_t byte = *(*cursor)++;
		*value |= (uint64_t)(byte & 0x7F) << shift;

		if ((byte & 0x80) == 0)
			return 1;
	}

	return 0;
}

ma_result miniaudio_load_xz_memory(ma_engine* engine, const void* data, size_t length, ma_sound** output) {
	*output = NULL;

	const uint8_t* bytes = data;

	if (length < 24 || bytes[length - 2] != 'Y' || bytes[length - 1] != 'Z')
		return MA_INVALID_DATA;

	uint64_t indexSize = ((uint64_t)get_unaligned_le32(bytes + length - 8) + 1) * 4;

	if (indexSize < 8 || indexSize > length - 24)
		return MA_INVALID_DATA;

	const uint8_t* cursor = bytes + length - 12 - (size_t)indexSize;
	const uint8_t* end = bytes + length - 16;
	uint64_t count;
	uint64_t size = 0;

	if (*cursor++ != 0 || !read_xz_vli(&cursor, end, &count))
		return MA_INVALID_DATA;

	for (uint64_t i = 0; i < count; i++) {
		uint64_t unpad;
		uint64_t uncomp;

		if (!read_xz_vli(&cursor, end, &unpad) || !read_xz_vli(&cursor, end, &uncomp))
			return MA_INVALID_DATA;

		if (uncomp > SIZE_MAX - size)
			return MA_TOO_BIG;

		size += uncomp;
	}

	if (size == 0)
		return MA_INVALID_DATA;

	MASound* sound = calloc(1, sizeof(MASound));
	struct xz_dec* decoder = xz_dec_init(XZ_SINGLE, 0);

	if (sound == NULL || decoder == NULL) {
		free(sound);
		xz_dec_end(decoder);

		return MA_OUT_OF_MEMORY;
	}

	sound->data = malloc((size_t)size);

	if (sound->data == NULL) {
		free(sound);
		xz_dec_end(decoder);

		return MA_OUT_OF_MEMORY;
	}

	struct xz_buf buf = { bytes, 0, length, sound->data, 0, (size_t)size };
	enum xz_ret res = xz_dec_run(decoder, &buf);
	xz_dec_end(decoder);

	if (res != XZ_STREAM_END || buf.out_pos != size || buf.in_pos != length) {
		free(sound->data);
		free(sound);

		return MA_INVALID_DATA;
	}

	return init_sound(engine, sound, ma_decoder_init_memory(sound->data, (size_t)size, NULL, &sound->decoder), output);
}

void miniaudio_free_sound(ma_sound* value) {
	MASound* sound = (MASound*)value;

	if (sound->hasReverb)
		ma_splitter_node_uninit(&sound->reverbSend, NULL);

	if (sound->hasEnvelope)
		ma_node_uninit(&sound->envelope.base, NULL);

	ma_sound_uninit(&sound->sound);
	ma_decoder_uninit(&sound->decoder);
	free(sound->data);
	free(sound);
}

void miniaudio_get_loop_points(ma_sound* value, ma_uint64* start, ma_uint64* end) {
	MASound* sound = (MASound*)value;
	*start = MA_UINT64_MAX;
	*end = MA_UINT64_MAX;

	if (sound->decoder.pBackendVTable != &g_ma_decoding_backend_vtable_stbvorbis)
		return;

	ma_stbvorbis* backend = (ma_stbvorbis*)sound->decoder.pBackend;
	stb_vorbis_comment comments = stb_vorbis_get_comment(backend->stb);

	for (int i = 0; i < comments.comment_list_length; i++) {
		const char* comment = comments.comment_list[i];
		const char* text;
		ma_uint64* target;

		if (strncmp(comment, "LOOP_START=", 11) == 0) {
			text = comment + 11;
			target = start;
		} else if (strncmp(comment, "LOOP_END=", 9) == 0) {
			text = comment + 9;
			target = end;
		} else
			continue;

		char* tail;
		ma_uint64 number = strtoull(text, &tail, 10);

		if (*text >= '0' && *text <= '9' && *tail == '\0')
			*target = number;
	}
}

ma_result miniaudio_set_loop_points(ma_sound* sound, ma_uint64 start, ma_uint64 end) {
	return ma_data_source_set_loop_point_in_pcm_frames(ma_sound_get_data_source(sound), start, end);
}

ma_uint32 miniaudio_get_sample_rate(ma_sound* sound) {
	return ((MASound*)sound)->decoder.outputSampleRate;
}
