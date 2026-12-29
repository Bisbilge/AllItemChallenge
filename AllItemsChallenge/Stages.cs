using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
#if !VANILLA
using Terraria.ModLoader;
#endif

namespace AllItemsChallenge;

/// <summary>
/// Progression order. An item's stage is the latest boss you must reach to be able to get it. The numbers leave room
/// between the game's own bosses for those of mods, see <see cref="Stages.ModBosses"/>.
/// </summary>
public enum Stage
{
	PreBoss = 0, KingSlime = 1000, EyeOfCthulhu = 2000, EvilBoss = 3000, QueenBee = 4000, Skeletron = 5000,
	Deerclops = 6000, WallOfFlesh = 7000, QueenSlime = 8000, Twins = 9000, Destroyer = 10000, SkeletronPrime = 11000,
	Plantera = 12000, Golem = 13000, DukeFishron = 14000, EmpressOfLight = 15000, LunaticCultist = 16000, MoonLord = 17000,
	Other = 18000
}

public static class Stages
{
	/// <summary>Distance between two of the game's own stages.</summary>
	const int Step = 1000;

	/// <summary>Position among the game's own stages.</summary>
	public static int Index(Stage stage) => (int)stage / Step;

	public static Stage FromIndex(int index) => (Stage)(index * Step);

	/// <summary>The last of the game's own bosses up to a stage.</summary>
	public static Stage GameStage(Stage stage) => FromIndex(Index(stage));

	/// <summary>Bosses of other mods: name (a text that follows the game's language) and an NPC for the icon.</summary>
	public static readonly Dictionary<Stage, (object Name, int Npc)> ModBosses = new();

	/// <summary>NPC whose map head represents the stage (0 = none).</summary>
	public static int NpcOf(Stage stage) => ModBosses.TryGetValue(stage, out var boss) ? boss.Npc : IconNpc[Index(stage)];

	static readonly int[] IconNpc = {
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
		or NPCID.WallofFleshEye or NPCID.GolemHead or NPCID.MoonLordHead or NPCID.MoonLordHand)
		|| type >= NPCID.Count && ContentSamples.NpcsByNetId[type].boss;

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

	/// <summary>Bosses and event enemies of other mods, placed by the Boss Checklist mod if it is installed.</summary>
	static readonly Dictionary<int, Stage> ModNpcs = new();

	public static Stage OfNpc(int netId)
	{
		int type = NPCID.FromNetId(netId);
		if (Bosses.TryGetValue(type, out Stage stage) || Npcs.TryGetValue(type, out stage))
			return stage;
		if (type >= NPCID.Count)
			return ModNpcs.GetValueOrDefault(type, Stage.Other);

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
	/// <summary>Whether the Boss Checklist mod is there to tell the order of other mods' bosses.</summary>
	public static bool HasBossChecklist => ModLoader.HasMod("BossChecklist");

	/// <summary>Asks Boss Checklist for the bosses of other mods. It numbers them: 1 is King Slime, 18 the Moon Lord, mods are in between.</summary>
	public static void LoadModBosses()
	{
		ModNpcs.Clear();
		ModBosses.Clear();
		if (!ModLoader.TryGetMod("BossChecklist", out Mod checklist))
			return;
		try {
			if (checklist.Call("GetBossInfoDictionary", ModContent.GetInstance<AllItemsChallenge>(), "1.6") is not Dictionary<string, Dictionary<string, object>> bosses)
				return;
			foreach (var boss in bosses.Values.OrderBy(b => Convert.ToSingle(b["progression"]))) {
				var npcs = ((List<int>)boss["npcIDs"]).Where(npc => npc >= NPCID.Count).ToList();
				if (npcs.Count == 0)
					continue;
				Stage stage = OfProgression(Convert.ToSingle(boss["progression"]));
				if ((string)boss["modSource"] == CodexDatabase.Game) {
					stage = GameStage(stage);
				}
				else {
					while (ModBosses.ContainsKey(stage) || stage == GameStage(stage))
						stage++;
					ModBosses[stage] = (boss["displayName"], npcs[0]);
				}
				foreach (int npc in npcs)
					ModNpcs.TryAdd(npc, stage);
			}
		}
		catch (Exception e) {
			ModContent.GetInstance<AllItemsChallenge>().Logger.Warn("Boss Checklist could not be read", e);
		}
	}

	/// <summary>16 is Betsy, who has no stage here; beyond the Moon Lord there is no upper limit.</summary>
	static Stage OfProgression(float number) => (Stage)(int)(number switch {
		< 16f => Math.Max(0f, number) * 1000f,
		< 17f => 15900f + (number - 16f) * 90f,
		< 18f => number * 1000f - 1000f,
		_ => 17000f + Math.Min((number - 18f) * 25f, 900f)
	});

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

	public static void Unload()
	{
		_conditions = null;
		ModBosses.Clear();
		ModNpcs.Clear();
	}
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
