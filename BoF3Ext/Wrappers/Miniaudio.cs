using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoF3Ext.Wrappers;


static unsafe partial class Miniaudio {
	public struct Engine { }
	public struct Sound { }


	[LibraryImport("miniaudio", EntryPoint = "miniaudio_create_engine")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial int CreateEngine(out Engine* engine);

	[LibraryImport("miniaudio", EntryPoint = "ma_engine_start")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial int StartEngine(Engine* engine);

	[LibraryImport("miniaudio", EntryPoint = "ma_engine_stop")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial int StopEngine(Engine* engine);

	[LibraryImport("miniaudio", EntryPoint = "miniaudio_free_engine")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial void FreeEngine(Engine* engine);

	[LibraryImport("miniaudio", EntryPoint = "miniaudio_load_file", StringMarshalling = StringMarshalling.Utf16)]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial int LoadFile(Engine* engine, string path, out Sound* sound);

	[LibraryImport("miniaudio", EntryPoint = "miniaudio_load_memory")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial int LoadMemory(Engine* engine, void* data, nuint length, out Sound* sound);

	[LibraryImport("miniaudio", EntryPoint = "miniaudio_load_xz_memory")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial int LoadXzMemory(Engine* engine, void* data, nuint length, out Sound* sound);

	[LibraryImport("miniaudio", EntryPoint = "miniaudio_free_sound")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial void FreeSound(Sound* sound);

	[LibraryImport("miniaudio", EntryPoint = "ma_sound_start")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial int Start(Sound* sound);

	[LibraryImport("miniaudio", EntryPoint = "ma_sound_stop")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial int Stop(Sound* sound);

	[LibraryImport("miniaudio", EntryPoint = "ma_sound_is_playing")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial uint IsPlaying(Sound* sound);

	[LibraryImport("miniaudio", EntryPoint = "miniaudio_at_end")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial uint AtEnd(Sound* sound);

	[LibraryImport("miniaudio", EntryPoint = "miniaudio_set_adsr")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial int SetAdsr(Sound* sound, ushort adsr1, ushort adsr2);

	[LibraryImport("miniaudio", EntryPoint = "miniaudio_set_reverb_send")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial int SetReverbSend(Sound* sound, uint enabled);

	[LibraryImport("miniaudio", EntryPoint = "miniaudio_key_on")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial void KeyOn(Sound* sound);

	[LibraryImport("miniaudio", EntryPoint = "miniaudio_release_sound")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial void ReleaseSound(Sound* sound);

	[LibraryImport("miniaudio", EntryPoint = "ma_sound_set_volume")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial void SetVolume(Sound* sound, float volume);

	[LibraryImport("miniaudio", EntryPoint = "ma_sound_set_pan")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial void SetPan(Sound* sound, float pan);

	[LibraryImport("miniaudio", EntryPoint = "ma_sound_set_pitch")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial void SetPitch(Sound* sound, float pitch);

	[LibraryImport("miniaudio", EntryPoint = "ma_sound_set_looping")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial void SetLooping(Sound* sound, uint looping);

	[LibraryImport("miniaudio", EntryPoint = "miniaudio_get_loop_points")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial void GetLoopPoints(Sound* sound, out ulong start, out ulong end);

	[LibraryImport("miniaudio", EntryPoint = "miniaudio_set_loop_points")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial int SetLoopPoints(Sound* sound, ulong start, ulong end);

	[LibraryImport("miniaudio", EntryPoint = "ma_sound_seek_to_pcm_frame")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial int Seek(Sound* sound, ulong frame);

	[LibraryImport("miniaudio", EntryPoint = "ma_sound_get_cursor_in_pcm_frames")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial int GetCursor(Sound* sound, out ulong frame);

	[LibraryImport("miniaudio", EntryPoint = "ma_sound_get_length_in_pcm_frames")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial int GetLength(Sound* sound, out ulong frames);

	[LibraryImport("miniaudio", EntryPoint = "miniaudio_get_sample_rate")]
	[UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
	public static partial uint GetSampleRate(Sound* sound);
}