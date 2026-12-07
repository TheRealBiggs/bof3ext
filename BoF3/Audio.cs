using System;

using BoF3Ext.Generators;

namespace BoF3;


public static partial class Audio {
	public struct SoundSample {
		public uint Offset;
		public uint Length;
	}


	[GameFunction(0x587740, hookable: true)]
	public static partial int PlaySound(ushort id);

	[GameFunction(0x587860, hookable: true)]
	public static partial void StopSoundEffects();

	[GameFunction(0x587890, hookable: true)]
	public static partial int SetSoundVolume(ushort id, int volume);

	[GameFunction(0x587910, hookable: true)]
	public static partial void LoadSndFile(uint id);

	[GameFunction(0x587A00, hookable: true)]
	public static partial int IsSndFileFinished();

	[GameFunction(0x587A20, hookable: true)]
	public static partial void LoadBgmFile(int id);

	[GameFunction(0x587AE0, hookable: true)]
	public static partial void PlayBgm(int id, uint fadeFrames);

	[GameFunction(0x587B40, hookable: true)]
	public static partial void FadeOutBgmAndStop(uint frames);

	[GameFunction(0x587B80, hookable: true)]
	public static partial void PauseBgm();

	[GameFunction(0x587B90, hookable: true)]
	public static partial void ResumeBgm();

	[GameFunction(0x587BA0, hookable: true)]
	public static partial void FadeInBgm(uint frames);

	[GameFunction(0x587BE0, hookable: true)]
	public static partial void FadeOutBgm(uint frames);

	[GameFunction(0x587C20, hookable: true)]
	public static partial int IsBgmPlaying();

	[GameFunction(0x587C30, hookable: true)]
	public static partial void StopAudio();

	[GameFunction(0x587CD0, hookable: true)]
	public static partial void LoadSoundBank(int index, nint data, int dataLen);

	[GameFunction(0x5A6980, hookable: true)]
	public static partial void FreeAudio();


	[GameVariable(0x6653B0, arrayLength: 3)]
	public static partial Span<nint> SndFileNameTables { get; set; }

	[GameVariable(0x904CD0)]
	public static partial byte SelectedFieldBgmId { get; set; }
}
