using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BoF3Ext;


partial class TextManager : Singleton<TextManager> {
	public enum GuiTextType : ushort {
		InventoryCategory,
		SkillCategory,
		InventorySkillSort,
		SkillNoteSort,
		MenuTab,
		ConfigCategory,
		ConfigValue,
		ConfigAction,
		StatusLabel,
		BattleInventoryCategory,
		SkillNotes,
		Stat,
		ShortStat,
		BattleCommand,
		BattleAction,
		Formation,
		EquipmentCategory,
		BattleSkillCategory,
		Master,
		Fishing,
		Shisu,
		Genes,
		Identify,
		Compass
	}

	public enum InventoryCategoryTextIndex : ushort {
		Item,
		Weapon,
		Armour,
		Accessory,
		KeyItem
	}

	public enum SkillCategoryTextIndex : ushort {
		Heal,
		Assist,
		Attack,
		Skill
	}

	public enum InventorySkillSortTextIndex : ushort {
		Title,
		Manual,
		NormalItem,
		CombatItem,
		Power,
		Defence,
		Kind,
		HighAp,
		LowAp,
		NormalAbility,
		CombatAbility
	}

	public enum SkillNoteSortTextIndex : ushort {
		Title,
		Look,
		HighAp,
		LowAp
	}

	public enum MenuTabTextIndex : ushort {
		Use,
		Sort,
		Drop,
		Equip,
		Optimise,
		Ability,
		Buy,
		Sell,
		Change,
		Read,
		KeyItem,
		Quit,
		Formation,
		Button,
		Initialise,
		Note,
		Fast,
		Pool,
		Ally,
		Gene,
		Kind,
		Look,
		End
	}

	public enum ConfigCategoryTextIndex : ushort {
		MessageSpeed,
		WindowColour,
		Background,
		Sound,
		Autorun,
		Controller
	}

	public enum ConfigValueTextIndex : ushort {
		Fast,
		Medium,
		Slow,
		WindowColour1,
		WindowColour2,
		WindowColour3,
		WindowColour4,
		Background1,
		Background2,
		Background3,
		Background4,
		Stereo,
		Mono,
		Off,
		On
	}

	public enum ConfigActionTextIndex : ushort {
		Speak,
		Move,
		Action,
		Menu,
		View,
		Change
	}

	public enum StatusLabelTextIndex : ushort {
		Equipment,
		Experience,
		NextLevel
	}

	public enum BattleInventoryCategoryTextIndex : ushort {
		Item,
		Weapon,
		Armour,
		Accessory,
		KeyItem
	}

	public enum SkillNotesTextIndex : ushort {
		Title,
		Skill,
		Ink
	}

	public enum StatTextIndex : ushort {
		Power,
		Defence,
		Intelligence,
		Agility
	}

	public enum ShortStatTextIndex : ushort {
		Power,
		Defence,
		Intelligence,
		Agility
	}

	public enum BattleCommandTextIndex : ushort {
		Attack,
		Ability,
		Use,
		Examine,
		Defend,
		Charge,
		Escape
	}

	public enum BattleActionTextIndex : ushort {
		Attack,
		DoubleDagger,
		Examine,
		Mn,
		Defend,
		Charge,
		Reprisal,
		Critical,
		LuckyStrike,
		InstantKill,
		Escape,
		Counter
	}

	public enum FormationTextIndex : ushort {
		Normal1,
		Normal2,
		Attack1,
		Defence1,
		Normal3,
		Attack2,
		Defence2,
		Chain,
		Magic,
		Refuge
	}

	public enum EquipmentCategoryTextIndex : ushort {
		Item,
		Weapon,
		Armour,
		Accessory,
		KeyItem
	}

	public enum BattleSkillCategoryTextIndex : ushort {
		Heal,
		Assist,
		Attack,
		Skill
	}

	public enum MasterTextIndex : ushort {
		Title
	}

	public enum FishingTextIndex : ushort {
		Rod,
		Lure,
		Equip,
		Guide
	}

	public enum ShisuTextIndex : ushort {
		Title
	}

	public enum GenesTextIndex : ushort {
		Title,
		TitleData,
		TitleBest,
		TabData,
		TabPick,
		TabBest,
		Ap,
		ApFormat
	}

	public enum IdentifyTextIndex : ushort {
		Weakness,
		Experience,
		Item,
		Point,
		Get,
		Zenny
	}

	public enum CompassTextIndex : ushort {
		Enter,
		Guide,
		Camp
	}

	public record class TextEntry(BoF3.GameString GameString, int Length, int ByteCount);


	enum TextType : byte {
		General,
		Dialogue,
		Enemy,
		Item,
		Skill,
		Location,
		Gui
	}

	record struct LanguageInfo(string Name, string Code, string? Base = null);

	[JsonSourceGenerationOptions(
		PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
		ReadCommentHandling = JsonCommentHandling.Skip
	)]
	[JsonSerializable(typeof(LanguageInfo))]
	partial class LanguageInfoJsonContext : JsonSerializerContext;


	public int CompassTextMaxLength => compassTextMaxLength;


	readonly Dictionary<ulong, TextEntry> texts = [];

	int compassTextMaxLength;


	public static ushort EncodeCharacter(char c)
		=> (ushort)(((c | 0x8000) >> 8) | ((c & 0xFF) << 8));


	public void Initialise() {
		texts.Clear();

		List<(string Dir, LanguageInfo Info)> languages = [];
		GetLanguageHeirarchy(ConfigManager.Instance.Language, languages);
		languages.Reverse();

		OrderedDictionary<ulong, ulong> mappedTexts = [];

		foreach (var (dir, _) in languages) {
			foreach (var file in Directory.EnumerateFiles(Path.Combine(dir, "Text"), "*.txt", SearchOption.AllDirectories)) {
				var lines = File.ReadAllLines(file);

				foreach (ReadOnlySpan<char> line in lines) {
					if (line.IsWhiteSpace())
						continue;

					var key = line[..line.IndexOf('=')];
					var val = line[(key.Length + 1)..];

					var id = ParseTextKey(key);

					if (val.Length > 0 && val[0] == '@') {
						mappedTexts[id] = ParseTextKey(val[1..]);

						texts.Remove(id);
					} else {
						texts[id] = EncodeText(val.ToString());

						mappedTexts.Remove(id);
					}
				}
			}
		}

		while (mappedTexts.Count > 0) {
			var prevCount = mappedTexts.Count;

			for (int i = mappedTexts.Count - 1; i >= 0; i--) {
				var (key, val) = mappedTexts.GetAt(i);

				if (texts.TryGetValue(val, out TextEntry? value)) {
					texts[key] = value;

					mappedTexts.Remove(key);
				}
			}

			if (mappedTexts.Count == prevCount) {
				var first = mappedTexts.GetAt(0);
				throw new Exception($"Unresolved text reference `{FormatTextKey(first.Key)}=@{FormatTextKey(first.Value)}`");
			}
		}

		compassTextMaxLength = 0;

		for (uint i = 0; i < 3; i++) {
			if (TryGetGuiText(GuiTextType.Compass, i, out var text))
				compassTextMaxLength = Math.Max(compassTextMaxLength, text.Length);
		}
	}


	public bool TryGetGeneralText(uint datId, uint index, out TextEntry text)
		=> TryGetReplacementText(TextType.General, datId, index, out text);

	public bool TryGetDialogue(uint area, uint index, out TextEntry text)
		=> TryGetReplacementText(TextType.Dialogue, area, index, out text);

	public bool TryGetEnemyName(uint area, uint index, out TextEntry name)
		=> TryGetReplacementText(TextType.Enemy, area, index, out name);

	public bool TryGetLocationName(uint area, uint index, out TextEntry name)
		=> TryGetReplacementText(TextType.Location, area, index, out name);

	public bool TryGetItemName(BoF3.Item.ItemType type, uint index, out TextEntry name)
		=> TryGetReplacementText(TextType.Item, (uint)type, index, out name);

	public bool TryGetSkillName(uint index, out TextEntry name)
		=> TryGetReplacementText(TextType.Skill, 0, index, out name);

	public bool TryGetGuiText(GuiTextType type, uint index, out TextEntry text)
		=> TryGetReplacementText(TextType.Gui, (uint)type, index, out text);

	public bool TryGetGuiText<T>(GuiTextType type, T index, out TextEntry text) where T : unmanaged, Enum
		=> TryGetReplacementText(TextType.Gui, (uint)type, Unsafe.BitCast<T, ushort>(index), out text);


	bool TryGetReplacementText(TextType type, uint id1, uint id2, out TextEntry text) {
		var key = ((ulong)type << 32) | ((ulong)id1 << 16) | id2;

		if (!texts.TryGetValue(key, out var value)) {
			text = new(default, 0, 0);

			return false;
		}

		text = value;

		return true;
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

	static ulong ParseTextKey(ReadOnlySpan<char> key) {
		var typeId = key[..3];
		var id1 = key[4..];
		id1 = id1[..id1.IndexOf(';')];
		var id2 = key[(4 + id1.Length + 1)..];

		var type = typeId switch {
			"GEN" => TextType.General,
			"DLG" => TextType.Dialogue,
			"ENM" => TextType.Enemy,
			"ITM" => TextType.Item,
			"SKL" => TextType.Skill,
			"LOC" => TextType.Location,
			"GUI" => TextType.Gui,
			_ => throw new Exception($"Unknown text type `{typeId}`")
		};

		return ((ulong)type << 32) | ((ulong)UInt16.Parse(id1) << 16) | UInt16.Parse(id2);
	}

	static string FormatTextKey(ulong key) {
		var type = (TextType)(key >> 32) switch {
			TextType.General => "GEN",
			TextType.Dialogue => "DLG",
			TextType.Enemy => "ENM",
			TextType.Item => "ITM",
			TextType.Skill => "SKL",
			TextType.Location => "LOC",
			TextType.Gui => "GUI",
			_ => throw new Exception($"Unknown text type `{key >> 32}`")
		};

		return $"{type};{(ushort)(key >> 16)};{(ushort)key}";
	}
}