using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;

using BoF3Ext.Wrappers;

namespace BoF3Ext;


unsafe partial class AudioManager : Singleton<AudioManager>, IDisposable {
	class SoundBank {
		public readonly uint[] Commands = new uint[96];
		public readonly int[] Voices = new int[96];

		public SoundBank() {
			Array.Fill(Voices, -1);
		}
	}


	class SoundEntry {
		public Miniaudio.Sound* Pointer;
		public bool AutoRelease;
		public float BaseGain = 1;
	}


	class SoundBankProperties {
		public Dictionary<int, VoiceProperties?[]> Effects { get; set; } = [];
	}

	record class VoiceProperties(
		int Left,
		int Right,
		ushort? Adsr1 = null,
		ushort? Adsr2 = null,
		bool Reverb = false
	);

	[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
	[JsonSerializable(typeof(SoundBankProperties))]
	partial class SoundBankPropertiesJsonContext : JsonSerializerContext;


	readonly SoundBank?[] banks = new SoundBank?[6];
	readonly int[] channels = [
		-1, -1, -1, -1, -1, -1, -1, -1,
		-1, -1, -1, -1, -1, -1, -1, -1,
		-1, -1, -1, -1, -1, -1, -1
	];

	int loadedBgmId = -1;
	int loadedBgmSound = -1;
	bool loadedBgmLoops;
	int bgmSound = -1;
	bool bgmLoops;
	int fieldBgmId = -1;
	int fieldBgmSound = -1;
	bool fieldBgmLoops;
	int sndSound = -1;
	bool sndUsesBgm;
	float bgmVolume;
	float fadeStep;
	float fadeTarget;
	uint fadeFrames;
	bool stopAfterFade;

	readonly Dictionary<int, SoundEntry> sounds = [];
	readonly List<int> finishedSounds = [];

	Miniaudio.Engine* engine;
	int nextSoundId;


	public byte BgmId { get; set; } = 0xFF;
	public bool IsBgmPlaying => IsPlaying(bgmSound);
	public bool IsSndFilePlaying => IsPlaying(sndUsesBgm ? bgmSound : sndSound);


	public bool Initialise() {
		if (engine != null)
			return true;

		var err = Miniaudio.CreateEngine(out engine);

		if (err != 0) {
			Console.WriteErrorLine($"Error initialising miniaudio: {err}");

			return false;
		}

		return true;
	}

	public void Pause() {
		if (engine != null)
			Miniaudio.StopEngine(engine);
	}

	public void Resume() {
		if (engine != null)
			Miniaudio.StartEngine(engine);
	}

	public int LoadSound(string filepath) {
		if (!Path.IsPathRooted(filepath)) {
			var directory = Path.Combine("NewData/Audio", Path.GetDirectoryName(filepath) ?? "");
			var name = Path.GetFileNameWithoutExtension(filepath);
			var compressed = Path.Combine(directory, $"{name}.ogg.xz");

			if (File.Exists(compressed)) {
				var id = LoadSoundFile(compressed);

				if (id != -1)
					return id;
			}

			if (Directory.Exists(directory)) {
				var files = Directory.GetFiles(directory, $"{name}.*");
				Array.Sort(files, StringComparer.OrdinalIgnoreCase);

				foreach (var file in files) {
					if (file.EndsWith(".xz", StringComparison.OrdinalIgnoreCase))
						continue;

					var id = LoadSoundFile(file);

					if (id != -1)
						return id;
				}
			}
		}

		return LoadSoundFile(filepath);
	}

	public int LoadSound(byte* data, nuint dataLen) {
		if (Miniaudio.LoadMemory(engine, data, dataLen, out var sound) != 0)
			return -1;

		return AddSound(sound);
	}

	public int LoadSound(ReadOnlySpan<byte> data) {
		fixed (byte* ptr = data)
			return LoadSound(ptr, (nuint)data.Length);
	}

	public bool Play(int id, bool looping = false)
		=> StartSound(id, looping);

	public int PlayOneShot(string filepath)
		=> StartOneShot(LoadSound(filepath));

	public int PlayOneShot(byte* data, nuint dataLen)
		=> StartOneShot(LoadSound(data, dataLen));

	public int PlayOneShot(ReadOnlySpan<byte> data)
		=> StartOneShot(LoadSound(data));

	public int PlayLooping(
		string filepath, float startTime = 0, ulong loopStart = UInt64.MaxValue, ulong loopEnd = UInt64.MaxValue
	)
		=> StartLooping(LoadSound(filepath), startTime, loopStart, loopEnd);

	public int PlayLooping(
		byte* data, nuint dataLen, float startTime = 0, ulong loopStart = UInt64.MaxValue, ulong loopEnd = UInt64.MaxValue
	)
		=> StartLooping(LoadSound(data, dataLen), startTime, loopStart, loopEnd);

	public int PlayLooping(
		ReadOnlySpan<byte> data, float startTime = 0, ulong loopStart = UInt64.MaxValue, ulong loopEnd = UInt64.MaxValue
	)
		=> StartLooping(LoadSound(data), startTime, loopStart, loopEnd);

	public void Pause(int id) {
		if (sounds.TryGetValue(id, out var sound))
			Miniaudio.Stop(sound.Pointer);
	}

	public void Resume(int id) {
		if (sounds.TryGetValue(id, out var sound))
			Miniaudio.Start(sound.Pointer);
	}

	public void UnloadSound(int id) {
		if (sounds.Remove(id, out var sound))
			Miniaudio.FreeSound(sound.Pointer);
	}

	public void SetVolume(int id, float volume) {
		if (sounds.TryGetValue(id, out var sound))
			Miniaudio.SetVolume(sound.Pointer, volume * sound.BaseGain);
	}

	public void SetPitch(int id, float pitch) {
		if (sounds.TryGetValue(id, out var sound))
			Miniaudio.SetPitch(sound.Pointer, pitch);
	}

	public void SetFrequency(int id, uint frequency) {
		if (sounds.TryGetValue(id, out var sound)) {
			var pitch = frequency == 0 ? 1f : frequency / (float)Miniaudio.GetSampleRate(sound.Pointer);
			Miniaudio.SetPitch(sound.Pointer, pitch);
		}
	}

	public float GetTime(int id) {
		if (!sounds.TryGetValue(id, out var sound) || Miniaudio.GetCursor(sound.Pointer, out var frame) != 0)
			return -1;

		return frame / (float)Miniaudio.GetSampleRate(sound.Pointer);
	}

	public bool IsPlaying(int id)
		=> sounds.TryGetValue(id, out var sound) && Miniaudio.IsPlaying(sound.Pointer) != 0;

	public void Update() {
		if (fadeFrames != 0) {
			bgmVolume += fadeStep;
			fadeFrames--;

			if (fadeFrames == 0)
				bgmVolume = fadeTarget;

			SetVolume(bgmSound, GetVolume(bgmVolume));

			if (fadeFrames == 0 && stopAfterFade) {
				Pause(bgmSound);
				BgmId = 0xFF;
			}
		}

		foreach (var (id, sound) in sounds) {
			if (sound.AutoRelease && Miniaudio.AtEnd(sound.Pointer) != 0)
				finishedSounds.Add(id);
		}

		foreach (var id in finishedSounds)
			UnloadSound(id);

		finishedSounds.Clear();
	}

	public void Dispose() {
		foreach (var sound in sounds.Values)
			Miniaudio.FreeSound(sound.Pointer);

		sounds.Clear();
		finishedSounds.Clear();
		Array.Clear(banks);
		Array.Fill(channels, -1);
		loadedBgmId = loadedBgmSound = bgmSound = fieldBgmId = fieldBgmSound = sndSound = -1;
		loadedBgmLoops = bgmLoops = fieldBgmLoops = sndUsesBgm = stopAfterFade = false;
		bgmVolume = fadeStep = fadeTarget = 0;
		fadeFrames = 0;
		BgmId = 0xFF;

		if (engine != null) {
			Miniaudio.FreeEngine(engine);
			engine = null;
		}
	}


	public void PauseFieldBgm(int id) {
		DiscardFieldBgm();

		if (id == 0xFF)
			return;

		fieldBgmId = id;
		fieldBgmSound = bgmSound;
		fieldBgmLoops = bgmLoops;
		Pause(fieldBgmSound);
		fadeFrames = 0;
	}

	public void ResumeFieldBgm(int id) {
		if (id != 0xFF) {
			if (fieldBgmSound != -1 && fieldBgmId == id) {
				ReleaseBgm();

				if (loadedBgmSound != fieldBgmSound)
					UnloadSound(loadedBgmSound);

				loadedBgmId = fieldBgmId;
				loadedBgmSound = bgmSound = fieldBgmSound;
				loadedBgmLoops = bgmLoops = fieldBgmLoops;
				BgmId = (byte)fieldBgmId;
				bgmVolume = 0;
				SetVolume(bgmSound, GetVolume(bgmVolume));
				Resume(bgmSound);
				BeginFade(127, 4, false);
			} else
				PlayBgm(id, 4);
		}

		DiscardFieldBgm();
	}

	public void DiscardFieldBgm() {
		if (fieldBgmSound != bgmSound && fieldBgmSound != loadedBgmSound)
			UnloadSound(fieldBgmSound);

		fieldBgmId = fieldBgmSound = -1;
	}

	public void PlaySound(ushort id) {
		var bank = GetSoundBank(id);

		if (bank == null)
			return;

		var start = (id & 0xFF) * 4;

		for (int i = 0; i < 4; i++) {
			var command = bank.Commands[start + i];

			if (command == 0)
				continue;

			var channel = (int)((command >> 8) & 0x1F) % channels.Length;
			var sample = (byte)command;
			ReleaseVoice(channels[channel]);
			channels[channel] = -1;

			if (sample == 0xFF)
				continue;

			var sound = bank.Voices[start + i];
			var looping = (command & 0x8000) != 0;
			SetFrequency(sound, command >> 16);
			Play(sound, looping);

			if (looping)
				channels[channel] = sound;
		}
	}

	public void StopLoopingSoundEffects() {
		foreach (var sound in channels)
			ReleaseVoice(sound);

		Array.Fill(channels, -1);
	}

	public void SetSoundVolume(ushort id, int volume) {
		var bank = GetSoundBank(id);

		if (bank == null)
			return;

		var start = (id & 0xFF) * 4;

		for (int i = 0; i < 4; i++) {
			var command = bank.Commands[start + i];
			var sample = (byte)command;

			if (command != 0 && sample != 0xFF)
				SetVolume(bank.Voices[start + i], GetVolume(volume));
		}
	}

	public void LoadSoundBank(int index, ReadOnlySpan<byte> bytes) {
		var previous = banks[index - 1];

		if (previous != null) {
			foreach (var sound in previous.Voices) {
				for (int i = 0; i < channels.Length; i++) {
					if (channels[i] == sound) {
						ReleaseVoice(sound);
						channels[i] = -1;
					}
				}

				if (IsPlaying(sound) && sounds.TryGetValue(sound, out var entry))
					entry.AutoRelease = true;
				else
					UnloadSound(sound);
			}
		}

		SoundBank bank = new();
		MemoryMarshal.Cast<byte, uint>(bytes[..384]).CopyTo(bank.Commands);
		var samples = MemoryMarshal.Cast<byte, BoF3.Audio.SoundSample>(bytes.Slice(384, 512));

		for (int i = 0; i < bank.Commands.Length; i++) {
			var command = bank.Commands[i];
			var sampleIndex = (byte)command;

			if (command == 0 || sampleIndex == 0xFF)
				continue;

			var sample = samples[sampleIndex];

			if (sample.Offset != 0)
				bank.Voices[i] = LoadSound(bytes.Slice((int)sample.Offset, (int)sample.Length));
		}

		LoadSoundBankProperties(bank, index);
		banks[index - 1] = bank;
	}

	public void StopAudio() {
		foreach (var sound in channels)
			ReleaseVoice(sound);

		if (!sndUsesBgm) {
			UnloadSound(sndSound);
			sndSound = -1;
		}

		Pause(bgmSound);
	}

	public void LoadBgmFile(int id) {
		var sound = LoadSound($"BGM/{id:D3}.DAT");
		var looping = sound != -1;

		if (!looping)
			sound = LoadSound($"BGM/{id:D3}N.DAT");

		if (sound == -1)
			return;

		if (loadedBgmSound != bgmSound && loadedBgmSound != fieldBgmSound)
			UnloadSound(loadedBgmSound);

		loadedBgmId = id;
		loadedBgmSound = sound;
		loadedBgmLoops = looping;
	}

	public void PlayBgm(int id, uint frames) {
		if (id == BgmId)
			return;

		BgmId = (byte)id;

		if (id != loadedBgmId)
			LoadBgmFile(id);

		if (id != loadedBgmId)
			return;

		ReleaseBgm();
		bgmSound = loadedBgmSound;
		bgmVolume = 0;
		SetVolume(bgmSound, GetVolume(bgmVolume));
		bgmLoops = loadedBgmLoops;
		Play(bgmSound, bgmLoops);
		BeginFade(127, frames, false);
	}

	public void PlaySndFile(string filename, bool useBgm) {
		sndUsesBgm = useBgm;
		var sound = LoadSound(filename);

		if (sound == -1)
			return;

		if (sndUsesBgm) {
			fadeFrames = 0;
			BgmId = 0xFF;

			ReleaseBgm();
			bgmSound = sound;
			bgmLoops = false;
		} else {
			UnloadSound(sndSound);
			sndSound = sound;
		}

		Play(sound);
	}

	public void PauseBgm()
		=> Pause(bgmSound);

	public void ResumeBgm()
		=> Resume(bgmSound);

	public void FadeInBgm(uint frames)
		=> BeginFade(127, frames, false);

	public void FadeOutBgm(uint frames)
		=> BeginFade(0, frames, false);

	public void FadeOutBgmAndStop(uint frames)
		=> BeginFade(0, frames, true);


	void ReleaseBgm() {
		if (bgmSound == loadedBgmSound || bgmSound == fieldBgmSound)
			Pause(bgmSound);
		else
			UnloadSound(bgmSound);

		bgmSound = -1;
	}


	void ReleaseVoice(int id) {
		if (sounds.TryGetValue(id, out var sound))
			Miniaudio.ReleaseSound(sound.Pointer);
	}

	void LoadSoundBankProperties(SoundBank bank, int index) {
		if (Hooks.Dat.LoadingDatFileId == -1)
			return;

		var filename = Path.GetFileNameWithoutExtension(BoF3.Dat.FileNames[Hooks.Dat.LoadingDatFileId].ToString());
		var filepath = $"NewData/Audio/Properties/{filename}_{index}.json";

		if (!File.Exists(filepath))
			return;

		var properties = JsonSerializer.Deserialize(File.ReadAllText(filepath), SoundBankPropertiesJsonContext.Default.SoundBankProperties)!;

		foreach (var (effect, voices) in properties.Effects) {
			for (int i = 0; i < voices.Length; i++) {
				var voice = voices[i];

				if (voice == null || !sounds.TryGetValue(bank.Voices[effect * 4 + i], out var sound))
					continue;

				var gain = Math.Max(voice.Left, voice.Right);
				var pan = gain == 0 ? 0 : (voice.Right - voice.Left) / (float)gain;
				sound.BaseGain = gain / 4096f;
				Miniaudio.SetPan(sound.Pointer, pan);
				Miniaudio.SetVolume(sound.Pointer, sound.BaseGain);

				if (voice.Adsr1.HasValue && voice.Adsr2.HasValue) {
					var err = Miniaudio.SetAdsr(sound.Pointer, voice.Adsr1.Value, voice.Adsr2.Value);

					if (err != 0)
						Console.WriteErrorLine($"Error initialising sound envelope: {err}");
				}

				if (voice.Reverb) {
					var err = Miniaudio.SetReverbSend(sound.Pointer, 1);

					if (err != 0)
						Console.WriteErrorLine($"Error initialising sound reverb: {err}");
				}
			}
		}
	}

	SoundBank? GetSoundBank(ushort id) {
		var index = ((id >> 8) & 0xF) - 1;

		return (uint)index < banks.Length ? banks[index] : null;
	}

	static float GetVolume(float volume)
		=> MathF.Pow(10, (Math.Clamp(volume, 0, 127) / 127 - 1) * 5);

	void BeginFade(float target, uint frames, bool stop) {
		fadeTarget = target;
		fadeFrames = frames;
		stopAfterFade = stop;

		if (frames != 0) {
			fadeStep = (target - bgmVolume) / frames;

			return;
		}

		bgmVolume = target;
		SetVolume(bgmSound, GetVolume(bgmVolume));

		if (stop) {
			Pause(bgmSound);
			BgmId = 0xFF;
		}
	}

	int LoadSoundFile(string filepath) {
		Miniaudio.Sound* sound;

		if (filepath.EndsWith(".ogg.xz", StringComparison.OrdinalIgnoreCase)) {
			if (!File.Exists(filepath))
				return -1;

			var data = File.ReadAllBytes(filepath);

			fixed (byte* ptr = data) {
				if (Miniaudio.LoadXzMemory(engine, ptr, (nuint)data.Length, out sound) != 0)
					return -1;
			}
		} else if (Miniaudio.LoadFile(engine, filepath, out sound) != 0)
			return -1;

		return AddSound(sound);
	}

	int AddSound(Miniaudio.Sound* sound) {
		var id = nextSoundId++;
		sounds.Add(id, new() { Pointer = sound });

		return id;
	}

	int StartOneShot(int id) {
		if (!StartSound(id, false)) {
			UnloadSound(id);

			return -1;
		}

		sounds[id].AutoRelease = true;

		return id;
	}

	int StartLooping(int id, float startTime, ulong loopStart, ulong loopEnd) {
		if (!StartSound(id, true, startTime, loopStart, loopEnd)) {
			UnloadSound(id);

			return -1;
		}

		return id;
	}

	bool StartSound(
		int id, bool loop, float startTime = 0, ulong loopStart = UInt64.MaxValue, ulong loopEnd = UInt64.MaxValue
	) {
		if (!sounds.TryGetValue(id, out var entry))
			return false;

		var sound = entry.Pointer;
		Miniaudio.Stop(sound);

		if (loop && !SetupSoundLoop(sound, loopStart, loopEnd))
			return false;

		Miniaudio.KeyOn(sound);
		Miniaudio.SetLooping(sound, loop ? 1u : 0u);
		var frame = startTime > 0 ? (ulong)(startTime * Miniaudio.GetSampleRate(sound)) : 0;

		return Miniaudio.Seek(sound, frame) == 0 && Miniaudio.Start(sound) == 0;
	}

	static bool SetupSoundLoop(Miniaudio.Sound* sound, ulong loopStart, ulong loopEnd) {
		Miniaudio.GetLoopPoints(sound, out var tagStart, out var tagEnd);

		if (loopStart == UInt64.MaxValue)
			loopStart = tagStart == UInt64.MaxValue ? 0 : tagStart;

		if (loopEnd == UInt64.MaxValue)
			loopEnd = tagEnd;

		return loopStart < loopEnd && Miniaudio.SetLoopPoints(sound, loopStart, loopEnd) == 0;
	}
}