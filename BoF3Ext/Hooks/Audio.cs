using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoF3Ext.Hooks;


static unsafe class Audio {
	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	public static void PauseFieldBgm() {
		var id = BoF3.World.PersistentStateData.FieldMusicId;

		if ((BoF3.Battle.TransitionFlags & 0x40) != 0)
			id = 0xFF;

		AudioManager.Instance.PauseFieldBgm(id);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	public static void ResumeFieldBgm() {
		var audioMgr = AudioManager.Instance;
		var resume = (BoF3.Battle.TransitionFlags & 0x40) == 0 && (BoF3.Battle.ResultFlags & 8) == 0;
		audioMgr.BgmId = BoF3.World.PersistentStateData.FieldMusicId;

		if (resume)
			audioMgr.ResumeFieldBgm(BoF3.Audio.SelectedFieldBgmId);
		else
			audioMgr.DiscardFieldBgm();

		BoF3.World.PersistentStateData.FieldMusicId = audioMgr.BgmId;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int PlaySoundHook(ushort id) {
		AudioManager.Instance.PlaySound(id);

		return 0;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void StopSoundEffectsHook()
		=> AudioManager.Instance.StopLoopingSoundEffects();

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int SetSoundVolumeHook(ushort id, int volume) {
		AudioManager.Instance.SetSoundVolume(id, volume);

		return 0;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void LoadSndFileHook(uint id) {
		var group = id >> 12;
		var names = (BoF3.GameString*)BoF3.Audio.SndFileNameTables[(int)group];
		var audioMgr = AudioManager.Instance;
		audioMgr.BgmId = BoF3.World.PersistentStateData.FieldMusicId;
		audioMgr.PlaySndFile($"SND/{names[id & 0xFFF]}.DAT", group == 0);
		BoF3.World.PersistentStateData.FieldMusicId = audioMgr.BgmId;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int IsSndFileFinishedHook()
		=> AudioManager.Instance.IsSndFilePlaying ? 0 : 1;

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void LoadBgmFileHook(int id)
		=> AudioManager.Instance.LoadBgmFile(id);

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void PlayBgmHook(int id, uint frames) {
		var audioMgr = AudioManager.Instance;
		audioMgr.BgmId = BoF3.World.PersistentStateData.FieldMusicId;
		audioMgr.PlayBgm(id, frames);
		BoF3.World.PersistentStateData.FieldMusicId = audioMgr.BgmId;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void FadeOutBgmAndStopHook(uint frames) {
		var audioMgr = AudioManager.Instance;
		audioMgr.BgmId = BoF3.World.PersistentStateData.FieldMusicId;
		audioMgr.FadeOutBgmAndStop(frames);
		BoF3.World.PersistentStateData.FieldMusicId = audioMgr.BgmId;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void PauseBgmHook()
		=> AudioManager.Instance.PauseBgm();

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void ResumeBgmHook()
		=> AudioManager.Instance.ResumeBgm();

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void FadeInBgmHook(uint frames)
		=> AudioManager.Instance.FadeInBgm(frames);

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void FadeOutBgmHook(uint frames)
		=> AudioManager.Instance.FadeOutBgm(frames);

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static int IsBgmPlayingHook()
		=> AudioManager.Instance.IsBgmPlaying ? 1 : 0;

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void StopAudioHook()
		=> AudioManager.Instance.StopAudio();

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void LoadSoundBankHook(int index, nint data, int dataLen)
		=> AudioManager.Instance.LoadSoundBank(index, new ReadOnlySpan<byte>((void*)data, dataLen));

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void FreeAudioHook()
		=> AudioManager.Instance.Dispose();


	public static void Update() {
		var audioMgr = AudioManager.Instance;
		audioMgr.BgmId = BoF3.World.PersistentStateData.FieldMusicId;
		audioMgr.Update();
		BoF3.World.PersistentStateData.FieldMusicId = audioMgr.BgmId;
	}

	public static void Dispose()
		=> AudioManager.Instance.Dispose();


	public static void Enable() {
		BoF3.Audio.HookPlaySound(&PlaySoundHook);
		BoF3.Audio.HookStopSoundEffects(&StopSoundEffectsHook);
		BoF3.Audio.HookSetSoundVolume(&SetSoundVolumeHook);
		BoF3.Audio.HookLoadSndFile(&LoadSndFileHook);
		BoF3.Audio.HookIsSndFileFinished(&IsSndFileFinishedHook);
		BoF3.Audio.HookLoadBgmFile(&LoadBgmFileHook);
		BoF3.Audio.HookPlayBgm(&PlayBgmHook);
		BoF3.Audio.HookFadeOutBgmAndStop(&FadeOutBgmAndStopHook);
		BoF3.Audio.HookPauseBgm(&PauseBgmHook);
		BoF3.Audio.HookResumeBgm(&ResumeBgmHook);
		BoF3.Audio.HookFadeInBgm(&FadeInBgmHook);
		BoF3.Audio.HookFadeOutBgm(&FadeOutBgmHook);
		BoF3.Audio.HookIsBgmPlaying(&IsBgmPlayingHook);
		BoF3.Audio.HookStopAudio(&StopAudioHook);
		BoF3.Audio.HookLoadSoundBank(&LoadSoundBankHook);
		BoF3.Audio.HookFreeAudio(&FreeAudioHook);
	}
}
