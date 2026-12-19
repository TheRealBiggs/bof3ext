using System;

using BoF3Ext.Generators;

namespace BoF3;


public static partial class Gui {
	public struct FishingControlPrompt {
		public GameString Text;
		public byte ButtonIndex;
		public byte Delay;
		ushort word_6;
	}

	public unsafe struct FishingEquipmentMenuData {
		fixed byte gap_0[7];
		public byte Flags;
		public byte ScrollDirection;
		byte byte_9;
		public byte ScrollFrames;
		byte byte_B;
		public int SelectedRod;
		public int SelectedLure;
		int dword_14;
		public int RodCount;
		public int LastLureIndex;
		fixed byte gap_20[12];
		public ushort GuideTextIndex;
		fixed byte gap_2E[8];
		public ushort RodInventoryIndex;
		public byte FirstLureIndex;
		byte byte_39;
		public ushort LureInventoryIndex;
	}


	[GameFunction(0x468AC0, hookable: true)]
	public static partial void DrawFishingMenuTabs(short x, short y, byte selectedTabs);

	[GameFunction(0x468BB0)]
	public static partial void DrawFishingMenuTabFrame(short x, short y, byte selected);

	[GameFunction(0x468C50, hookable: true)]
	public static partial void DrawFishingRodWindow(short x, short y);

	[GameFunction(0x468F00, hookable: true)]
	public static partial void DrawFishingLureWindow(short x, short y);

	[GameFunction(0x469210, hookable: true)]
	public static partial void DrawFishingEquipmentWindow(short x, short y);

	[GameFunction(0x468E50)]
	public static partial void DrawFishingScrollBar(short x, short y, byte height);

	[GameFunction(0x469490)]
	public static partial void DrawFishingEquipmentWindowFrame(short x, short y);

	[GameFunction(0x469630)]
	public static partial void DrawFishingListWindowFrame(short x, short y);


	[GameVariable(0x653B98, arrayLength: 13)]
	public static partial Span<FishingControlPrompt> FishingControlPrompts { get; set; }

	[GameVariable(0x7E1360)]
	public static partial ref World.Actor FishingMarqueePanel { get; }

	[GameVariable(0x937F88, isPointer: true)]
	public static partial ref FishingEquipmentMenuData CurrentFishingEquipmentMenu { get; }
}
