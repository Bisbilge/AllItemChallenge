using System.Collections.Generic;
using System.Linq;
using Terraria.ID;

namespace AllItemsChallenge;

/// <summary>World-generated materials and other sources the game does not expose as data; maintained by hand.</summary>
public static class NaturalSources
{
	/// <summary>Alternate forms of one item, mapped to the form that is tracked.</summary>
	static readonly Dictionary<int, int> Aliases = new() {
		[ItemID.Shellphone] = ItemID.ShellphoneDummy, [ItemID.ShellphoneSpawn] = ItemID.ShellphoneDummy,
		[ItemID.ShellphoneOcean] = ItemID.ShellphoneDummy, [ItemID.ShellphoneHell] = ItemID.ShellphoneDummy,
		[ItemID.ClosedVoidBag] = ItemID.VoidLens, [ItemID.UncumberingStone] = ItemID.EncumberingStone,
		[ItemID.RubblemakerMedium] = ItemID.RubblemakerSmall, [ItemID.RubblemakerLarge] = ItemID.RubblemakerSmall,
		[ItemID.DontHurtCrittersBookInactive] = ItemID.DontHurtCrittersBook,
		[ItemID.DontHurtNatureBookInactive] = ItemID.DontHurtNatureBook,
		[ItemID.DontHurtComboBookInactive] = ItemID.DontHurtComboBook,
#if VANILLA
		[ItemID.OldStyleParkourBookInactive] = ItemID.OldStyleParkourBook, [ItemID.HeroicisWingsInactive] = ItemID.HeroicisWings,
		[ItemID.AmmoCyclerFullInv] = ItemID.AmmoCycler4, [ItemID.AmmoCyclerRandom] = ItemID.AmmoCycler4,
		[ItemID.AmmoCyclerNoCycle] = ItemID.AmmoCycler4,
#endif
	};

	/// <summary>Consumed the moment they are touched, or no longer in the game: can never be owned.</summary>
	static readonly HashSet<int> NotCollectible = new() {
		ItemID.Heart, ItemID.Star, ItemID.CandyApple, ItemID.SoulCake, ItemID.CandyCane, ItemID.SugarPlum,
		ItemID.NebulaPickup1, ItemID.NebulaPickup2, ItemID.NebulaPickup3, ItemID.DD2EnergyCrystal, ItemID.ManaCloakStar,
		ItemID.JungleKeyMold, ItemID.CorruptionKeyMold, ItemID.CrimsonKeyMold, ItemID.HallowedKeyMold, ItemID.FrozenKeyMold,
		ItemID.LesserRestorationPotion,
#if VANILLA
		// Menu icons, not items.
		ItemID.DemonAltarIcon, ItemID.CrimsonAltarIcon,
#endif
	};

	static readonly string[] DeveloperSets = {
		"Reds", "Cenxs", "Crownos", "Wills", "Jims", "Aarons", "DTowns", "BejeweledValkyrie", "ValkyrieYoyo", "Yoraiz0r", "Skiphs",
		"Lokis", "Arkhalis", "Leinfors", "Ghostar", "Safeman", "FoodBarbarian", "GroxTheGreat",
		"ChickenBones", "Kazzymodus", "Lunas"
	};

	public static int Canonical(int type) => Aliases.GetValueOrDefault(type, type);

	public static bool IsCollectible(int type) => !NotCollectible.Contains(type) && !Aliases.ContainsKey(type);

	static void Add(string key, Stage stage, params int[] items)
	{
		foreach (int item in items)
			CodexDatabase.Add(item, new ItemSource { Kind = SourceKind.Natural, Name = key, Stage = stage, Chance = 1f });
	}

	public static Stage FishingStage(int item, Stage fallback) => item switch {
		ItemID.DungeonFishingCrate or ItemID.AlchemyTable => Stage.Skeletron,
		// Lava fishing needs hellstone gear.
		ItemID.LavaCrate or ItemID.ObsidianSwordfish or ItemID.FlarefinKoi or ItemID.Obsidifish => Later(Stage.EvilBoss, fallback),
		_ => fallback
	};

	/// <summary>Lock boxes need a key that only the Dungeon provides.</summary>
	public static Stage ContainerStage(int item) =>
		item is ItemID.LockBox or ItemID.ObsidianLockbox ? Stage.Skeletron : Stage.PreBoss;

	static Stage Later(Stage a, Stage b) => a > b ? a : b;

	/// <summary>Stage of items only known from the wiki's vendor tags.</summary>
	public static Stage VendorStage(int item, Stage fallback) => item switch {
		ItemID.PaintingCastleMarsberg or ItemID.PaintingMartiaLisa or ItemID.PaintingTheTruthIsUpThere => Stage.Golem,
		ItemID.MoonLordPainting => Stage.MoonLord,
		_ => fallback
	};

	public static void Register()
	{
		RegisterMaterials();
		RegisterStructures();
		RegisterByName();

		Add("Coins", Stage.PreBoss, ItemID.CopperCoin, ItemID.SilverCoin, ItemID.GoldCoin, ItemID.PlatinumCoin);
		Add("Sky", Stage.PreBoss, ItemID.FallenStar);
		Add("Bucket", Stage.PreBoss, ItemID.WaterBucket, ItemID.LavaBucket, ItemID.HoneyBucket);
		Add("Extract", Stage.PreBoss, ItemID.AmberMosquito, ItemID.FossilOre);
		Add("Death", Stage.PreBoss, ItemID.Tombstone, ItemID.GraveMarker, ItemID.CrossGraveMarker, ItemID.Headstone, ItemID.Gravestone,
			ItemID.Obelisk, ItemID.RichGravestone1, ItemID.RichGravestone2, ItemID.RichGravestone3, ItemID.RichGravestone4, ItemID.RichGravestone5);
		Add("Orb", Stage.PreBoss, ItemID.Musket, ItemID.ShadowOrb, ItemID.Vilethorn, ItemID.BallOHurt, ItemID.BandofStarpower,
			ItemID.TheUndertaker, ItemID.CrimsonHeart, ItemID.PanicNecklace, ItemID.TheRottedFork, ItemID.CrimsonRod);
		foreach (int item in new[] { ItemID.GoldfishTrophy, ItemID.BunnyfishTrophy, ItemID.SwordfishTrophy, ItemID.SharkteethTrophy,
			ItemID.LavaAbsorbantSponge, ItemID.HoneyAbsorbantSponge })
			CodexDatabase.Add(item, new ItemSource { Kind = SourceKind.Angler });

		// Luminite bricks change with the moon phase they are shimmered under.
		foreach (int brick in new[] { ItemID.LunarRustBrick, ItemID.DarkCelestialBrick, ItemID.AstraBrick, ItemID.CosmicEmberBrick,
			ItemID.CryocoreBrick, ItemID.MercuryBrick, ItemID.StarRoyaleBrick, ItemID.HeavenforgeBrick })
			AddMoonLordShimmer(ItemID.LunarBrick, brick);
		AddMoonLordShimmer(ItemID.RodofDiscord, ItemID.RodOfHarmony);
		AddMoonLordShimmer(ItemID.Clentaminator, ItemID.Clentaminator2);
	}

	static void AddMoonLordShimmer(int from, int to)
	{
		if (CodexDatabase.Get(to).Sources.All(s => s.Kind != SourceKind.Shimmer))
			CodexDatabase.Add(to, new ItemSource { Kind = SourceKind.Shimmer, RequiredItem = from,
				Name = Terraria.Lang.GetItemNameValue(from), Stage = Stage.MoonLord });
	}

	static void RegisterMaterials()
	{
		Add("Mine", Stage.PreBoss, ItemID.DirtBlock, ItemID.StoneBlock, ItemID.MudBlock, ItemID.ClayBlock, ItemID.SandBlock, ItemID.AshBlock,
			ItemID.SnowBlock, ItemID.IceBlock, ItemID.EbonstoneBlock, ItemID.CrimstoneBlock, ItemID.EbonsandBlock, ItemID.CrimsandBlock,
			ItemID.PurpleIceBlock, ItemID.RedIceBlock, ItemID.SiltBlock, ItemID.SlushBlock, ItemID.Granite, ItemID.Marble,
			ItemID.Sandstone, ItemID.HardenedSand, ItemID.DesertFossil, ItemID.Hive, ItemID.HoneyBlock, ItemID.Cloud, ItemID.RainCloud,
			ItemID.CopperOre, ItemID.TinOre, ItemID.IronOre, ItemID.LeadOre, ItemID.SilverOre, ItemID.TungstenOre, ItemID.GoldOre,
			ItemID.PlatinumOre, ItemID.DemoniteOre, ItemID.CrimtaneOre, ItemID.Obsidian, ItemID.Amethyst, ItemID.Topaz, ItemID.Sapphire,
			ItemID.Emerald, ItemID.Ruby, ItemID.Diamond, ItemID.Amber, ItemID.GeyserTrap, ItemID.DartTrap,
			ItemID.CorruptHardenedSand, ItemID.CrimsonHardenedSand, ItemID.CorruptSandstone, ItemID.CrimsonSandstone,
			ItemID.SpiderWallUnsafe, ItemID.SandstoneWallUnsafe, ItemID.HardenedSandWallUnsafe);
		// Meteorite falls once an orb or heart is broken; hellstone needs the pickaxe made from that boss' ore.
		Add("Meteorite", Stage.EvilBoss, ItemID.Meteorite);
		Add("Mine", Stage.EvilBoss, ItemID.Hellstone);
		Add("Mine", Stage.WallOfFlesh, ItemID.PearlstoneBlock, ItemID.PearlsandBlock, ItemID.PinkIceBlock, ItemID.CobaltOre, ItemID.PalladiumOre,
			ItemID.HallowHardenedSand, ItemID.HallowSandstone, ItemID.MythrilOre, ItemID.OrichalcumOre, ItemID.AdamantiteOre, ItemID.TitaniumOre);
		Add("Mine", Stage.SkeletronPrime, ItemID.ChlorophyteOre);

		Add("Chop", Stage.PreBoss, ItemID.Wood, ItemID.Ebonwood, ItemID.Shadewood, ItemID.RichMahogany, ItemID.BorealWood, ItemID.PalmWood,
			ItemID.AshWood, ItemID.Acorn, ItemID.Cactus);
		Add("Chop", Stage.WallOfFlesh, ItemID.Pearlwood);

		Add("Plant", Stage.PreBoss, ItemID.Mushroom, ItemID.VileMushroom, ItemID.ViciousMushroom, ItemID.GlowingMushroom, ItemID.JungleSpores,
			ItemID.JungleRose, ItemID.NaturesGift, ItemID.Daybloom, ItemID.Moonglow, ItemID.Blinkroot, ItemID.Deathweed, ItemID.Waterleaf,
			ItemID.Fireblossom, ItemID.Shiverthorn, ItemID.TealMushroom, ItemID.GreenMushroom, ItemID.SkyBlueFlower, ItemID.YellowMarigold,
			ItemID.BlueBerries, ItemID.LimeKelp, ItemID.PinkPricklyPear, ItemID.OrangeBloodroot, ItemID.StrangePlant1, ItemID.StrangePlant2,
			ItemID.StrangePlant3, ItemID.StrangePlant4, ItemID.Pumpkin, ItemID.MagicalPumpkinSeed, ItemID.Hay, ItemID.VineRope, ItemID.Seed);
		Add("Plant", Stage.Twins, ItemID.LifeFruit);

		Add("Gather", Stage.PreBoss, ItemID.LifeCrystal, ItemID.Cobweb, ItemID.Coral, ItemID.Seashell, ItemID.Starfish, ItemID.JunoniaShell,
			ItemID.LightningWhelkShell, ItemID.TulipShell, ItemID.LavaMoss, ItemID.KryptonMoss, ItemID.XenonMoss, ItemID.ArgonMoss,
			ItemID.GreenMoss, ItemID.BrownMoss, ItemID.RedMoss, ItemID.BlueMoss, ItemID.PurpleMoss, ItemID.ShimmerBlock, ItemID.VioletMoss, ItemID.RainbowMoss, ItemID.GlowTulip, ItemID.DirtiestBlock, ItemID.EnchantedSword, ItemID.Terragrim,
			ItemID.BlueJellyfish, ItemID.PinkJellyfish);
		Add("Gather", Stage.WallOfFlesh, ItemID.CrystalShard, ItemID.QueenSlimeCrystal, ItemID.GreenJellyfish);
	}

	static void RegisterStructures()
	{
		Add("Dungeon", Stage.Skeletron, ItemID.BlueBrick, ItemID.GreenBrick, ItemID.PinkBrick, ItemID.Spike, ItemID.WaterBolt, ItemID.Book,
			ItemID.ChainLantern, ItemID.BrassLantern, ItemID.CagedLantern, ItemID.CarriageLantern, ItemID.AlchemyLantern,
			ItemID.DiablostLamp, ItemID.OilRagSconse, ItemID.DungeonDoor, ItemID.Catacomb, ItemID.WallSkeleton, ItemID.HangingSkeleton,
			ItemID.GothicChair, ItemID.GothicTable, ItemID.GothicWorkBench, ItemID.GothicBookcase, ItemID.DungeonClockBlue,
			ItemID.DungeonClockGreen, ItemID.DungeonClockPink, ItemID.MarchingBonesBanner, ItemID.NecromanticSign,
			ItemID.RustedCompanyStandard, ItemID.RaggedBrotherhoodSigil, ItemID.MoltenLegionFlag, ItemID.DiabolicSigil,
			ItemID.BloodMoonRising, ItemID.TheHangedMan, ItemID.GloryoftheFire, ItemID.BoneWarp, ItemID.SkellingtonJSkellingsworth,
			ItemID.TheCursedMan, ItemID.TheEyeSeestheEnd, ItemID.SomethingEvilisWatchingYou, ItemID.TheTwinsHaveAwoken,
			ItemID.TheScreamer, ItemID.GoblinsPlayingPoker, ItemID.Dryadisque, ItemID.Sunflowers, ItemID.TerrarianGothic, ItemID.Impact,
			ItemID.PoweredbyBirds, ItemID.TheDestroyer, ItemID.ThePersistencyofEyes, ItemID.UnicornCrossingtheHallows, ItemID.GreatWave,
			ItemID.StarryNight, ItemID.GuidePicasso, ItemID.TheGuardiansGaze, ItemID.FatherofSomeone, ItemID.NurseLisa,
			ItemID.BlueBrickWallUnsafe, ItemID.BlueSlabWallUnsafe, ItemID.BlueTiledWallUnsafe, ItemID.PinkBrickWallUnsafe,
			ItemID.PinkSlabWallUnsafe, ItemID.PinkTiledWallUnsafe, ItemID.GreenBrickWallUnsafe, ItemID.GreenSlabWallUnsafe,
			ItemID.GreenTiledWallUnsafe);

		Add("Underworld", Stage.PreBoss, ItemID.Hellforge, ItemID.HellboundBanner, ItemID.HellHammerBanner, ItemID.HelltowerBanner,
			ItemID.LostHopesofManBanner, ItemID.ObsidianWatcherBanner, ItemID.LavaEruptsBanner);
		Add("SkyIsland", Stage.PreBoss, ItemID.SunplateBlock, ItemID.DiscWall, ItemID.WorldBanner, ItemID.SunBanner, ItemID.GravityBanner);
		Add("Furniture", Stage.PreBoss, ItemID.GoldChest, ItemID.IvyChest, ItemID.IceChest, ItemID.WaterChest, ItemID.WebCoveredChest,
			ItemID.DeadMansChest, ItemID.AnkhBanner, ItemID.SnakeBanner, ItemID.OmegaBanner);
		Add("Underworld", Stage.Skeletron, ItemID.ShadowChest);

		Add("Temple", Stage.Plantera, ItemID.LihzahrdDoor, ItemID.LihzahrdChest, ItemID.LihzahrdChair, ItemID.LihzahrdTable,
			ItemID.LihzahrdWorkBench, ItemID.LihzahrdPressurePlate, ItemID.LihzahrdStatue, ItemID.LihzahrdWatcherStatue,
			ItemID.LihzahrdGuardianStatue);
		// Breaking these takes the Picksaw.
		Add("Temple", Stage.Golem, ItemID.LihzahrdBrick, ItemID.LihzahrdWallUnsafe, ItemID.WoodenSpike, ItemID.LihzahrdAltar,
			ItemID.SuperDartTrap, ItemID.FlameTrap, ItemID.SpikyBallTrap, ItemID.SpearTrap);

		Add("Cabin", Stage.PreBoss, ItemID.Waldo, ItemID.Darkness, ItemID.DarkSoulReaper, ItemID.Land, ItemID.TrappedGhost, ItemID.DemonsEye,
			ItemID.FindingGold, ItemID.AmericanExplosive, ItemID.Discover, ItemID.HandEarth, ItemID.OldMiner, ItemID.Skelehead,
			ItemID.FacingtheCerebralMastermind, ItemID.LakeofFire, ItemID.TrioSuperHeroes, ItemID.ImpFace, ItemID.OminousPresence,
			ItemID.ShiningMoon, ItemID.LivingGore, ItemID.FlowingMagma, ItemID.TheCreationoftheGuide, ItemID.TheMerchant,
			ItemID.CrownoDevoursHisLunch, ItemID.RareEnchantment, ItemID.GloriousNight, ItemID.AndrewSphinx, ItemID.WatchfulAntlion,
			ItemID.BurningSpirit, ItemID.JawsOfDeath, ItemID.TheSandsOfSlime, ItemID.SnakesIHateSnakes, ItemID.LifeAboveTheSand,
			ItemID.Oasis, ItemID.PrehistoryPreserved, ItemID.AncientTablet, ItemID.Uluru, ItemID.VisitingThePyramids, ItemID.BandageBoy,
			ItemID.DivineEye, ItemID.Outcast, ItemID.FairyGuides, ItemID.AHorribleNightforAlchemy, ItemID.MorningHunt,
			ItemID.SufficientlyAdvanced, ItemID.StrangeGrowth, ItemID.HappyLittleTree, ItemID.StrangeDeadFellows, ItemID.Secrets,
			ItemID.Bioluminescence, ItemID.Wildflowers, ItemID.VikingVoyage, ItemID.Bifrost, ItemID.Heartlands, ItemID.ForestTroll,
			ItemID.AuroraBorealis);
	}

	/// <summary>Large families of items that follow a naming pattern.</summary>
	static void RegisterByName()
	{
		for (int type = 1; type < ItemID.Count; type++) {
			ItemEntry entry = CodexDatabase.Get(type);
			if (entry.Sources.Count > 0 || !ItemID.Search.TryGetName(type, out string name))
				continue;
			if (name.StartsWith("MusicBox") && name != "MusicBox")
				Add("MusicBox", MusicStage(name), type);
			else if (DeveloperSets.Any(name.StartsWith))
				// Rare extra from the treasure bags of hardmode bosses.
				Add("DevSet", Stage.QueenSlime, type);
			else if (entry.Recipes.Count > 0)
				continue;
			else if (name.StartsWith("BlueDungeon") || name.StartsWith("GreenDungeon") || name.StartsWith("PinkDungeon"))
				Add("Dungeon", Stage.Skeletron, type);
			else if (name.StartsWith("Obsidian"))
				Add("Underworld", Stage.PreBoss, type);
			else if (name.EndsWith("Statue"))
				Add("Statue", Stage.PreBoss, type);
		}
	}

	/// <summary>A track can be recorded once its boss or event can be started; the box itself is sold by the Wizard.</summary>
	static Stage MusicStage(string name) => name switch {
		"MusicBoxQueenSlime" => Stage.QueenSlime,
		"MusicBoxEclipse" => Stage.Twins,
		"MusicBoxPlantera" or "MusicBoxOWPlantera" => Stage.SkeletronPrime,
		"MusicBoxTemple" or "MusicBoxBoss4" or "MusicBoxPumpkinMoon" or "MusicBoxFrostMoon" => Stage.Plantera,
		"MusicBoxMartians" => Stage.Golem,
		"MusicBoxDukeFishron" => Stage.DukeFishron,
		"MusicBoxEmpressOfLight" => Stage.EmpressOfLight,
		"MusicBoxTowers" or "MusicBoxOWTowers" => Stage.LunaticCultist,
		"MusicBoxLunarBoss" or "MusicBoxOWMoonLord" => Stage.MoonLord,
		_ => Stage.WallOfFlesh
	};
}
