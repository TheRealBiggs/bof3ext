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

typedef struct {
	ma_sound sound;
	ma_decoder decoder;
	void* data;
} MiniaudioSound;

ma_result miniaudio_create_engine(ma_engine** engine) {
	xz_crc32_init();
	xz_crc64_init();

	*engine = malloc(sizeof(ma_engine));
	if (*engine == NULL)
		return MA_OUT_OF_MEMORY;

	ma_result result = ma_engine_init(NULL, *engine);
	if (result != MA_SUCCESS) {
		free(*engine);
		*engine = NULL;
	}

	return result;
}

void miniaudio_free_engine(ma_engine* engine) {
	ma_engine_uninit(engine);
	free(engine);
}

static ma_result init_sound(ma_engine* engine, MiniaudioSound* sound, ma_result result, ma_sound** output) {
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
	MiniaudioSound* sound = calloc(1, sizeof(MiniaudioSound));
	if (sound == NULL)
		return MA_OUT_OF_MEMORY;

	return init_sound(engine, sound, ma_decoder_init_file_w(path, NULL, &sound->decoder), output);
}

ma_result miniaudio_load_memory(ma_engine* engine, const void* data, size_t length, ma_sound** output) {
	*output = NULL;
	MiniaudioSound* sound = calloc(1, sizeof(MiniaudioSound));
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

	// The index records the uncompressed size of every block. Allocate once
	// and let single-call decoding use the output itself as its dictionary.
	uint64_t index_size = ((uint64_t)get_unaligned_le32(bytes + length - 8) + 1) * 4;

	if (index_size < 8 || index_size > length - 24)
		return MA_INVALID_DATA;

	const uint8_t* cursor = bytes + length - 12 - (size_t)index_size;
	const uint8_t* end = bytes + length - 16;
	uint64_t count;
	uint64_t size = 0;

	if (*cursor++ != 0 || !read_xz_vli(&cursor, end, &count))
		return MA_INVALID_DATA;

	for (uint64_t i = 0; i < count; i++) {
		uint64_t unpadded;
		uint64_t uncompressed;

		if (!read_xz_vli(&cursor, end, &unpadded) || !read_xz_vli(&cursor, end, &uncompressed))
			return MA_INVALID_DATA;

		if (uncompressed > SIZE_MAX - size)
			return MA_TOO_BIG;

		size += uncompressed;
	}

	if (size == 0)
		return MA_INVALID_DATA;

	MiniaudioSound* sound = calloc(1, sizeof(MiniaudioSound));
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

	struct xz_buf buffer = { bytes, 0, length, sound->data, 0, (size_t)size };
	enum xz_ret result = xz_dec_run(decoder, &buffer);
	xz_dec_end(decoder);

	if (result != XZ_STREAM_END || buffer.out_pos != size || buffer.in_pos != length) {
		free(sound->data);
		free(sound);
		return MA_INVALID_DATA;
	}

	return init_sound(engine, sound, ma_decoder_init_memory(sound->data, (size_t)size, NULL, &sound->decoder), output);
}

void miniaudio_free_sound(ma_sound* value) {
	MiniaudioSound* sound = (MiniaudioSound*)value;
	ma_sound_uninit(&sound->sound);
	ma_decoder_uninit(&sound->decoder);
	free(sound->data);
	free(sound);
}

void miniaudio_get_loop_points(ma_sound* value, ma_uint64* start, ma_uint64* end) {
	MiniaudioSound* sound = (MiniaudioSound*)value;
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
	return ((MiniaudioSound*)sound)->decoder.outputSampleRate;
}
