using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;

namespace AllItemChallenge;

/// <summary>Progression order. An item's stage is the latest boss you must reach to be able to get it.</summary>
public enum Stage
{
	PreBoss, KingSlime, EyeOfCthulhu, EvilBoss, QueenBee, Skeletron, Deerclops, WallOfFlesh,
	QueenSlime, Twins, Destroyer, SkeletronPrime, Plantera, Golem, DukeFishron, EmpressOfLight,
	LunaticCultist, MoonLord, Other
}

public static class Stages
{
	public const int Count = (int)Stage.Other + 1;

	/// <summary>NPC whose map head represents the stage (0 = none).</summary>
	public static readonly int[] IconNpc = {
		0, NPCID.KingSlime, NPCID.EyeofCthulhu, NPCID.EaterofWorldsHead, NPCID.QueenBee, NPCID.SkeletronHead,
		NPCID.Deerclops, NPCID.WallofFlesh, NPCID.QueenSlimeBoss, NPCID.Retinazer, NPCID.TheDestroyer,
		NPCID.SkeletronPrime, NPCID.Plantera, NPCID.GolemHead, NPCID.DukeFishron, NPCID.HallowBoss,
		NPCID.CultistBoss, NPCID.MoonLordHead, 0
	};

	public static readonly Dictionary<int, Stage> Bosses = new() {
		[NPCID.KingSlime] = Stage.KingSlime,
		[NPCID.EyeofCthulhu] = Stage.EyeOfCthulhu,
		[NPCID.EaterofWorldsHead] = Stage.EvilBoss, [NPCID.EaterofWorldsBody] = Stage.EvilBoss, [NPCID.EaterofWorldsTail] = Stage.EvilBoss,
		[NPCID.BrainofCthulhu] = Stage.EvilBoss, [NPCID.Creeper] = Stage.EvilBoss,
		[NPCID.QueenBee] = Stage.QueenBee,
		[NPCID.SkeletronHead] = Stage.Skeletron, [NPCID.SkeletronHand] = Stage.Skeletron,
		[NPCID.Deerclops] = Stage.Deerclops,
		[NPCID.WallofFlesh] = Stage.WallOfFlesh, [NPCID.WallofFleshEye] = Stage.WallOfFlesh,
		[NPCID.QueenSlimeBoss] = Stage.QueenSlime,
		[NPCID.Retinazer] = Stage.Twins, [NPCID.Spazmatism] = Stage.Twins,
		[NPCID.TheDestroyer] = Stage.Destroyer,
		[NPCID.SkeletronPrime] = Stage.SkeletronPrime,
		[NPCID.Plantera] = Stage.Plantera,
		[NPCID.Golem] = Stage.Golem, [NPCID.GolemHead] = Stage.Golem,
		[NPCID.DukeFishron] = Stage.DukeFishron,
		[NPCID.HallowBoss] = Stage.EmpressOfLight,
		[NPCID.CultistBoss] = Stage.LunaticCultist,
		[NPCID.MoonLordCore] = Stage.MoonLord, [NPCID.MoonLordHead] = Stage.MoonLord, [NPCID.MoonLordHand] = Stage.MoonLord,
	};

	/// <summary>Whether killing this NPC means a boss was beaten, as opposed to one of its parts.</summary>
	public static bool IsBossKill(int type) => Bosses.ContainsKey(type) && type is not (NPCID.Creeper or NPCID.SkeletronHand
		or NPCID.WallofFleshEye or NPCID.GolemHead or NPCID.MoonLordHead or NPCID.MoonLordHand);

	/// <summary>Enemies and town NPCs whose stage does not follow from their biome or hardmode flag.</summary>
	static readonly Dictionary<int, Stage> Npcs = new() {
		[NPCID.MeteorHead] = Stage.EvilBoss,
		[NPCID.DD2DarkMageT1] = Stage.EvilBoss, [NPCID.DD2DarkMageT3] = Stage.Golem,
		[NPCID.DD2OgreT2] = Stage.Twins, [NPCID.DD2OgreT3] = Stage.Golem, [NPCID.DD2Betsy] = Stage.Golem,
		[NPCID.RedDevil] = Stage.Twins, [NPCID.Lavabat] = Stage.Twins,
		[NPCID.Mothron] = Stage.Plantera, [NPCID.Butcher] = Stage.Plantera, [NPCID.DeadlySphere] = Stage.Plantera,
		[NPCID.DrManFly] = Stage.Plantera, [NPCID.Nailhead] = Stage.Plantera, [NPCID.Psycho] = Stage.Plantera,
		// Town NPCs: the point at which they can move in.
		[NPCID.Dryad] = Stage.EyeOfCthulhu, [NPCID.Clothier] = Stage.Skeletron, [NPCID.Mechanic] = Stage.Skeletron,
		[NPCID.WitchDoctor] = Stage.QueenBee, [NPCID.DD2Bartender] = Stage.EvilBoss,
		[NPCID.Wizard] = Stage.WallOfFlesh, [NPCID.Truffle] = Stage.WallOfFlesh, [NPCID.Pirate] = Stage.WallOfFlesh,
		[NPCID.TaxCollector] = Stage.WallOfFlesh, [NPCID.SantaClaus] = Stage.WallOfFlesh,
		[NPCID.Steampunker] = Stage.Twins, [NPCID.Cyborg] = Stage.Plantera, [NPCID.Princess] = Stage.Plantera,
	};

	static readonly (string Environment, Stage Pre, Stage Hard)[] Environments = {
		("Lunar Events", Stage.LunaticCultist, Stage.LunaticCultist),
		("Martian Madness", Stage.Golem, Stage.Golem),
		("Pumpkin Moon", Stage.Plantera, Stage.Plantera),
		("Frost Moon", Stage.Plantera, Stage.Plantera),
		("Jungle Temple", Stage.Plantera, Stage.Plantera),
		("Solar Eclipse", Stage.Twins, Stage.Twins),
		("Dungeon entrance", Stage.LunaticCultist, Stage.LunaticCultist),
		("Dungeon", Stage.Skeletron, Stage.Plantera),
	};

	public static Stage OfNpc(int netId)
	{
		int type = NPCID.FromNetId(netId);
		if (Bosses.TryGetValue(type, out Stage stage) || Npcs.TryGetValue(type, out stage))
			return stage;
		if (type >= NPCID.Count)
			return Stage.Other;

		WikiData.Npc info = WikiData.FindNpc(netId);
		if (info == null)
			return Stage.PreBoss;
		if (info.Environment.StartsWith("Old One")) {
			string name = NPCID.Search.GetName(type);
			return name.EndsWith("T3") ? Stage.Golem : name.EndsWith("T2") ? Stage.Twins
				: info.Hardmode ? Stage.Twins : Stage.EvilBoss;
		}
		foreach (var (environment, pre, hard) in Environments)
			if (info.Environment.StartsWith(environment))
				return info.Hardmode ? hard : pre;
		return info.Hardmode ? Stage.WallOfFlesh : Stage.PreBoss;
	}

#if VANILLA
	public static void Unload() { }
#else
	static Dictionary<Condition, Stage> _conditions;

	static Dictionary<Condition, Stage> Conditions => _conditions ??= new() {
		[Condition.Hardmode] = Stage.WallOfFlesh,
		[Condition.SmashedShadowOrb] = Stage.PreBoss,
		[Condition.DownedKingSlime] = Stage.KingSlime,
		[Condition.DownedEyeOfCthulhu] = Stage.EyeOfCthulhu,
		[Condition.DownedEarlygameBoss] = Stage.EyeOfCthulhu,
		[Condition.DownedEowOrBoc] = Stage.EvilBoss,
		[Condition.DownedEaterOfWorlds] = Stage.EvilBoss,
		[Condition.DownedBrainOfCthulhu] = Stage.EvilBoss,
		[Condition.DownedQueenBee] = Stage.QueenBee,
		[Condition.DownedSkeletron] = Stage.Skeletron,
		[Condition.DownedDeerclops] = Stage.Deerclops,
		[Condition.DownedQueenSlime] = Stage.QueenSlime,
		[Condition.DownedMechBossAny] = Stage.Twins,
		[Condition.DownedTwins] = Stage.Twins,
		[Condition.DownedDestroyer] = Stage.Destroyer,
		[Condition.DownedSkeletronPrime] = Stage.SkeletronPrime,
		[Condition.DownedMechBossAll] = Stage.SkeletronPrime,
		[Condition.DownedPlantera] = Stage.Plantera,
		[Condition.DownedGolem] = Stage.Golem,
		[Condition.DownedDukeFishron] = Stage.DukeFishron,
		[Condition.DownedEmpressOfLight] = Stage.EmpressOfLight,
		[Condition.DownedMourningWood] = Stage.Plantera, [Condition.DownedPumpking] = Stage.Plantera,
		[Condition.DownedEverscream] = Stage.Plantera, [Condition.DownedSantaNK1] = Stage.Plantera, [Condition.DownedIceQueen] = Stage.Plantera,
		[Condition.DownedCultist] = Stage.LunaticCultist,
		[Condition.DownedSolarPillar] = Stage.LunaticCultist, [Condition.DownedVortexPillar] = Stage.LunaticCultist,
		[Condition.DownedNebulaPillar] = Stage.LunaticCultist, [Condition.DownedStardustPillar] = Stage.LunaticCultist,
		[Condition.DownedMoonLord] = Stage.MoonLord,
		[Condition.DownedClown] = Stage.WallOfFlesh, [Condition.DownedPirates] = Stage.WallOfFlesh, [Condition.DownedFrostLegion] = Stage.WallOfFlesh,
		[Condition.DownedMartians] = Stage.Golem,
		[Condition.DownedOldOnesArmyAny] = Stage.EvilBoss, [Condition.DownedOldOnesArmyT1] = Stage.EvilBoss,
		[Condition.DownedOldOnesArmyT2] = Stage.Twins, [Condition.DownedOldOnesArmyT3] = Stage.Golem,
		[Condition.InHallow] = Stage.WallOfFlesh,
		[Condition.InDungeon] = Stage.Skeletron,
		[Condition.InLihzhardTemple] = Stage.Plantera,
		[Condition.Eclipse] = Stage.Twins,
	};

	public static Stage OfCondition(Condition condition) => Conditions.GetValueOrDefault(condition, Stage.PreBoss);

	public static void Unload() => _conditions = null;
#endif

	/// <summary>Drop conditions have no shared registry, so they are matched by their type name.</summary>
	public static Stage OfDropCondition(string typeName) => typeName switch {
		"YoyoCascade" => Stage.Skeletron,
		"IsHardmode" or "MechanicalBossesDummyCondition" or "SoulOfLight" or "SoulOfNight" or "LivingFlames" or "PirateMap" or "HallowKeyCondition"
			or "JungleKeyCondition" or "CorruptKeyCondition" or "CrimsonKeyCondition" or "FrozenKeyCondition"
			or "DesertKeyCondition" or "YoyosAmarok" or "YoyosHelFire" => Stage.WallOfFlesh,
		"BeatAnyMechBoss" or "YoyosYelets" => Stage.Twins,
		"DownedAllMechBosses" or "MechdusaKill" => Stage.SkeletronPrime,
		"DownedPlantera" or "FirstTimeKillingPlantera" or "YoyosKraken" => Stage.Plantera,
		_ => Stage.PreBoss
	};

	/// <summary>Rules that only apply on secret world seeds.</summary>
	public static bool IsSeedOnly(string typeName) => typeName is "RemixSeed" or "RemixSeedEasymode" or "RemixSeedHardmode"
		or "TenthAnniversaryIsUp" or "DontStarveIsUp" or "DrunkWorldIsUp" or "ForTheWorthyIsUp" or "BeesSeed"
		or "NoTrapsSeed" or "ZenithSeedIsUp" or "MechdusaKill";
}
