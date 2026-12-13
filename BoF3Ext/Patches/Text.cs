using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

using unsafe GetWhelpBreathSkillNameFixSig = delegate* unmanaged[Cdecl]<nint, BoF3.GameString, nuint, nint>;
using unsafe GetBattleLearnedSkillNameFixSig = delegate* unmanaged[Cdecl]<void>;
using unsafe LoadFishingFishNameSig = delegate* unmanaged[Cdecl]<byte, void>;
using unsafe PrintLevelUpSkillNameFixSig = delegate* unmanaged[Cdecl]<nint, nint, BoF3.GameString, int>;


namespace BoF3Ext.Patches;


static class Text {
	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void GetBattleLearnedSkillNameFix() {
		var enemyId = BoF3.Battle.CurrentAttackerIndex - 3;
		var id = BoF3.Battle.EnemyBattleDatas[enemyId].SkillId;

		TextManager.Instance.TryGetSkillName(id, out var name);

		Span<byte> buffer = BoF3.Text.TextParameterBuffers[1];
		Span<byte> nameSpan = new(name.GameString.Pointer, name.ByteCount + 1);

		nameSpan.CopyTo(buffer);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe nint GetWhelpBreathSkillNameFix(nint buffer, BoF3.GameString name, nuint _) {
		TextManager.Instance.TryGetSkillName(120, out var newName);

		Span<byte> bufferSpan = new((void*)buffer, 32);
		Span<byte> nameSpan = new(newName.GameString.Pointer, newName.ByteCount + 1);

		nameSpan.CopyTo(bufferSpan);

		return buffer;
	}


	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe int PrintLevelUpSkillNameFix(nint buffer, nint format, BoF3.GameString name) {
		var id = (uint)name.Pointer - (uint)Unsafe.AsPointer(ref BoF3.Skill.SkillDatas[0]);
		id /= (uint)Unsafe.SizeOf<BoF3.Skill.SkillData>();

		TextManager.Instance.TryGetSkillName(id, out var newName);

		Span<byte> bufferSpan = new((void*)buffer, 32);
		Span<byte> nameSpan = new(newName.GameString.Pointer, newName.ByteCount + 1);

		nameSpan.CopyTo(bufferSpan);

		return nameSpan.Length;
	}


	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void LoadFishName(byte id) {
		var name = BoF3.Text.GetItemName((byte)BoF3.Item.ItemType.Item, (byte)(id + 56));

		ref var buffer = ref BoF3.Text.TextBuffer;

		Unsafe.WriteUnaligned(ref buffer, 0x600DBEEFu);
		Unsafe.WriteUnaligned(ref Unsafe.Add(ref buffer, 4), name);
	}


	public static unsafe void Apply() {
		ProtectedMemory.WriteCall(0x42FED7, (GetBattleLearnedSkillNameFixSig)(&GetBattleLearnedSkillNameFix), 73);
		ProtectedMemory.WriteCall(0x438CE6, (GetWhelpBreathSkillNameFixSig)(&GetWhelpBreathSkillNameFix));
		ProtectedMemory.WriteCall(0x598246, (PrintLevelUpSkillNameFixSig)(&PrintLevelUpSkillNameFix));
		ProtectedMemory.WriteCall(0x5982A9, (PrintLevelUpSkillNameFixSig)(&PrintLevelUpSkillNameFix));

		// Fix glyph advances
		var advance = (int)Math.Round(GlyphManager.Instance.ScaledGlyphAdvance);

		ProtectedMemory.Write(0x4978DD, (byte)12);          // Dialogue line height
		ProtectedMemory.Write(0x4979B7, (short)-advance);   // Dialogue X offset for `"`
		ProtectedMemory.Write(0x497A47, (byte)advance);     // Dialogue advance
		ProtectedMemory.Write(0x5962E7, (byte)advance);     // Dialogue choices advance

		ProtectedMemory.Write(0x4979A3, (byte)'"');         // Replace `<` with `"` for dialogue text positioning

		// Fix enlarged text (text effect 3)
		ProtectedMemory.Write(0x49883F, (byte)0);

		// Set default character names
		// TODO: Read these from txt files?
		var characters = BoF3.World.DefaultCharacterDatas;

		"Ryu\0"u8.CopyTo(characters[0].Name);
		"Nina\0"u8.CopyTo(characters[1].Name);
		"Garr\0"u8.CopyTo(characters[2].Name);
		"Teepo\0"u8.CopyTo(characters[3].Name);
		"Rei\0"u8.CopyTo(characters[4].Name);
		"Momo\0"u8.CopyTo(characters[5].Name);
		"Peco\0"u8.CopyTo(characters[6].Name);

		if (TextManager.Instance.TryGetGeneralText(210 /* BATTLE.DAT */, 103, out var whelpName))
			new Span<byte>(whelpName.GameString.Pointer, whelpName.ByteCount + 1).CopyTo(characters[7].Name);

		// Fix item count format string
		BoF3.Text.ItemCountFormat[0] = (byte)'x'; // *%2d -> x%2d

		var textMgr = TextManager.Instance;

		// Item category texts
		for (uint i = 0; i < 5; i++) {
			if (!textMgr.TryGetGuiText(TextManager.GuiTextType.InventoryCategory, i, out var text))
				break;

			BoF3.Text.InventoryCategoryTexts[(int)i] = text.GameString;
			BoF3.Text.EquipmentCategoryTexts[(int)i] = text.GameString;
			BoF3.Text.BattleInventoryCategoryTexts[(int)i] = text.GameString;
		}

		// Skill category texts
		for (uint i = 0; i < 4; i++) {
			if (!textMgr.TryGetGuiText(TextManager.GuiTextType.SkillCategory, i, out var text))
				break;

			BoF3.Text.BattleSkillCategoryTexts[(int)i] = text.GameString;
			BoF3.Text.SkillCategoryTexts[(int)i] = text.GameString;
		}

		// Translate battle action texts because the game is stupid and reads it multiple ways
		for (uint i = 0; i < 12; i++) {
			if (!textMgr.TryGetGuiText(TextManager.GuiTextType.BattleAction, i, out var text))
				break;

			BoF3.Text.BattleActionTexts[(int)i] = text.GameString;
		}

		// Remove text from empty save slots that was added for the PC port
		BoF3.Text.EmptySaveSlotText[0] = 0;   // Set first char as null-terminator

		BoF3.Text.ZennyGlyph = TextManager.EncodeCharacter('ƶ');

		// Shop cost format strings
		var itemCostFormat = BoF3.Text.ShopItemCostFormat;
		var totalCostFormat = BoF3.Text.ShopTotalCostFormat;

		Unsafe.WriteUnaligned(ref itemCostFormat[3], TextManager.EncodeCharacter('ƶ'));
		itemCostFormat[5] = 0;

		Unsafe.WriteUnaligned(ref totalCostFormat[3], TextManager.EncodeCharacter('ƶ'));
		totalCostFormat[5] = 0;

		// Master window category text
		if (textMgr.TryGetGuiText(TextManager.GuiTextType.Master, TextManager.MasterTextIndex.Title, out var masterText))
			new Span<byte>(masterText.GameString.Pointer, masterText.ByteCount + 1).CopyTo(BoF3.Text.MasterTitleText);

		// Skill note window text
		var skillNoteSortTexts = BoF3.Text.SkillNoteSortTexts;

		for (uint i = 0; i < skillNoteSortTexts.Length; i++) {
			if (!textMgr.TryGetGuiText(TextManager.GuiTextType.SkillNoteSort, i, out var text))
				break;

			skillNoteSortTexts[(int)i] = text.GameString;
		}

		if (textMgr.TryGetGuiText(TextManager.GuiTextType.SkillNotes, TextManager.SkillNotesTextIndex.Ink, out var inkText))
			new Span<byte>(inkText.GameString.Pointer, inkText.ByteCount + 1).CopyTo(BoF3.Text.InkText);

		// Inventory sort window text
		var inventorySortTexts = BoF3.Text.InventorySortTexts;

		for (uint i = 0; i < inventorySortTexts.Length; i++) {
			if (!textMgr.TryGetGuiText(TextManager.GuiTextType.InventorySkillSort, i, out var text))
				break;

			inventorySortTexts[(int)i] = text.GameString;
		}

		// Button glyphs
		var buttonGlyphs = BoF3.Text.ButtonGlyphTexts;
		Unsafe.WriteUnaligned(ref buttonGlyphs[2][0], TextManager.EncodeCharacter('△'));
		Unsafe.WriteUnaligned(ref buttonGlyphs[0][0], TextManager.EncodeCharacter('◯'));
		Unsafe.WriteUnaligned(ref buttonGlyphs[1][0], TextManager.EncodeCharacter('☓'));
		Unsafe.WriteUnaligned(ref buttonGlyphs[3][0], TextManager.EncodeCharacter('⬜'));
		Unsafe.WriteUnaligned(ref buttonGlyphs[4][0], TextManager.EncodeCharacter('⮪')); // L1
		Unsafe.WriteUnaligned(ref buttonGlyphs[5][0], TextManager.EncodeCharacter('⮫')); // R1

		// Shortened stat names
		for (int i = 0; i < 4; i++) {
			ref var name = ref BoF3.Text.ShortStatTexts[i];

			textMgr.TryGetGuiText(TextManager.GuiTextType.ShortStat, (uint)i, out var newName);

			new Span<byte>(newName.GameString.Pointer, newName.ByteCount + 1).CopyTo(name);
		}

		// Fishing HUD text
		for (uint i = 0; i < BoF3.Gui.FishingControlPrompts.Length; i++) {
			if (textMgr.TryGetGuiText(TextManager.GuiTextType.Fishing, i + 4, out var text))
				BoF3.Gui.FishingControlPrompts[(int)i].Text = text.GameString;
		}

		ProtectedMemory.Write(0x52D23B, (byte)0x53);
		ProtectedMemory.WriteCall(0x52D23C, (LoadFishingFishNameSig)(&LoadFishName), 54);
		ProtectedMemory.Write(0x52D241, new byte[] { 0x83, 0xC4, 0x04 });


		// const char charNameRyu[] = "Ryu";
		// const char charNameNina[] = "Nina";
		// const char charNameGarr[] = "Garr";
		// const char charNameTeepo[] = "Teepo";
		// const char charNameRei[] = "Rei";
		// const char charNameMomo[] = "Momo";
		// const char* defaultCharNames[] = { charNameRyu, charNameNina, charNameGarr, charNameTeepo, charNameRei, charNameMomo, "" };
		// WriteProtectedMemory(0x669FA4, defaultCharNames);
	}
}