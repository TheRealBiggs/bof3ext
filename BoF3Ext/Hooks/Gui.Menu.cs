using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Unicode;

namespace BoF3Ext.Hooks;


static partial class Gui {
	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawStatusWindowHook(short x, short y, byte characterId) {
		ref var window = ref BoF3.Gui.CurrentWindow;

		if (window.Type == 6 && window.State == 5)
			x = x < 137 ? GetSlidingWindowX(x, 137, -180) : GetSlidingWindowX(x, 137, 320);

		BoF3.Gui.DrawWindowBackground(
			(short)(x + 5), (short)(y + 3), 164, 45, 0, BoF3.World.PersistentStateData.WindowColour
		);

		ref var character = ref BoF3.World.PersistentStateData.Characters[characterId];
		var textMgr = TextManager.Instance;

		var buffer = stackalloc byte[4];
		Span<byte> formatted = new(buffer, 3);
		BoF3.GameString number = new(buffer);

		textMgr.TryGetGuiText(TextManager.GuiTextType.Stat, TextManager.StatTextIndex.Power, out var powerText);
		BoF3.Render.DrawStringNumFont((short)(x + 11), (short)(y + 10), 0, powerText.GameString);

		Utf8.TryWrite(formatted, $"{character.BattleStats.Power,3}", out var length);
		buffer[length] = 0;
		BoF3.Render.DrawStringNumFont((short)(x + 56), (short)(y + 10), 0, number);

		textMgr.TryGetGuiText(TextManager.GuiTextType.Stat, TextManager.StatTextIndex.Defence, out var defenceText);
		BoF3.Render.DrawStringNumFont((short)(x + 11), (short)(y + 23), 0, defenceText.GameString);

		Utf8.TryWrite(formatted, $"{character.BattleStats.Defence,3}", out length);
		buffer[length] = 0;
		BoF3.Render.DrawStringNumFont((short)(x + 56), (short)(y + 23), 0, number);

		textMgr.TryGetGuiText(TextManager.GuiTextType.Stat, TextManager.StatTextIndex.Intelligence, out var intellectText);
		BoF3.Render.DrawStringNumFont((short)(x + 89), (short)(y + 10), 0, intellectText.GameString);

		Utf8.TryWrite(formatted, $"{character.BattleStats.Intellect,3}", out length);
		buffer[length] = 0;
		BoF3.Render.DrawStringNumFont((short)(x + 146), (short)(y + 10), 0, number);

		textMgr.TryGetGuiText(TextManager.GuiTextType.Stat, TextManager.StatTextIndex.Agility, out var agilityText);
		BoF3.Render.DrawStringNumFont((short)(x + 89), (short)(y + 23), 0, agilityText.GameString);

		Utf8.TryWrite(formatted, $"{character.BattleStats.Agility,3}", out length);
		buffer[length] = 0;
		BoF3.Render.DrawStringNumFont((short)(x + 146), (short)(y + 23), 0, number);

		if (character.MasterId != 255) {
			var master = BoF3.Text.GetText((ushort)(character.MasterId + 273));
			BoF3.Text.LoadTextParameter(0, 8, master);

			var text = BoF3.Text.GetText(52);
			BoF3.Render.DrawStringNormal((short)(x + 11), (short)(y + 34), 0, 255, text);
		}

		var parts = BoF3.Gui.StatusWindowLeftUiParts;
		BoF3.Gui.DrawUiParts(x, y, (nint)Unsafe.AsPointer(ref parts[0]), 0);

		parts = BoF3.Gui.StatusWindowMiddleUiParts;

		for (var i = 0; i < 18; i++)
			BoF3.Gui.DrawUiParts((short)(x + 8 * i), y, (nint)Unsafe.AsPointer(ref parts[0]), 0);

		parts = BoF3.Gui.StatusWindowRightUiParts;
		BoF3.Gui.DrawUiParts((short)(x + 16), y, (nint)Unsafe.AsPointer(ref parts[0]), 0);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawZennyPanelHook(short x, short y, int a3, int amount) {
		var diff = ConfigManager.Instance.HalfRenderWidthDiff;
		var advance = (int)Math.Ceiling(GlyphManager.Instance.ScaledGlyphAdvance);
		var largeAdvance = (int)Math.Ceiling(GlyphManager.Instance.ScaledGlyphAdvance * (16.0 / 12.0));

		BoF3.Gui.DrawWindowBackground(
			(short)(x + 3 + diff),
			(short)(y + 3),
			101,
			16,
			0,
			BoF3.World.PersistentStateData.WindowColour
		);

		var buffer = stackalloc byte[8];
		Span<byte> formatted = new(buffer, 7);

		Utf8.TryWrite(formatted, $"{amount,7}", out var length);
		buffer[length] = 0;

		BoF3.GameString number = new(buffer);

		BoF3.Render.DrawStringLarge((short)(x + 101 - 5 - advance * 2 - 7 * largeAdvance + diff),(short)(y + 4), 0, number);

		var currency = TextManager.EncodeCharacter('ƶ');
		BoF3.GameString currencyText = new((byte*)&currency);

		BoF3.Render.DrawStringNormal((short)(x + 101 - 5 - advance + diff), (short)(y + 4), 0, 1, currencyText);

		var parts = BoF3.Gui.ZennyPanelLeftUiParts;

		BoF3.Gui.DrawUiParts((short)(x + diff), y, (nint)Unsafe.AsPointer(ref parts[0]), 0);

		parts = BoF3.Gui.ZennyPanelMiddleUiParts;

		for (var i = 0; i < 11; i++)
			BoF3.Gui.DrawUiParts((short)(x + 8 * i + diff), y, (nint)Unsafe.AsPointer(ref parts[0]), 0);

		parts = BoF3.Gui.ZennyPanelRightUiParts;

		BoF3.Gui.DrawUiParts((short)(x + diff), y, (nint)Unsafe.AsPointer(ref parts[0]), 0);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawTimePanelHook(short x, short y) {
		x -= (short)ConfigManager.Instance.HalfRenderWidthDiff;

		BoF3.Gui.OriginalDrawTimePanel(x, y);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawMenuTabsHook(short x, short y, byte index, byte selectedTabIndex) {
		ref var group = ref BoF3.Gui.MenuTabGroups[index];

		var advance = GlyphManager.Instance.ScaledGlyphAdvance;
		var paletteIdx = BoF3.World.PersistentStateData.WindowColour;

		for (int i = 0; i < group.Count; i++) {
			BoF3.Gui.DrawWindowBackground((short)(x + 48 * i), y, 45, 20, 0, paletteIdx);

			var id = group.Tabs[i];

			TextManager.Instance.TryGetGuiText(TextManager.GuiTextType.MenuTab, id, out var text);
			var len = text.Length;

			var offset = (int)Math.Round(advance / 2.0f * len);
			var textX = x + 22 - offset + i * 48;

			var textColour = 0U;

			if ((selectedTabIndex < group.Count && i != selectedTabIndex)
				|| (id == 18 && (BoF3.Terrain.AreaFlags & 1) == 0)
				|| (id == 8
					&& !BoF3.Item.HaveKeyItem(BoF3.Item.KeyItemId.FountainPen)
					&& BoF3.Item.GetItemCount(BoF3.Item.ItemId.SkillInk, BoF3.Item.InventoryType.Inventory) == 0))
				textColour = 7;

			BoF3.Render.DrawStringNormal(
				(short)textX, (short)(y + 3), (BoF3.Render.TextColour)textColour, (byte)len, text.GameString
			);

			var parts = (i == selectedTabIndex) ? BoF3.Gui.SelectedMenuTabUiParts : BoF3.Gui.MenuTabUiParts;

			BoF3.Gui.DrawUiParts((short)(x + 48 * i), y, (nint)Unsafe.AsPointer(ref parts[0]), 0);
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawEquipmentWindowHook(
		byte characterId, short x, short y, nint equipment, bool noCompare, BoF3.Gui.UiWindow* window
	) {
		if (window->Type == 6 && window->State == 16)
			x = GetSlidingWindowX(x, 165, 320);

		BoF3.Gui.DrawWindowBackground(
			(short)(x + 4), (short)(y + 4), 120, 163, 0, BoF3.World.PersistentStateData.WindowColour
		);

		ref var character = ref BoF3.World.PersistentStateData.Characters[characterId];
		var textMgr = TextManager.Instance;

		BoF3.GameString name = new((byte*)Unsafe.AsPointer(ref character.Name[0]));
		BoF3.Render.DrawStringNormal((short)(x + 32), (short)(y + 7), 0, 5, name);

		textMgr.TryGetGuiText(TextManager.GuiTextType.Stat, TextManager.StatTextIndex.Power, out var powerText);
		BoF3.Render.DrawStringNormal((short)(x + 5), (short)(y + 26), 0, (byte)powerText.Length, powerText.GameString);

		textMgr.TryGetGuiText(TextManager.GuiTextType.Stat, TextManager.StatTextIndex.Defence, out var defenceText);
		BoF3.Render.DrawStringNormal((short)(x + 5), (short)(y + 39), 0, (byte)defenceText.Length, defenceText.GameString);

		textMgr.TryGetGuiText(TextManager.GuiTextType.Stat, TextManager.StatTextIndex.Intelligence, out var intellectText);
		BoF3.Render.DrawStringNormal(
			(short)(x + 5),
			(short)(y + 52),
			0,
			(byte)intellectText.Length,
			intellectText.GameString
		);

		textMgr.TryGetGuiText(TextManager.GuiTextType.Stat, TextManager.StatTextIndex.Agility, out var agilityText);
		BoF3.Render.DrawStringNormal((short)(x + 5), (short)(y + 65), 0, (byte)agilityText.Length, agilityText.GameString);

		var buffer = stackalloc byte[6];
		Span<byte> formatted = new(buffer, 5);
		BoF3.GameString number = new(buffer);

		var advance = Math.Ceiling(GlyphManager.Instance.ScaledGlyphAdvance);
		var statXPos = x + 120 - advance * 3 - 5;

		if (!noCompare)
			statXPos -= advance * 4;

		var statX = (short)statXPos;

		Utf8.TryWrite(formatted, $"{character.BattleStats.Power}", out var length);
		buffer[length] = 0;
		BoF3.Render.DrawStringNormal(statX, (short)(y + 26), 0, 3, number);

		Utf8.TryWrite(formatted, $"{character.BattleStats.Defence}", out length);
		buffer[length] = 0;
		BoF3.Render.DrawStringNormal(statX, (short)(y + 39), 0, 3, number);

		Utf8.TryWrite(formatted, $"{character.BattleStats.Intellect}", out length);
		buffer[length] = 0;
		BoF3.Render.DrawStringNormal(statX, (short)(y + 52), 0, 3, number);

		Utf8.TryWrite(formatted, $"{character.BattleStats.Agility}", out length);
		buffer[length] = 0;
		BoF3.Render.DrawStringNormal(statX, (short)(y + 65), 0, 3, number);

		if (!noCompare) {
			Span<byte> colours = stackalloc byte[4];
			Span<ushort> newStats = stackalloc ushort[4];

			var arrow = TextManager.EncodeCharacter('»');
			BoF3.GameString arrowText = new((byte*)&arrow);

			BoF3.Item.GetNewStats(characterId, equipment, ref colours[0], ref newStats[0]);

			for (var i = 0; i < 4; ++i) {
				var textY = (short)(y + 26 + 13 * i);

				BoF3.Render.DrawStringNormal((short)(statXPos + advance * 3), textY, 0, 1, arrowText);

				var colour = colours[i];
				var newStat = newStats[i];

				Utf8.TryWrite(formatted, $"{newStat}", out length);
				buffer[length] = 0;

				BoF3.Render.DrawStringNormal(
					(short)(statXPos + advance * 4), textY, (BoF3.Render.TextColour)colour, 3, number
				);
			}
		}

		ReadOnlySpan<BoF3.GameString> equipNames = [
			BoF3.Text.GetItemName(1, character.WeaponId),
			BoF3.Text.GetItemName(2, character.ArmorId1),
			BoF3.Text.GetItemName(2, character.ArmorId2),
			BoF3.Text.GetItemName(2, character.ArmorId3),
			BoF3.Text.GetItemName(3, character.OptionId1),
			BoF3.Text.GetItemName(3, character.OptionId2)
		];

		for (var i = 0; i < 6; i++) {
			var textY = y + i + 12 * i;

			BoF3.Gui.DrawItemIcon((short)(x + 6), (short)(textY + 87), BoF3.Gui.EquipWindowItemIconIds[i], false);

			var len = BoF3.Text.GetStringLength(equipNames[i]);
			BoF3.Render.DrawStringNormal((short)(x + 17), (short)(textY + 85), 0, len, equipNames[i]);
		}

		var parts = BoF3.Gui.EquipmentWindowUiParts;
		BoF3.Gui.DrawUiParts(x, y, (nint)Unsafe.AsPointer(ref parts[0]), 1);

		for (var i = 0; i < 7; i++) {
			var frameY = (short)(y + 8 * i + 24);

			BoF3.Gui.DrawUiPart(x, frameY, 4, 1);
			BoF3.Gui.DrawUiPart((short)(x + 120), frameY, 8, 1);
		}

		for (var i = 0; i < 9; i++) {
			var frameY = (short)(y + 8 * i + 88);

			BoF3.Gui.DrawUiPart(x, frameY, 4, 1);
			BoF3.Gui.DrawUiPart((short)(x + 120), frameY, 8, 1);
		}

		for (var i = 0; i < 14; i++) {
			var frameX = (short)(x + 8 * i + 8);

			BoF3.Gui.DrawUiPart(frameX, (short)(y + 80), 14, 1);
			BoF3.Gui.DrawUiPart(frameX, (short)(y + 160), 17, 1);
		}

		BoF3.Gui.DrawUiPart(x, (short)(y + 80), 13, 1);
		BoF3.Gui.DrawUiPart((short)(x + 120), (short)(y + 80), 15, 1);
		BoF3.Gui.DrawUiPart(x, (short)(y + 160), 16, 1);
		BoF3.Gui.DrawUiPart((short)(x + 120), (short)(y + 160), 18, 1);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawShopEquipmentStatsHook(short x, short y, byte characterId, int equipmentSlot, byte itemId) {
		x = GetSlidingWindowX(x, 17, -150);

		BoF3.Gui.OriginalDrawShopEquipmentStats(x, y, characterId, equipmentSlot, itemId);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawInventoryWindowHook(BoF3.Gui.UiWindow* pWindow) {
		ref var window = ref *pWindow;
		var x = window.X;

		if (window.Type == 7 && window.State == 9)
			window.X = GetSlidingWindowX(x, 75, 320);

		BoF3.Gui.OriginalDrawInventoryWindow(pWindow);

		window.X = x;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawSkillInfoHook(
		short x, short y, int paletteIndex, byte iconId, BoF3.GameString text, byte cost, bool greyed
	) {
		var skills = BoF3.Skill.SkillDatas;
		var start = (nuint)Unsafe.AsPointer(ref skills[0]);
		var end = (nuint)Unsafe.AsPointer(ref skills[^1]);
		var address = (nuint)text.Pointer;

		if (address >= start && address <= end) {
			var id = (uint)((address - start) / (nuint)Unsafe.SizeOf<BoF3.Skill.SkillData>());

			if (TextManager.Instance.TryGetSkillName(id, out var name))
				text = name.GameString;
		}

		BoF3.Gui.OriginalDrawSkillInfo(x, y, paletteIndex, iconId, text, cost, greyed);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawSavesHook(short x, short y, uint colour) {
		BoF3.Gui.OriginalDrawSaves(x, y, colour);

		// Draw page indicators as it's not obvious that there are more than 3 saves without them
		var indicatorX = 156;

		var tpage = PsyQ.PsyQ.GetTPage(0, 1, 960, 0);
		var palette = PsyQ.PsyQ.GetClut(192, 480);

		if (BoF3.Gui.FirstVisibleSaveIndex > 0) {
			RendererHelpers.Draw_SPRT(
				indicatorX, 44, 8, 8, 208, 248, (ushort)(tpage | 0x2000), palette, new(128, 128, 128), true
			);
		}

		if (BoF3.Gui.FirstVisibleSaveIndex <= 12)
			RendererHelpers.Draw_SPRT(indicatorX, 221, 8, 8, 208, 248, tpage, palette, new(128, 128, 128), true);
	}


	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawMenuCharacterPanelHook(BoF3.Gui.UiWindow* pWindow) {
		ref var window = ref *pWindow;
		var x = window.X;

		window.X = x < 17 ? GetSlidingWindowX(x, 17, -300) : GetSlidingWindowX(x, 182, 320);

		BoF3.Gui.OriginalDrawMenuCharacterPanel(pWindow);

		window.X = x;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawShopItemsWindowHook(BoF3.Gui.UiWindow* pWindow) {
		ref var window = ref *pWindow;
		var x = window.X;

		window.X = GetSlidingWindowX(x, 132, 320);

		BoF3.Gui.OriginalDrawShopItemsWindow(pWindow);

		window.X = x;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawStatusEquipmentPanelHook(short x, short y, short characterId) {
		if (BoF3.Gui.CurrentWindow.Type == 6)
			x = GetSlidingWindowX(x, 166, 320);
		else if (BoF3.Gui.CurrentWindow.Type == 7)
			x = GetSlidingWindowX(x, 15, -150);

		BoF3.Gui.DrawMenuWindow(x, y, 9, 10);

		TextManager.Instance.TryGetGuiText(
			TextManager.GuiTextType.StatusLabel,
			TextManager.StatusLabelTextIndex.Equipment,
			out var title
		);
		var advance = (int)Math.Round(GlyphManager.Instance.ScaledGlyphAdvance);
		var titleX = (short)Math.Round(x + 66 - title.Length * advance * 0.5f);

		BoF3.Render.DrawStringNormal(titleX, (short)(y + 6), 0, 255, title.GameString);

		BoF3.Gui.DrawMenuIcon(0, (short)(x + 7), (short)(y + 5), 16, 16, 128);

		ref var character = ref BoF3.World.PersistentStateData.Characters[(byte)characterId];

		ReadOnlySpan<BoF3.GameString> equipNames = [
			BoF3.Text.GetItemName(1, character.WeaponId),
			BoF3.Text.GetItemName(2, character.ArmorId1),
			BoF3.Text.GetItemName(2, character.ArmorId2),
			BoF3.Text.GetItemName(2, character.ArmorId3),
			BoF3.Text.GetItemName(3, character.OptionId1),
			BoF3.Text.GetItemName(3, character.OptionId2)
		];

		for (var i = 0; i < 6; i++) {
			var textY = (short)(y + 13 * i + 26);

			BoF3.Gui.DrawItemIcon((short)(x + 5), (short)(textY + 2), BoF3.Gui.EquipWindowItemIconIds[i], false);

			var len = BoF3.Text.GetStringLength(equipNames[i]);
			BoF3.Render.DrawStringNormal((short)(x + 17), (short)(textY - 1), 0, len, equipNames[i]);
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawStatusXpPanelHook(short x, short y, byte characterId, byte type) {
		x = GetSlidingWindowX(x, 45, -110);

		BoF3.Gui.DrawWindowBackground(
			(short)(x + 3), (short)(y + 3), 101, 37, 0, BoF3.World.PersistentStateData.WindowColour
		);

		TextManager.Instance.TryGetGuiText(
			TextManager.GuiTextType.StatusLabel,
			type != 0 ? TextManager.StatusLabelTextIndex.NextLevel : TextManager.StatusLabelTextIndex.Experience,
			out var title
		);
		var advance = (int)Math.Round(GlyphManager.Instance.ScaledGlyphAdvance);
		var titleX = (short)Math.Round(x + 54 - title.Length * advance * 0.5f);

		BoF3.Render.DrawStringNormal(titleX, (short)(y + 7), 0, 255, title.GameString);

		ref var character = ref BoF3.World.PersistentStateData.Characters[characterId];
		var xp = type != 0
			? BoF3.World.GetXpForLevel(characterId, (byte)(character.Level + 1))
			: (int)character.Xp;

		var buffer = stackalloc byte[12];
		Span<byte> formatted = new(buffer, 11);
		BoF3.GameString number = new(buffer);

		if (xp == -1)
			"--------\0"u8.CopyTo(new Span<byte>(buffer, 9));
		else {
			Utf8.TryWrite(formatted, $"{xp,8}", out var length);
			buffer[length] = 0;
		}

		BoF3.Render.DrawStringLarge((short)(x + 19), (short)(y + 26), 0, number);

		var parts = BoF3.Gui.StatusXpPanelUiParts;
		BoF3.Gui.DrawUiParts(x, y, (nint)Unsafe.AsPointer(ref parts[0]), 1);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawFormationPanelHook(ushort x, ushort y, int index, byte flags, int pulse) {
		var col = BoF3.Gui.CurrentWindow.StateParamsU8[3] & 1;
		x = (ushort)GetSlidingWindowX((short)x, 150 + 75 * col, 320 + 75 * col);

		BoF3.Gui.OriginalDrawFormationPanel(x, y, index, flags, pulse);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawSkillWindowHook(BoF3.Gui.UiWindow* pWindow) {
		ref var window = ref *pWindow;
		var x = window.X;

		window.X = GetSlidingWindowX(x, 165, 320);

		BoF3.Gui.OriginalDrawSkillWindow(pWindow);

		window.X = x;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawEquipmentInventoryWindowHook(BoF3.Gui.UiWindow* pWindow) {
		ref var window = ref *pWindow;
		var x = window.X;

		if (window.Type == 6)
			window.X = GetSlidingWindowX(x, 150, 320);

		BoF3.Gui.OriginalDrawEquipmentInventoryWindow(pWindow);

		window.X = x;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawGeneWindowHook(BoF3.Gui.UiWindow* pWindow) {
		ref var window = ref *pWindow;
		var x = window.X;

		window.X = GetSlidingWindowX(x, 150, 320);

		BoF3.Gui.OriginalDrawGeneWindow(pWindow);

		window.X = x;
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawMasterListWindowHook(BoF3.Gui.UiWindow* pWindow) {
		ref var window = ref *pWindow;
		var x = window.X;

		window.X = GetSlidingWindowX(x, 100, -120);

		BoF3.Gui.OriginalDrawMasterListWindow(pWindow);

		window.X = x;
	}


	internal static short GetSlidingWindowX(short currentX, int visibleX, int hiddenX) {
		var progress = Math.Clamp((currentX - visibleX) / (float)(hiddenX - visibleX), 0f, 1f);
		var offset = ConfigManager.Instance.HalfRenderWidthDiff;

		if (hiddenX < visibleX)
			offset = -offset;

		return (short)(currentX + Math.Round(progress * offset));
	}


	static unsafe void EnableMenuGuiHooks() {
		EnableConfigMenuGuiHooks();

		BoF3.Gui.HookDrawStatusWindow(&DrawStatusWindowHook);
		BoF3.Gui.HookDrawZennyPanel(&DrawZennyPanelHook);
		BoF3.Gui.HookDrawTimePanel(&DrawTimePanelHook);
		BoF3.Gui.HookDrawMenuTabs(&DrawMenuTabsHook);
		BoF3.Gui.HookDrawEquipmentWindow(&DrawEquipmentWindowHook);
		BoF3.Gui.HookDrawShopEquipmentStats(&DrawShopEquipmentStatsHook);
		BoF3.Gui.HookDrawInventoryWindow(&DrawInventoryWindowHook);
		BoF3.Gui.HookDrawSkillInfo(&DrawSkillInfoHook);
		BoF3.Gui.HookDrawSaves(&DrawSavesHook);
		BoF3.Gui.HookDrawMenuCharacterPanel(&DrawMenuCharacterPanelHook);
		BoF3.Gui.HookDrawShopItemsWindow(&DrawShopItemsWindowHook);
		BoF3.Gui.HookDrawStatusEquipmentPanel(&DrawStatusEquipmentPanelHook);
		BoF3.Gui.HookDrawStatusXpPanel(&DrawStatusXpPanelHook);
		BoF3.Gui.HookDrawFormationPanel(&DrawFormationPanelHook);
		BoF3.Gui.HookDrawSkillWindow(&DrawSkillWindowHook);
		BoF3.Gui.HookDrawEquipmentInventoryWindow(&DrawEquipmentInventoryWindowHook);
		BoF3.Gui.HookDrawGeneWindow(&DrawGeneWindowHook);
		BoF3.Gui.HookDrawMasterListWindow(&DrawMasterListWindowHook);
	}
}