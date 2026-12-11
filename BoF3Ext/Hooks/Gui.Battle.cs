using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Unicode;

namespace BoF3Ext.Hooks;


static partial class Gui {
	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawBattleMessagePanelHook(short x, short y)
		=> BoF3.Gui.DrawBorderedTextPanel_1(x, y, 280, 20, BoF3.World.PersistentStateData.WindowColour);

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawBattleCommandTextPanelHook(byte index) {
		ref var rect = ref BoF3.Gui.BattleCommandTextPanelRects[index];
		var x = rect.X;
		var y = rect.Y;

		if (index == 0 || index == 3 || index == 5)
			x -= 14;
		else if (index == 1 || index == 2)
			x -= 7;

		BoF3.Gui.DrawBorderedTextPanel_1(x, y, 54, 18, BoF3.World.PersistentStateData.WindowColour);

		TextManager.Instance.TryGetGuiText(TextManager.GuiTextType.BattleCommand, index, out var text);
		var len = text.Length;

		var advance = GlyphManager.Instance.ScaledGlyphAdvance / 2;

		BoF3.Render.DrawStringNormal(
			(short)Math.Floor(x + 27 - advance * len),
			(short)(y + 2),
			0,
			(byte)len,
			text.GameString
		);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawBattleEnemyTargetPanelHook(short x, short y, byte enemyIndex) {
		var paletteIdx = BoF3.World.PersistentStateData.WindowColour;
		var colourValue = BoF3.Dat.Palettes.Rows[1].Colours[paletteIdx * 32 + 20];

		Maths.Vec3b colour = new(
			(byte)(8 * (colourValue & 0x1F)),
			(byte)(8 * ((colourValue >> 5) & 0x1F)),
			(byte)(8 * ((colourValue >> 10) & 0x1F))
		);

		// Shadow
		RendererHelpers.SetDrawEnv(0, 0, 960, 0);
		RendererHelpers.Draw_TILE(x + 4, y + 8, 74, 18, colour, true);

		RendererHelpers.Draw_POLY_F4(
			new(x + 6, y + 6), new(x + 76, y + 6),
			new(x + 4, y + 8), new(x + 78, y + 8),
			colour, true
		);

		RendererHelpers.Draw_POLY_F4(
			new(x + 4, y + 26), new(x + 78, y + 26),
			new(x + 6, y + 28), new(x + 76, y + 28),
			colour, true
		);

		// Panel
		RendererHelpers.DrawBorderedPanel(x, y, 74, 22, colour, false);

		enemyIndex -= 3;

		ref var win = ref BoF3.Gui.CurrentWindow;
		ref var enemy = ref BoF3.Battle.EnemyBattleDatas[enemyIndex];

		RendererHelpers.Draw_TILE(x + 6, y + 12, 56, 6, Maths.Vec3b.Zero, false);

		if (enemy.IsHpKnown)
			BoF3.Gui.DrawHpApBar((short)(x + 6), (short)(y + 11), win.StateParamsU8[3], win.StateParamsU8[5], BoF3.Gui.HpApBarType.Hp);
		else
			BoF3.Render.DrawNumTiny((short)(x + 36), (short)(y + 13), 0, 0xFFFF);

		TextManager.Instance.TryGetEnemyName(BoF3.World.CurrentAreaId, enemy.Index, out var text);

		BoF3.Render.DrawStringSmall((short)(x + 4), (short)(y + 4), 0, (byte)text.Length, text.GameString);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawBattleEnemyPanelHook(short x, short y, byte enemyIndex) {
		BoF3.Gui.DrawBorderedTextPanel_1(x, y, 74, 22, BoF3.World.PersistentStateData.WindowColour);
		enemyIndex -= 3;

		ref var win = ref BoF3.Gui.CurrentWindow;
		ref var enemyData = ref BoF3.Battle.EnemyBattleDatas[enemyIndex];

		RendererHelpers.Draw_TILE(x + 6, y + 12, 56, 6, Maths.Vec3b.Zero, false);

		if (enemyData.IsHpKnown)
			BoF3.Gui.DrawHpApBar((short)(x + 6), (short)(y + 11), win.StateParamsU8[3], win.StateParamsU8[5], BoF3.Gui.HpApBarType.Hp);
		else
			BoF3.Render.DrawNumTiny((short)(x + 36), (short)(y + 13), 0, 0xFFFF /* '?' */);

		if (!BoF3.Battle.ShouldDrawEnemyName(enemyIndex))
			return;

		TextManager.Instance.TryGetEnemyName(BoF3.World.CurrentAreaId, enemyData.Index, out var text);

		BoF3.Render.DrawStringSmall((short)(x + 4), (short)(y + 4), 0, (byte)text.Length, text.GameString);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawBattleActionTextPanelHook() {
		ref var win = ref BoF3.Gui.CurrentWindow;
		ref var data = ref BoF3.Gui.BattleTextPanelDatas[win.StateParamsU8[2]];

		var textLen = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(data.Text.Pointer).Length;
		var x = win.X;
		var y = win.Y;

		var advance = Math.Round(GlyphManager.Instance.ScaledGlyphAdvance);

		var panelX = data.IsCharacterName ? x - 16 : x;
		var panelW = data.IsCharacterName ? 102 : 70;

		BoF3.Gui.DrawBorderedTextPanel_1(
			(short)panelX, y, (ushort)panelW, 18,
			BoF3.World.PersistentStateData.WindowColour
		);

		var textX = (short)(x + 35 - textLen * advance / 2);

		BoF3.Render.DrawStringNormal(
			textX, (short)(y + 2), (BoF3.Render.TextColour)data.PaletteIndex, (byte)textLen, data.Text
		);
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawBattleXpResultPanelHook() {
		BoF3.Gui.DrawBorderedTextPanel_1(
			20, 40, 280, BoF3.Gui.CurrentWindow.StateParamsU8[1],
			BoF3.World.PersistentStateData.WindowColour
		);

		var buffer = stackalloc byte[7];
		Span<byte> formatted = new(buffer, 6);
		BoF3.GameString number = new(buffer);

		short y = 44;

		for (byte i = 0; i < BoF3.Battle.PartyMemberCount; i++) {
			ref var character = ref BoF3.World.Party[i].Character;

			BoF3.GameString name = new((byte*)Unsafe.AsPointer(ref character.Name[0]));
			BoF3.Render.DrawStringNormal(25, y, 0, 5, name);

			ushort textId;

			if (character.Level == 99)
				textId = 65;    // " has reached MAX LVL!"
			else {
				Utf8.TryWrite(formatted, $"{character.Level + 1,2}", out var length);
				buffer[length] = 0;

				BoF3.Render.DrawStringLarge(85, y, 0, number);

				var advance = GlyphManager.Instance.ScaledGlyphAdvance;
				var x = (short)(20 + 280 - 7 - Math.Ceiling(6 * advance * (16f / 12f)));

				Utf8.TryWrite(formatted, $"{BoF3.Battle.GetXpToNextLevel(i),6}", out length);
				buffer[length] = 0;

				BoF3.Render.DrawStringLarge(x, y, 0, number);

				textId = 21;    // "EXP to next level:"
			}

			var text = BoF3.Text.GetText(textId);
			BoF3.Render.DrawStringNormal(133, y, 0, 255, text);

			y += 16;
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawBattleInventoryTabsHook(short x, short y, sbyte selectedTabIndex) {
		var textMgr = TextManager.Instance;
		var paletteIdx = BoF3.World.PersistentStateData.WindowColour;
		var advance = GlyphManager.Instance.ScaledGlyphAdvance / 2;

		BoF3.Gui.DrawWindowBackground(x, y, 45, 20, 0, paletteIdx);

		var textColour = selectedTabIndex == -1 || selectedTabIndex == 0 ? 0u : 7u;

		textMgr.TryGetGuiText(TextManager.GuiTextType.MenuTab, TextManager.MenuTabTextIndex.Use, out var useText);

		BoF3.Render.DrawStringNormal(
			(short)(x + 22 - advance * useText.Length),
			(short)(y + 3),
			(BoF3.Render.TextColour)textColour,
			16,
			useText.GameString
		);

		var parts = selectedTabIndex == 0
			? BoF3.Gui.SelectedBattleInventoryTabUiParts
			: BoF3.Gui.BattleInventoryTabUiParts;

		BoF3.Gui.DrawUiParts(x, y, (nint)Unsafe.AsPointer(ref parts[0]), 1);

		BoF3.Gui.DrawWindowBackground((short)(x + 48), y, 45, 20, 0, paletteIdx);

		textColour = selectedTabIndex == -1 || selectedTabIndex == 1 ? 0u : 7u;

		textMgr.TryGetGuiText(TextManager.GuiTextType.MenuTab, TextManager.MenuTabTextIndex.Equip, out var equipText);

		BoF3.Render.DrawStringNormal(
			(short)(x + 70 - advance * equipText.Length),
			(short)(y + 3),
			(BoF3.Render.TextColour)textColour,
			16,
			equipText.GameString
		);

		parts = selectedTabIndex == 1
			? BoF3.Gui.SelectedBattleInventoryTabUiParts
			: BoF3.Gui.BattleInventoryTabUiParts;

		BoF3.Gui.DrawUiParts((short)(x + 48), y, (nint)Unsafe.AsPointer(ref parts[0]), 1);
	}


	static unsafe void EnableBattleGuiHooks() {
		BoF3.Gui.HookDrawBattleMessagePanel(&DrawBattleMessagePanelHook);
		BoF3.Gui.HookDrawBattleCommandTextPanel(&DrawBattleCommandTextPanelHook);
		BoF3.Gui.HookDrawBattleEnemyTargetPanel(&DrawBattleEnemyTargetPanelHook);
		BoF3.Gui.HookDrawBattleEnemyPanel(&DrawBattleEnemyPanelHook);
		BoF3.Gui.HookDrawBattleActionTextPanel(&DrawBattleActionTextPanelHook);
		BoF3.Gui.HookDrawBattleXpResultPanel(&DrawBattleXpResultPanelHook);
		BoF3.Gui.HookDrawBattleInventoryTabs(&DrawBattleInventoryTabsHook);
	}
}