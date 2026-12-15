using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Unicode;

using static BoF3Ext.TextManager;

namespace BoF3Ext.Hooks;


static partial class Gui {
	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawFishingMenuTabsHook(short x, short y, byte selectedTabs) {
		var textMgr = TextManager.Instance;

		for (uint i = 0; i < 3; i++) {
			var selected = (byte)((selectedTabs >> (int)i) & 1);
			var tabX = (short)(x + 48 * i);

			BoF3.Gui.DrawFishingMenuTabFrame(tabX, y, selected);

			if (!textMgr.TryGetGuiText(GuiTextType.Fishing, i + 17, out var text))
				continue;

			var c = selectedTabs == 0 || selected != 0
				? BoF3.Render.TextColour.White
				: BoF3.Render.TextColour.StoneGrey;

			var pos = RendererHelpers.GameToScreen(tabX + 22, y + 11);

			RendererHelpers.DrawStringNormalCentered(pos.X, pos.Y, c, 255, text.GameString);
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawRodWindowHook(short x, short y) {
		BoF3.Gui.DrawWindowBackground(x, (short)(y + 1), 139, 158, 240, BoF3.World.PersistentStateData.WindowColour);

		ref var menu = ref BoF3.Gui.CurrentFishingEquipmentMenu;
		ref var state = ref BoF3.World.PersistentStateData;

		Span<byte> ids = state.AccessoryIds;
		Span<byte> counts = state.AccessoryCounts;

		var row = 0;

		for (var i = 0; i < ids.Length; i++) {
			var id = ids[i];

			if (BoF3.Item.AccessoryDatas[id].IconId != 11)
				continue;

			if (menu.SelectedRod == row)
				menu.RodInventoryIndex = (ushort)i;

			var textY = (short)(y + row * 13 + 25);

			var selected = BoF3.World.Party[0].Actor.Byte_4 == 2
				&& (menu.Flags & 1) == 0
				&& menu.SelectedRod == row;

			DrawListItem((short)(x + 5), textY, id, counts[i], selected);

			row++;
		}

		menu.RodCount = row;

		if (menu.SelectedRod >= row)
			menu.SelectedRod = row != 0 ? row - 1 : 0;

		BoF3.Gui.DrawFishingListWindowFrame(x, y);
		BoF3.Gui.DrawFishingScrollBar((short)(x + 128), (short)(y + 28), 114);

		var textMgr = TextManager.Instance;

		if (textMgr.TryGetGuiText(GuiTextType.Fishing, FishingTextIndex.Rod, out var title)) {
			var pos = RendererHelpers.GameToScreen(x + 68, y + 14);

			RendererHelpers.DrawStringNormalCentered(pos.X, pos.Y, 0, 255, title.GameString);
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static void DrawLureWindowHook(short x, short y) {
		BoF3.Gui.DrawWindowBackground(x, (short)(y + 1), 139, 158, 128, BoF3.World.PersistentStateData.WindowColour);

		ref var menu = ref BoF3.Gui.CurrentFishingEquipmentMenu;
		var firstRow = menu.FirstLureIndex;
		var rowCount = 9;
		byte offset = 25;

		if (menu.ScrollFrames != 0) {
			menu.ScrollFrames--;

			rowCount = 10;

			if (menu.ScrollDirection == 0) {
				firstRow = (byte)(firstRow - 1);
				offset = (byte)(4 * menu.ScrollFrames + 13);
			} else
				offset = (byte)(25 - 4 * menu.ScrollFrames);
		}

		ref var state = ref BoF3.World.PersistentStateData;

		Span<byte> ids = state.AccessoryIds;
		Span<byte> counts = state.AccessoryCounts;

		var row = 0;
		var count = 0;

		for (var i = 0; i < ids.Length; i++) {
			var id = ids[i];

			if (BoF3.Item.AccessoryDatas[id].IconId != 10)
				continue;

			if (count >= firstRow && row < rowCount) {
				var textY = (short)(y + offset + row * 13);

				var selected = BoF3.World.Party[0].Actor.Byte_4 == 2
					&& (menu.Flags & 1) != 0
					&& menu.SelectedLure == row;

				DrawListItem((short)(x + 5), textY, id, counts[i], selected);

				if (menu.SelectedLure == row)
					menu.LureInventoryIndex = (ushort)i;

				row++;
			}

			count++;
		}

		menu.LastLureIndex = count - 1;

		if (menu.SelectedLure >= row)
			menu.SelectedLure = menu.LastLureIndex != 0 && row != 0 ? row - 1 : 0;

		BoF3.Gui.DrawFishingListWindowFrame(x, y);

		byte height = 114;
		byte scrollY = 28;

		if (count > 9) {
			height = (byte)(168 - 6 * count);
			scrollY = (byte)(6 * menu.FirstLureIndex + 28);

			if (menu.ScrollFrames != 0)
				scrollY = (byte)(scrollY + (menu.ScrollDirection != 0 ? 2 : -2) * menu.ScrollFrames);
		}

		BoF3.Gui.DrawFishingScrollBar((short)(x + 128), (short)(y + scrollY), height);

		var textMgr = TextManager.Instance;

		if (textMgr.TryGetGuiText(GuiTextType.Fishing, FishingTextIndex.Lure, out var title)) {
			var pos = RendererHelpers.GameToScreen(x + 68, y + 14);

			RendererHelpers.DrawStringNormalCentered(pos.X, pos.Y, 0, 255, title.GameString);
		}
	}

	[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
	static unsafe void DrawEquipmentWindowHook(short x, short y) {
		BoF3.Gui.DrawFishingEquipmentWindowFrame(x, y);

		var textMgr = TextManager.Instance;

		if (textMgr.TryGetGuiText(GuiTextType.Fishing, FishingTextIndex.Equip, out var txtEquip)) {
			var position = RendererHelpers.GameToScreen(x + 68, y + 14);

			RendererHelpers.DrawStringNormalCentered(
				position.X,
				position.Y,
				0,
				255,
				txtEquip.GameString
			);
		}

		ref var menu = ref BoF3.Gui.CurrentFishingEquipmentMenu;
		ref var state = ref BoF3.World.PersistentStateData;

		for (var i = 0; i < 2; i++) {
			var id = i == 0 ? state.EquippedRod : state.EquippedLure;
			var text = BoF3.Text.GetItemName(BoF3.Item.ItemType.Accessory, id);
			var iconY = (short)(y + 28 + 16 * i);
			var textY = (short)(y + 26 + 16 * i);
			var selected = (menu.Flags & 0x80) == 0 && (menu.Flags & 1) == i;

			if (selected) {
				BoF3.Gui.DrawEquipmentIcon((short)(x + 16), iconY, id, BoF3.Item.ItemType.Accessory, true);
				BoF3.Render.DrawStringNormal(
					(short)(x + 28), textY, BoF3.Render.TextColour.StoneGrey, 255, text
				);

				iconY -= 2;
				textY -= 2;
			}

			BoF3.Gui.DrawEquipmentIcon((short)(x + 16), iconY, id, BoF3.Item.ItemType.Accessory, false);
			BoF3.Render.DrawStringNormal(
				(short)(x + 28), textY,
				selected ? (BoF3.Render.TextColour)(menu.Flags & 2) : BoF3.Render.TextColour.White,
				255, text
			);
		}

		if (textMgr.TryGetGuiText(GuiTextType.Fishing, FishingTextIndex.Guide, out var txtGuide)) {
			var pos = RendererHelpers.GameToScreen(x + 68, y + 78);

			RendererHelpers.DrawStringNormalCentered(pos.X, pos.Y, 0, 255, txtGuide.GameString);
		}

		if (menu.GuideTextIndex != UInt16.MaxValue) {
			var offsets = (ushort*)0x803580;
			BoF3.GameString text = new((byte*)0x803580 + offsets[menu.GuideTextIndex]);

			BoF3.Render.DrawStringNormal(25, 154, 0, 255, text);
		}
	}


	static unsafe void DrawListItem(short x, short y, byte id, byte count, bool selected) {
		var text = BoF3.Text.GetItemName(BoF3.Item.ItemType.Accessory, id);

		var textY = y;

		if (selected) {
			BoF3.Render.DrawStringNormal(x, textY, BoF3.Render.TextColour.StoneGrey, 255, text);

			textY -= 2;
		}

		BoF3.Render.DrawStringNormal(x, textY, BoF3.Render.TextColour.White, 255, text);

		if (count <= 1)
			return;

		var buffer = stackalloc byte[5];
		Span<byte> formatted = new(buffer, 4);

		Utf8.TryWrite(formatted, $"*{count,2}", out var length);
		buffer[length] = 0;

		BoF3.GameString number = new(buffer);

		if (selected)
			BoF3.Render.DrawStringNumFont((short)(x + 99), (short)(y + 4), BoF3.Render.TextColour.StoneGrey, number);

		BoF3.Render.DrawStringNumFont((short)(x + 99), (short)(textY + 4), 0, number);
	}


	static unsafe void EnableFishingGuiHooks() {
		BoF3.Gui.HookDrawFishingMenuTabs(&DrawFishingMenuTabsHook);
		BoF3.Gui.HookDrawFishingRodWindow(&DrawRodWindowHook);
		BoF3.Gui.HookDrawFishingLureWindow(&DrawLureWindowHook);
		BoF3.Gui.HookDrawFishingEquipmentWindow(&DrawEquipmentWindowHook);
	}
}