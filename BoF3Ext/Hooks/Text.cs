using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoF3Ext.Hooks;


static class Text {
	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void LoadTextParameter_BattleActionHook(byte index, bool isCharacterName) {
		if (!TextManager.Instance.TryGetBattleActionText(index, out var text)) {
			BoF3.Text.OriginalLoadTextParameter_BattleAction(index, isCharacterName);

			return;
		}

		Span<byte> buffer = BoF3.Text.TextParameterBuffers[15];
		ReadOnlySpan<byte> source = new(text.GameString.Pointer, text.ByteCount + 1);

		source.CopyTo(buffer);

		BoF3.Gui.BattleTextPanelDatas[0].IsCharacterName = isCharacterName;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void LoadTextParameter_EnemyNameHook(byte index) {
		var id = BoF3.Battle.EnemyBattleDatas[index - 3].EnemyId;

		TextManager.Instance.TryGetEnemyName(BoF3.World.CurrentAreaId, id, out var name);

		Span<byte> buffer = BoF3.Text.TextParameterBuffers[0];
		Span<byte> nameSpan = new(name.GameString.Pointer, name.ByteCount + 1);

		nameSpan.CopyTo(buffer);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe BoF3.GameString GetTextHook(ushort index) {
		var textMgr = TextManager.Instance;

		if (textMgr.TryGetGeneralText((uint)Hooks.Dat.LastLoadedDatFileId, index, out var text))
			return text.GameString;

		Console.WriteLine($"Untranslated general text: file '{Hooks.Dat.LastLoadedDatFileId}', index {index & 0x3FFF}");

		return BoF3.Text.OriginalGetText(index);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void LoadDialogueHook(ushort index) {
		var textMgr = TextManager.Instance;
		 
		var areaId = BoF3.World.CurrentAreaId;

		if (textMgr.TryGetDialogue(areaId, index, out var text)) {
			BoF3.Text.DialoguePage = text.GameString;
			BoF3.Text.DialogueCursor = text.GameString;

			BoF3.Text.InitialiseDialogue();

			BoF3.Text.DialogueIndex = index;
		} else
			BoF3.Text.OriginalLoadDialogue(index);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void RestartDialogueHook() {
		BoF3.Text.OriginalRestartDialogue();

		if (TextManager.Instance.TryGetDialogue(BoF3.World.CurrentAreaId, BoF3.Text.DialogueIndex, out var text)) {
			BoF3.Text.DialoguePage = text.GameString;
			BoF3.Text.DialogueCursor = text.GameString;
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void LoadItemNameHook(byte index, byte type) {
		var textMgr = TextManager.Instance;

		TextManager.TextEntry? name = null;

		switch (type) {
			case 0: {
				textMgr.TryGetItemName(index, out name);
				break;
			}

			case 1: {
				textMgr.TryGetWeaponName(index, out name);
				break;
			}

			case 2: {
				textMgr.TryGetArmourName(index, out name);
				break;
			}

			case 3: {
				textMgr.TryGetAccessoryName(index, out name);
				break;
			}

			case 4: {
				textMgr.TryGetKeyItemName(index, out name);
				break;
			}
		}

		if (name != null) {
			Span<byte> buffer = BoF3.Text.TextParameterBuffers[0];
			Span<byte> nameSpan = new(name.GameString.Pointer, name.ByteCount + 1);

			nameSpan.CopyTo(buffer);
		}
		else
			BoF3.Text.OriginalLoadItemName(index, type);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe byte GetStringLengthHook(BoF3.GameString text) {
		if (Unsafe.ReadUnaligned<uint>(text.Pointer) == 0x600DBEEFu)
			text = new((byte*)Unsafe.ReadUnaligned<nuint>(text.Pointer + 4));

		return BoF3.Text.OriginalGetStringLength(text);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe BoF3.GameString GetItemNameHook(byte type, byte index) {
		var textMgr = TextManager.Instance;

		switch (type) {
			case 0: {
				if (textMgr.TryGetItemName(index, out var name))
					return name.GameString;

				break;
			}

			case 1: {
				if (textMgr.TryGetWeaponName(index, out var name))
					return name.GameString;

				break;
			}

			case 2: {
				if (textMgr.TryGetArmourName(index, out var name))
					return name.GameString;

				break;
			}

			case 3: {
				if (textMgr.TryGetAccessoryName(index, out var name))
					return name.GameString;

				break;
			}

			case 4: {
				if (textMgr.TryGetKeyItemName(index, out var name))
					return name.GameString;

				break;
			}
		}

		return BoF3.Text.OriginalGetItemName(type, index);
	}


	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void LoadTextParameterHook(byte index, byte length, BoF3.GameString text) {
		var skills = BoF3.Skill.SkillDatas;
		var start = (nuint)Unsafe.AsPointer(ref skills[0]);
		var end = (nuint)Unsafe.AsPointer(ref skills[^1]);
		var address = (nuint)text.Pointer;

		if (address >= start && address <= end) {
			var id = (uint)((address - start) / (nuint)Unsafe.SizeOf<BoF3.Skill.SkillData>());

			if (TextManager.Instance.TryGetSkillName(id, out var name)) {
				text = name.GameString;
				length = (byte)name.ByteCount;
			}
		}

		BoF3.Text.OriginalLoadTextParameter(index, length, text);
	}


	public static unsafe void Enable() {
		BoF3.Text.HookLoadTextParameter_BattleAction(&LoadTextParameter_BattleActionHook);
		BoF3.Text.HookLoadTextParameter_EnemyName(&LoadTextParameter_EnemyNameHook);
		BoF3.Text.HookGetText(&GetTextHook);
		BoF3.Text.HookRestartDialogue(&RestartDialogueHook);
		BoF3.Text.HookLoadDialogue(&LoadDialogueHook);
		BoF3.Text.HookLoadItemName(&LoadItemNameHook);
		BoF3.Text.HookGetStringLength(&GetStringLengthHook);
		BoF3.Text.HookGetItemName(&GetItemNameHook);
		BoF3.Text.HookLoadTextParameter(&LoadTextParameterHook);
	}
}
