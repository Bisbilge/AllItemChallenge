using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using AllItemsChallenge.UI;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Achievements;
using Terraria.ID;
using Terraria.Map;

namespace AllItemsChallenge;

/// <summary>What a character has done: counted from the game's own achievement events, which exist in every version.</summary>
public class PlayStats
{
	const string Time = "sum/time", Distance = "sum/distance", Plants = "sum/plants", Picked = "sum/picked", Crafted = "sum/crafted",
		Critters = "sum/critters", Blocks = "block/", Enemies = "enemy/", Bosses = "boss/";
	const int Top = 5;
	/// <summary>One block is two feet.</summary>
	const double KilometresPerBlock = 0.0006096;

	/// <summary>Keyed by names rather than ids, which can change when mods do.</summary>
	readonly Dictionary<string, long> _counts = new();
	Vector2 _lastPosition;
	float _walked;

	public long this[string key] => _counts.TryGetValue(key, out long value) ? value : 0;

	long Sum(string prefix) => _counts.Where(p => p.Key.StartsWith(prefix)).Sum(p => p.Value);

	void Add(string key, long amount = 1) => _counts[key] = this[key] + amount;

	public List<string> Save() => _counts.Select(p => p.Key + "=" + p.Value.ToString(CultureInfo.InvariantCulture)).ToList();

	public void Load(IEnumerable<string> lines)
	{
		_counts.Clear();
		foreach (string line in lines) {
			int split = line.LastIndexOf('=');
			if (split > 0 && long.TryParse(line.Substring(split + 1), NumberStyles.None, CultureInfo.InvariantCulture, out long value))
				_counts[line.Substring(0, split)] = value;
		}
	}

	// ---- Counting ----

	static Func<PlayStats> _current;
	static bool _drawing;

	/// <summary>Starts listening; <paramref name="current"/> gives the statistics of the character being played, or null.</summary>
	public static void Hook(Func<PlayStats> current)
	{
		_current = current;
		AchievementsHelper.OnTileDestroyed += TileDestroyed;
		AchievementsHelper.OnNPCKilled += NpcKilled;
		AchievementsHelper.OnItemPickup += ItemPickedUp;
		AchievementsHelper.OnItemCraft += ItemCrafted;
		Main.OnPreDraw += DrawStarts;
		Main.OnPostDraw += DrawEnds;
	}

	public static void Unhook()
	{
		AchievementsHelper.OnTileDestroyed -= TileDestroyed;
		AchievementsHelper.OnNPCKilled -= NpcKilled;
		AchievementsHelper.OnItemPickup -= ItemPickedUp;
		AchievementsHelper.OnItemCraft -= ItemCrafted;
		Main.OnPreDraw -= DrawStarts;
		Main.OnPostDraw -= DrawEnds;
		_current = null;
	}

	static void DrawStarts(GameTime time)
	{
		ShareCard.MakeRequested();
		_drawing = true;
	}

	static void DrawEnds(GameTime time) => _drawing = false;

	static PlayStats Of(Player player) => player.whoAmI == Main.myPlayer && !Main.gameMenu ? _current?.Invoke() : null;

	static void TileDestroyed(Player player, ushort tile) =>
		Of(player)?.Add(Main.tileCut[tile] ? Plants : Blocks + TileID.Search.GetName(tile));

	static void NpcKilled(Player player, short netId)
	{
		int type = NPCID.FromNetId(netId);
		// Dummies and helpers such as the Old One's Army crystal are not kills.
		if (type == NPCID.TargetDummy || type == NPCID.DD2EterniaCrystal)
			return;
		string kind = NPCID.Sets.CountsAsCritter[type] ? Critters : Stages.IsBossKill(type) ? Bosses + NPCID.Search.GetName(type)
			: Enemies + NPCID.Search.GetName(type);
		Of(player)?.Add(kind);
	}

	static void ItemPickedUp(Player player, short item, int count)
	{
		// The game also reports items moved around with the mouse; that happens while the inventory is being drawn.
		if (!_drawing && count > 0)
			Of(player)?.Add(Picked, count);
	}

	static void ItemCrafted(short item, int count) => Of(Main.LocalPlayer)?.Add(Crafted, Math.Max(1, count));

	/// <summary>Called once per game tick.</summary>
	public void Tick(Player player)
	{
		Add(Time);
		float moved = Vector2.Distance(player.position, _lastPosition);
		_lastPosition = player.position;
		// Anything faster than every mount and dash is a teleport or a respawn.
		if (player.dead || moved > 100f)
			return;
		_walked += moved / 16f;
		int blocks = (int)_walked;
		if (blocks == 0)
			return;
		Add(Distance, blocks);
		_walked -= blocks;
	}

	// ---- Showing ----

	public record Line(string Text, string Value, bool Heading = false);

	static CultureInfo Culture => CultureInfo.GetCultureInfo(Loc.Turkish ? "tr-TR" : "en-US");

	static string Number(long value) => value.ToString("N0", Culture);

	static string Percent(int part, int whole) => Loc.T("Stats.Percent", (100.0 * part / Math.Max(1, whole)).ToString("0.#", Culture));

	static string Duration(TimeSpan time) => Loc.T("Stats.Duration", Number((long)time.TotalHours), time.Minutes);

	/// <summary>"12 / 340 (3.5%)"</summary>
	public static string Share(int part, int whole) => $"{Number(part)} / {Number(whole)} ({Percent(part, whole)})";

	/// <summary>The few numbers that go on the picture for sharing.</summary>
	public IEnumerable<(string Label, string Value)> Highlights(Player player)
	{
		yield return (Loc.T("Stats.PlayTime"), Duration(Main.ActivePlayerFileData.GetPlayTime()));
		yield return (Loc.T("Stats.Deaths"), Number(player.numberOfDeathsPVE + player.numberOfDeathsPVP));
		yield return (Loc.T("Stats.Blocks") + " *", Number(Sum(Blocks)));
		yield return (Loc.T("Stats.Enemies") + " *", Number(Sum(Enemies)));
		yield return (Loc.T("Stats.Bosses") + " *", Number(Sum(Bosses)));
		yield return (Loc.T("Stats.Picked") + " *", Number(this[Picked]));
		yield return (Loc.T("Stats.Crafted") + " *", Number(this[Crafted]));
		yield return (Loc.T("Stats.Distance") + " *", (this[Distance] * KilometresPerBlock).ToString("0.0", Culture) + " km");
	}

	public List<Line> Describe(Player player, ISet<int> found)
	{
		var lines = new List<Line>();
		void Row(string key, string value) => lines.Add(new Line(Loc.T("Stats." + key), value));
		void Heading(string key) => lines.Add(new Line(Loc.T("Stats." + key), "", true));

		var tracked = CodexDatabase.ItemsOf(CodexDatabase.Game).ToList();
		int owned = tracked.Count(e => found.Contains(e.Type));
		Row("Items", Share(owned, tracked.Count));
		Row("PlayTime", Duration(Main.ActivePlayerFileData.GetPlayTime()));
		Row("Deaths", Number(player.numberOfDeathsPVE + player.numberOfDeathsPVP));
		if (player.numberOfDeathsPVP > 0)
			Row("PvpDeaths", Number(player.numberOfDeathsPVP));
		Row("AnglerQuests", Number(player.anglerQuestsFinished));

		Heading("Tracked");
		Row("TrackedTime", Duration(TimeSpan.FromSeconds(this[Time] / 60.0)));
		Row("Blocks", Number(Sum(Blocks)));
		Row("Plants", Number(this[Plants]));
		Row("Enemies", Number(Sum(Enemies)));
		Row("Bosses", Number(Sum(Bosses)));
		Row("Critters", Number(this[Critters]));
		Row("Picked", Number(this[Picked]));
		Row("Crafted", Number(this[Crafted]));
		Row("Distance", Loc.T("Stats.DistanceValue", Number(this[Distance]), (this[Distance] * KilometresPerBlock).ToString("0.0", Culture)));

		AddTop(lines, "TopBosses", Bosses, NpcName, int.MaxValue);
		AddTop(lines, "TopEnemies", Enemies, NpcName, Top);
		AddTop(lines, "TopBlocks", Blocks, BlockName, Top);

		if (CodexDatabase.Mods.Count > 1) {
			Heading("ByMod");
			foreach (string mod in CodexDatabase.Mods.Skip(1)) {
				var items = CodexDatabase.ItemsOf(mod);
				int have = items.Count(e => found.Contains(e.Type)), total = items.Count();
				lines.Add(new Line(mod, $"{have} / {total} ({Percent(have, total)})"));
			}
		}

		Heading("Progress");
		foreach (var stage in tracked.GroupBy(e => e.Stage)) {
			int have = stage.Count(e => found.Contains(e.Type)), total = stage.Count();
			lines.Add(new Line(Loc.StageName(stage.Key), $"{have} / {total} ({Percent(have, total)})"));
		}
		return lines;
	}

	void AddTop(List<Line> lines, string heading, string prefix, Func<string, string> nameOf, int limit)
	{
		// Variants that share a name (the many zombies) are shown together.
		var top = _counts.Where(p => p.Key.StartsWith(prefix)).GroupBy(p => nameOf(p.Key.Substring(prefix.Length)))
			.Select(g => (Name: g.Key, Count: g.Sum(p => p.Value))).OrderByDescending(p => p.Count).ThenBy(p => p.Name).Take(limit).ToList();
		if (top.Count == 0)
			return;
		lines.Add(new Line(Loc.T("Stats." + heading), "", true));
		foreach (var (name, count) in top)
			lines.Add(new Line(name, Number(count)));
	}

	static string NpcName(string name) =>
		name == nameof(NPCID.Retinazer) || name == nameof(NPCID.Spazmatism) ? Loc.StageName(Stage.Twins)
		: name == nameof(NPCID.MoonLordCore) ? Loc.StageName(Stage.MoonLord)
		: NPCID.Search.TryGetId(name, out int id) ? Lang.GetNPCNameValue(id) : name;

	static string BlockName(string name)
	{
		if (!TileID.Search.TryGetId(name, out int id))
			return name;
		string shown = Lang.GetMapObjectName(MapHelper.TileToLookup(id, 0));
		if (string.IsNullOrEmpty(shown) && CodexDatabase.ItemPlacing(id) is int item and > 0)
			shown = Lang.GetItemNameValue(item);
		return string.IsNullOrEmpty(shown) ? name : shown;
	}

	/// <summary>Plain text for pasting into a chat.</summary>
	public string ToText(Player player, ISet<int> found)
	{
		var text = new StringBuilder($"All Items Challenge - {player.name}\n");
		foreach (Line line in Describe(player, found))
			text.Append(line.Heading ? $"\n[{line.Text}]\n" : $"{line.Text}: {line.Value}\n");
		return text.ToString().TrimEnd();
	}
}
