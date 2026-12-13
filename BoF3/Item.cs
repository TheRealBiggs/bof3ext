using System;

using BoF3Ext.Generators;

namespace BoF3;


public static partial class Item {
	public enum ItemType : byte {
		Item,
		Weapon,
		Armour,
		Accessory,
		KeyItem
	};

	public enum InventoryType : byte {
		Inventory,
		Equipment
	}

	public enum ItemId : byte {
		Nothing,
		GreenApple,
		Bread,
		HealingHerb,
		Vitamin,
		Multivitamin,
		Vitamins,
		WisdomSeed,
		WisdomFruit,
		CrocTear,
		Antidote,
		EyeDrops,
		TheMochi,
		Panacea,
		Ammonia,
		MoonTears,
		Dynamite,
		WeatherVane,
		Taser,
		Belladonna,
		Ginseng,
		Firecracker,
		Icicle,
		Napalm,
		Molotov,
		LifeShard,
		MagicShard,
		PowerFood,
		Protein,
		SwallowEye,
		FishHead,
		Moxa,
		Hourglass,
		IvoryDice,
		Plate,
		ShalySeed,
		Vinegar,
		RustedMetal,
		Gems,
		BeefJerky,
		Cheese,
		Berries,
		Mandrake,
		ClayVase,
		Marbles,
		MoldyVase,
		DirtyRags,
		TeaCup,
		Beads,
		RareBook,
		OldPainting,
		MyriaIcon,
		LadonIcon,
		Lithograph,
		DragonTear,
		RiceBall,
		JellyFish,
		Pirana,
		Puffer,
		Trout,
		RainbowTrout,
		RedCatfish,
		Bass,
		MartianSquid,
		BlackBass,
		Barandy,
		ManOWar,
		FlyingFish,
		Blowfish,
		SeaBream,
		SeaBass,
		BlackPorgy,
		Octopus,
		Angler,
		DevilFish,
		SpearFish,
		Whale,
		Mackerel,
		PartA,
		PartB,
		PartC,
		PartD,
		PartE,
		PartF,
		PartG,
		PartH,
		Horseradish,
		FaerieTiara,
		SkillInk,
		FlowerJewel,
		RakdaMeat,
		WaterJug
	}

	public enum WeaponId : byte {
		Nothing,
		Dagger,
		BallockKnife,
		BronzeSword,
		BroadSword,
		SilverKnife,
		Scramasax,
		MoonSword,
		Claymore,
		FlareSword,
		FeatherSword,
		RoyalDagger,
		Baselard,
		DeadlyBlade,
		HeavyDagger,
		Ascension,
		HeatShotel,
		Barbarossa,
		PiercingEdge,
		Demonsbane,
		DamascusSword,
		SeekingSword,
		DragonBlade,
		HolyAvenger,
		RoyalSword,
		GookingSword,
		AshurasSword,
		HiddenDagger,
		BentSword,
		PointedStick,
		OakenStick,
		Mace,
		MagicianRod,
		QuarterStaff,
		Windcutter,
		RubyScepter,
		LacquerStaff,
		BerylRod,
		ThunderRod,
		BlessedStaff,
		Ouroboros,
		Spear,
		LongSpear,
		Halberd,
		RoodSpear,
		FlameSpear,
		FlyingSpear,
		PiercingPike,
		Gigantess,
		GaleJavelin,
		IceHalberd,
		AriesSpear,
		Gunginir,
		DragonSpear,
		RufadsSpear,
		Claws,
		Rippers,
		SpikedClaws,
		FlameTalons,
		TigerClaws,
		RaptorClaws,
		RockBreaker,
		BrassClaws,
		DeathClaws,
		Dragonfang,
		ThievesKnife,
		Katzbalger,
		Slicer,
		LifeStealer,
		MeltedBlade,
		Ammo,
		FlameChrysm,
		IceChrysm,
		ShotgunShell,
		SleepShells,
		HeShells,
		FlashShells,
		HomingBomb,
		ApShells,
		GasShells,
		AtomicBomb,
		Ghostbuster,
		BeastSpear
	}

	public enum ArmourId : byte {
		Nothing,
		Clothing,
		LeatherArmor,
		WaistCloth,
		RangerGarb,
		LeatherApron,
		MagesRobes,
		Cuirass,
		BreastPlate,
		ChainCap,
		ScaleMail,
		CrepeCape,
		AsbestosArmor,
		MithrilArmor,
		LightClothing,
		MagmaArmor,
		SilverMail,
		RobeOfWind,
		AmberBplate,
		PhantomDress,
		BlizzardMail,
		LacquerArmor,
		SagesFrock,
		DamascusMail,
		HolyRobe,
		BurglarGarb,
		RoyalArmor,
		ForceArmor,
		GideonsGarb,
		DianasDress,
		DragonArmor,
		LifeArmor,
		MistArmor,
		Bandana,
		Hairband,
		BrassHelm,
		IronHelm,
		KnightsHelm,
		GlassDomino,
		MithrilHelm,
		Laurel,
		GoldHairpin,
		PlatinumHelm,
		UvGlasses,
		TigersCap,
		SunMask,
		LacquerHelm,
		SilverTiara,
		DivineHelm,
		DragonHelm,
		Bracers,
		ClothShield,
		Gauntlet,
		BronzeShield,
		Buckler,
		MithrilShield,
		SteelGauntlets,
		FlameShield,
		KiteShield,
		IceShield,
		SpikedGauntlets,
		LacquerShield,
		Protectors,
		GiantShield,
		MindShield,
		DragonShield,
		AriesGloves,
		ManlyClothes
	}

	public enum AccessoryId : byte {
		Nothing,
		TitanBelt,
		HighBoots,
		SpeedBoots,
		WisdomRing,
		LionsBelt,
		DreamRing,
		MidasStone,
		BalanceRing,
		BatAmulet,
		RingOfIce,
		RingOfFire,
		ThunderRing,
		Talisman,
		DiamondRing,
		LifeSandals,
		LightBangle,
		BarrierRing,
		HawksRing,
		ArtemisCap,
		BellCollar,
		HolyMantle,
		CupidsLyre,
		IvoryCharm,
		SoulGem,
		ShamansRing,
		SpiritRing,
		Coupons,
		Worm,
		Spirit,
		Caro,
		HeavyCaro,
		Toad,
		BabyFrog,
		Frog,
		FatFrog,
		OldPopper,
		Popper,
		Top,
		Dogwalker,
		Sinker,
		Float,
		Hanger,
		DeepDiver,
		Coin,
		DingFrog,
		WoodenRod,
		BambooRod,
		DeluxeRod,
		AnglingRod,
		Spanner,
		MastersRod
	}

	public enum KeyItemId : byte {
		Nothing,
		Flier,
		Wallet,
		Egg,
		Passport,
		GuildLetter,
		IdCard,
		GuildBadge,
		SystemDisk,
		Memo,
		SeaCharts,
		Key,
		CardKeyA,
		CardKeyB,
		OldPassport,
		FountainPen,
	};


	public struct ItemBase {
		public Array16<byte> Name;
	}

	[CompositeStruct(nameof(@base))]
	public partial struct EquipmentBase {
		ItemBase @base;

		public byte EquipFlags;
		public byte Flags;
		public byte IconId;
	}

	[CompositeStruct(nameof(@base))]
	public partial struct AccessoryData {
		EquipmentBase @base;

		public byte Weight;
		public ushort DescriptionId;
		public ushort Price;
	}


	[GameFunction(0x590AB0)]
	public static partial void GetNewStats(byte characterId, nint equipment, ref byte colours, ref ushort stats);

	[GameFunction(0x5918E0)]
	public static partial bool HaveKeyItem(KeyItemId id);

	[GameFunction(0x5919B0)]
	public static partial ushort GetItemCount(ItemType type, byte id, InventoryType invType);


	[GameVariable(0x658450, arrayLength: 128)]
	public static partial Span<AccessoryData> AccessoryDatas { get; set; }


	public static ushort GetItemCount(ItemId id, InventoryType invType)
		=> GetItemCount(ItemType.Item, (byte)id, invType);

	public static ushort GetItemCount(WeaponId id, InventoryType invType)
		=> GetItemCount(ItemType.Weapon, (byte)id, invType);

	public static ushort GetItemCount(ArmourId id, InventoryType invType)
		=> GetItemCount(ItemType.Armour, (byte)id, invType);

	public static ushort GetItemCount(AccessoryId id, InventoryType invType)
		=> GetItemCount(ItemType.Accessory, (byte)id, invType);

	public static ushort GetItemCount(KeyItemId id, InventoryType invType)
		=> GetItemCount(ItemType.KeyItem, (byte)id, invType);
}