using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BoF3Ext;


partial class TextManager : Singleton<TextManager> {
	public record class TextEntry(BoF3.GameString GameString, int Length, int ByteCount);

	record struct LanguageInfo(string Name, string Code, string? Base = null);

	[JsonSourceGenerationOptions(
		PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
		ReadCommentHandling = JsonCommentHandling.Skip
	)]
	[JsonSerializable(typeof(LanguageInfo))]
	partial class LanguageInfoJsonContext : JsonSerializerContext;


	public int CompassTextMaxLength => compassTextMaxLength;


	readonly List<(string Dir, LanguageInfo Info)> languages = [];

	readonly Dictionary<uint, TextEntry[]> generalTexts = [];
	readonly Dictionary<uint, TextEntry[]> dialogue = [];
	readonly Dictionary<uint, TextEntry[]> enemyNames = [];
	readonly Dictionary<string, TextEntry> enemyNameMap = [];
	readonly Dictionary<uint, TextEntry> locations = [];

	TextEntry[] itemNames = [];
	TextEntry[] weaponNames = [];
	TextEntry[] armourNames = [];
	TextEntry[] accessoryNames = [];
	TextEntry[] skillNames = [];
	TextEntry[] menuTabTexts = [];
	TextEntry[] categoryTexts = [];
	TextEntry[] configTexts = [];
	TextEntry[] battleCommands = [];
	TextEntry[] battleActions = [];
	TextEntry[] statNames = [];
	TextEntry[] shortStatNames = [];
	TextEntry[] skillNoteTexts = [];
	TextEntry[] formationNames = [];
	TextEntry[] statusTexts = [];
	TextEntry[] inventorySortTexts = [];
	TextEntry[] compassTexts = [];
	TextEntry? masterText;

	int compassTextMaxLength;


	public static ushort EncodeCharacter(char c)
		=> (ushort)(((c | 0x8000) >> 8) | ((c & 0xFF) << 8));


	public void Initialise() {
		languages.Clear();
		generalTexts.Clear();
		dialogue.Clear();
		enemyNames.Clear();
		enemyNameMap.Clear();
		locations.Clear();

		GetLanguageHeirarchy(ConfigManager.Instance.Language, languages);

		{
			var lines = File.ReadAllLines(GetFilepath("text_enemynames_map.txt"));

			foreach (var line in lines) {
				var oldNameEnd = line.IndexOf('=');
				var oldName = line[..oldNameEnd];
				var newName = line[(oldNameEnd + 1)..];

				enemyNameMap[oldName] = EncodeText(newName);
			}
		}

		{
			var lines = File.ReadAllLines(GetFilepath("text_locationnames.txt"));

			foreach (var line in lines) {
				var idEnd = line.IndexOf('=');
				var id = line[..idEnd];
				var name = line[(idEnd + 1)..];

				locations[UInt32.Parse(id)] = EncodeText(name);
			}
		}

		itemNames = [.. File.ReadAllLines(GetFilepath("text_itemnames.txt")).Select(EncodeText)];
		weaponNames = [.. File.ReadAllLines(GetFilepath("text_weaponnames.txt")).Select(EncodeText)];
		armourNames = [.. File.ReadAllLines(GetFilepath("text_armornames.txt")).Select(EncodeText)];
		accessoryNames = [.. File.ReadAllLines(GetFilepath("text_accessorynames.txt")).Select(EncodeText)];
		skillNames = [.. File.ReadAllLines(GetFilepath("text_skillnames.txt")).Select(EncodeText)];
		menuTabTexts = [.. File.ReadAllLines(GetFilepath("text_menutabs.txt")).Select(EncodeText)];
		categoryTexts = [.. File.ReadAllLines(GetFilepath("text_categories.txt")).Select(EncodeText)];
		configTexts = [.. File.ReadAllLines(GetFilepath("text_config.txt")).Select(EncodeText)];
		battleCommands = [.. File.ReadAllLines(GetFilepath("text_battlecommands.txt")).Select(EncodeText)];
		battleActions = [.. File.ReadAllLines(GetFilepath("text_battleactions.txt")).Select(EncodeText)];
		statNames = [.. File.ReadAllLines(GetFilepath("text_stats.txt")).Select(EncodeText)];
		shortStatNames = [.. File.ReadAllLines(GetFilepath("text_shortstats.txt")).Select(EncodeText)];
		skillNoteTexts = [.. File.ReadAllLines(GetFilepath("text_skillnotes.txt")).Select(EncodeText)];
		formationNames = [.. File.ReadAllLines(GetFilepath("text_formationnames.txt")).Select(EncodeText)];
		statusTexts = [.. File.ReadAllLines(GetFilepath("text_status.txt")).Select(EncodeText)];
		inventorySortTexts = [.. File.ReadAllLines(GetFilepath("text_inventorysort.txt")).Select(EncodeText)];
		compassTexts = [.. File.ReadAllLines(GetFilepath("text_compass.txt")).Select(EncodeText)];

		compassTextMaxLength = Math.Max(compassTexts[0].Length, compassTexts[1].Length);
		compassTextMaxLength = Math.Max(compassTexts[2].Length, compassTextMaxLength);

		masterText = EncodeText(File.ReadAllLines(GetFilepath("text_master.txt"))[0]);
	}


	public bool TryGetGeneralText(uint datId, uint index, out TextEntry text)
		=> TryGetReplacementText(
			generalTexts, datId, index, GeneralTextKeyFunc, GeneralTextIndexFunc, GeneralTextFilepathFunc, out text
		);

	public bool TryGetDialogue(uint area, uint index, out TextEntry text)
		=> TryGetReplacementText(dialogue, area, index, SimpleKeyFunc, SimpleIndexFunc, DialogueFilepathFunc, out text);

	public bool TryGetEnemyName(uint area, uint index, out TextEntry name)
		=> TryGetReplacementText(
			enemyNames, area, index, SimpleKeyFunc, SimpleIndexFunc, EnemyNameFilepathFunc, out name, enemyNameMap
		);

	public bool TryGetLocationName(uint id, [NotNullWhen(true)] out TextEntry? name)
		=> locations.TryGetValue(id, out name);

	public bool TryGetItemName(uint index, out TextEntry name)
		=> TryGetSimpleReplacementText(itemNames, index, out name);

	public bool TryGetWeaponName(uint index, out TextEntry name)
		=> TryGetSimpleReplacementText(weaponNames, index, out name);

	public bool TryGetArmourName(uint index, out TextEntry name)
		=> TryGetSimpleReplacementText(armourNames, index, out name);

	public bool TryGetAccessoryName(uint index, out TextEntry name)
		=> TryGetSimpleReplacementText(accessoryNames, index, out name);

	public bool TryGetSkillName(uint index, out TextEntry name)
		=> TryGetSimpleReplacementText(skillNames, index, out name);

	public bool TryGetMenuTabText(uint index, out TextEntry text)
		=> TryGetSimpleReplacementText(menuTabTexts, index, out text);

	public bool TryGetCategoryText(uint index, out TextEntry text)
		=> TryGetSimpleReplacementText(categoryTexts, index, out text);

	public bool TryGetConfigText(uint index, out TextEntry text)
		=> TryGetSimpleReplacementText(configTexts, index, out text);

	public bool TryGetBattleCommandText(uint index, out TextEntry text)
		=> TryGetSimpleReplacementText(battleCommands, index, out text);

	public bool TryGetBattleActionText(uint index, out TextEntry text)
		=> TryGetSimpleReplacementText(battleActions, index, out text);

	public bool TryGetStatName(BoF3.World.StatId id, out TextEntry text)
		=> TryGetSimpleReplacementText(statNames, (uint)id, out text);

	public bool TryGetShortStatName(BoF3.World.StatId id, out TextEntry text)
		=> TryGetSimpleReplacementText(shortStatNames, (uint)id, out text);

	public bool TryGetSkillNoteText(uint id, out TextEntry text)
		=> TryGetSimpleReplacementText(skillNoteTexts, id, out text);

	public bool TryGetFormationName(uint id, out TextEntry text)
		=> TryGetSimpleReplacementText(formationNames, id, out text);

	public bool TryGetStatusText(uint id, out TextEntry text)
		=> TryGetSimpleReplacementText(statusTexts, id, out text);

	public bool TryGetInventorySortText(uint id, out TextEntry text)
		=> TryGetSimpleReplacementText(inventorySortTexts, id, out text);

	public bool TryGetCompassText(uint id, out TextEntry text)
		=> TryGetSimpleReplacementText(compassTexts, id, out text);

	public bool TryGetMasterText(out TextEntry text) {
		if (masterText != null) {
			text = masterText;

			return true;
		}

		text = new(default, 0, 0);

		return false;
	}


	bool TryGetReplacementText(
		Dictionary<uint, TextEntry[]> map,
		uint arg1,
		uint arg2,
		Func<uint, uint, uint> keyFunc,
		Func<uint, uint, uint> indexFunc,
		Func<uint, uint, string> filepathFunc,
		out TextEntry text,
		Dictionary<string, TextEntry>? replacementMap = null
	) {
		var key = keyFunc(arg1, arg2);
		var index = indexFunc(arg1, arg2);

		if (!map.TryGetValue(key, out var texts)) {
			var filepath = GetFilepath(filepathFunc(arg1, arg2));

			var lines = File.ReadAllLines(filepath);
			texts = new TextEntry[lines.Length];

			for (int i = 0; i < lines.Length; i++) {
				var line = lines[i];

				texts[i] = replacementMap != null && replacementMap.TryGetValue(line, out var replacement)
					? replacement
					: EncodeText(line);
			}

			map[key] = texts;
		}

		if (index >= texts.Length) {
			text = new(default, 0, 0);

			return false;
		}

		text = texts[index];

		return true;
	}

	string GetFilepath(string filename) {
		foreach (var (dir, _) in languages) {
			var filepath = $"{dir}/Text/{filename}";

			if (File.Exists(filepath))
				return filepath;
		}

		throw new Exception($"Unable to find 'Text/{filename}'");
	}

	void GetLanguageHeirarchy(string code, List<(string Dir, LanguageInfo Info)> res) {
		var lang = FindLanguage(code);

		if (lang == null)
			return;

		if (res.FindIndex(x => x.Info.Code == code) != -1)
			throw new Exception("Circular dependency in selected language found!");

		res.Add(lang.Value);

		if (!String.IsNullOrEmpty(lang.Value.Info.Base))
			GetLanguageHeirarchy(lang.Value.Info.Base, res);
	}


	static (string Dir, LanguageInfo Info)? FindLanguage(string code) {
		var langs = Directory.EnumerateFiles("NewData/Languages/", "language.json", SearchOption.AllDirectories);

		foreach (var lang in langs) {
			var info = JsonSerializer.Deserialize(File.ReadAllText(lang), LanguageInfoJsonContext.Default.LanguageInfo);

			if (info.Code == code)
				return (Path.GetDirectoryName(lang)!, info);
		}

		return null;
	}

	static unsafe TextEntry EncodeText(string text) {
		var textSpan = text.AsSpan();

		MemoryStream stream = new();

		for (int i = 0; i < text.Length;) {
			var c = textSpan[i++];

			if (c == '{') {
				c = textSpan[i++];

				if (c == '{') {
					var tag = textSpan.Slice(i, 5);
					i += 5;

					switch (tag) {
						case "NLINE":
							stream.WriteByte(0x01);
							break;

						case "NPAGE":
							stream.WriteByte(0x02);
							break;

						case "CHRTR":
							stream.WriteByte(0x03);
							break;

						case "COLRS":
							stream.WriteByte(0x05);
							i++;    // ','
							stream.WriteByte((byte)(textSpan[i++] - '0'));
							break;

						case "COLRE":
							stream.WriteByte(0x06);
							break;

						case "PRMTR": {
							stream.WriteByte(0x07);
							i++;    // ','

							var val = (byte)GetTagIntValue(textSpan[i..], out var length);
							i += length;

							stream.WriteByte(val);
							break;
						}

						case "SOUND": {
							stream.WriteByte(0x0A);
							i++;    // ','

							var val = Byte.Parse(textSpan.Slice(i, 2), System.Globalization.NumberStyles.HexNumber);
							i += 2;

							stream.WriteByte(val);
							break;
						}

						case "PAUSE":
							stream.WriteByte(0x0B);
							break;

						case "TXTBX": {
							stream.WriteByte(0x0C);
							i++;    // ','

							var val = Byte.Parse(textSpan.Slice(i, 2), System.Globalization.NumberStyles.HexNumber);
							i += 2;

							stream.WriteByte(val);
							break;
						}

						case "EFCTS":
							stream.WriteByte(0x0D);
							break;

						case "EFCTE":
							stream.WriteByte(0x0E);
							break;

						case "EFCTX": {
							stream.WriteByte(0x0F);
							i++;    // ','

							var val = Byte.Parse(textSpan.Slice(i, 2), System.Globalization.NumberStyles.HexNumber);
							i += 2;

							stream.WriteByte(val);
							break;
						}

						case "INSTS":
							stream.WriteByte(0x10);
							break;

						case "INSTE":
							stream.WriteByte(0x11);
							break;

						case "CHOIC": {
							stream.WriteByte(0x14);
							i++;    // ','

							// Id
							var val = (byte)GetTagIntValue(textSpan[i..], out var length);
							i += length;
							i += 1; // ','

							stream.WriteByte(val);

							// Type | Count start
							stream.WriteByte(0x0C);

							val = (byte)GetTagIntValue(textSpan[i..], out length);
							i += length;
							i += 1; // ','

							// Read choices
							List<string> choices = [];

							while (textSpan[i] != '}') {
								var choice = GetTagStringValue(textSpan[i..]);
								i += choice.Length;

								if (textSpan[i] == ',')
									i++;

								choices.Add(new(choice));
							}

							// Type | Count write
							stream.WriteByte((byte)((val << 4) | choices.Count));

							// Choices
							for (int j = 0; j < choices.Count; j++) {
								var choice = choices[j];

								foreach (var _c in choice) {
									if (_c > 0x7F)
										WriteUnicodeCharacter(stream, _c);
									else
										stream.WriteByte((byte)_c);
								}

								if (j < choices.Count - 1)
									stream.WriteByte(0x00);
							}

							break;
						}

						case "DURTN": {
							stream.WriteByte(0x16);
							i++;    // ','

							var val = (byte)GetTagIntValue(textSpan[i..], out var length);
							i += length;

							stream.WriteByte(val);
							break;
						}

						default:
							if (tag.StartsWith("SYM")) {
								var val = Byte.Parse(tag[3..], System.Globalization.NumberStyles.HexNumber);

								stream.WriteByte((byte)(val - 0x64));
							} else
								throw new InvalidDataException($"Unknown tag '{tag}'");

							break;
					}

					i += 2; // "}}"
				} else {
					if (c > 0x7F)
						WriteUnicodeCharacter(stream, c);
					else
						stream.WriteByte((byte)c);
				}
			} else {
				if (c > 0x7F)
					WriteUnicodeCharacter(stream, c);
				else
					stream.WriteByte((byte)c);
			}
		}

		var data = stream.ToArray();

		var pointer = (byte*)NativeMemory.Alloc((nuint)data.Length + 1);
		data.CopyTo(new Span<byte>(pointer, data.Length));
		pointer[data.Length] = 0;

		return new(new(pointer), text.Length, data.Length);
	}

	static void WriteUnicodeCharacter(MemoryStream stream, char c) {
		stream.WriteByte((byte)((c >> 8) | 0x80));
		stream.WriteByte((byte)(c & 0xFF));
	}

	static int GetTagIntValue(ReadOnlySpan<char> text, out int length) {
		length = 0;

		while (text[length] != '}' && text[length] != ',')
			length++;

		return Int32.Parse(text[..length]);
	}

	static ReadOnlySpan<char> GetTagStringValue(ReadOnlySpan<char> text) {
		var length = 0;

		while (text[length] != '}' && text[length] != ',')
			length++;

		return text[..length];
	}

	static uint SimpleKeyFunc(uint arg1, uint _)
		=> arg1;

	static uint SimpleIndexFunc(uint _, uint arg2)
		=> arg2;

	static uint GeneralTextKeyFunc(uint arg1, uint arg2)
		=> (arg1 << 16) | (arg2 >> 14);

	static uint GeneralTextIndexFunc(uint _, uint arg2)
		=> arg2 & 0x3FFF;

	static string GeneralTextFilepathFunc(uint arg1, uint arg2) {
		var datName = BoF3.Dat.FileNames[(int)arg1].ToString();
		datName = datName[..^4];

		return $"text_general_{datName}_{arg2 >> 14}.txt";
	}

	static string DialogueFilepathFunc(uint arg1, uint _)
		=> $"text_dialogue_area{arg1:D3}.txt";

	static string EnemyNameFilepathFunc(uint arg1, uint _)
		=> $"text_enemynames_area{arg1:D3}.txt";

	static bool TryGetSimpleReplacementText(TextEntry[] array, uint index, out TextEntry text) {
		if (index < array.Length) {
			text = array[index];

			return true;
		}

		text = new(default, 0, 0);

		return false;
	}
}