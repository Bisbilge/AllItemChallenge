using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.Map;
#if !VANILLA
using Terraria.ModLoader;
#endif

namespace AllItemsChallenge;

public enum SourceKind
{
	Drop, Container, Shop, Chest, TreeShake, Catch, Banner, Shimmer, Natural, Fishing, Angler, Wiki
}

/// <summary>One non-crafting way of getting an item.</summary>
public class ItemSource
{
	public SourceKind Kind;
	public Stage Stage;
	/// <summary>NPC, container or place name; a localization key for <see cref="SourceKind.Natural"/>.</summary>
	public string Name = "";
	/// <summary>Who sells it, for <see cref="SourceKind.Shop"/>.</summary>
	public int Npc;
	/// <summary>Item that must be owned first (bag, shimmer input), or 0.</summary>
	public int RequiredItem;
	public float Chance;
	public string Rate = "", Quantity = "", Details = "";
	public bool SeedOnly;
}

public class ItemEntry
{
	public int Type;
	/// <summary>Name of the mod it belongs to, or <see cref="CodexDatabase.Game"/>.</summary>
	public string Mod = CodexDatabase.Game;
	public Stage Stage = Stage.Other;
	/// <summary>Number of crafting steps on the earliest route; 0 when not crafted.</summary>
	public int Depth;
	/// <summary>Recipe used on the earliest route, or null when another source is at least as early.</summary>
	public Recipe BestRecipe;
	/// <summary>True when the stage is only a guess from the wiki's hardmode flag.</summary>
	public bool Estimated;
	public readonly List<ItemSource> Sources = new();
	public readonly List<Recipe> Recipes = new();
	public readonly List<int> UsedIn = new();
}

public static class CodexDatabase
{
	/// <summary>Stands for the game itself among the mods.</summary>
	public const string Game = "Terraria";
	const int Unreachable = int.MaxValue;

	static ItemEntry[] _entries;
	static int[] _cost;
	static Dictionary<int, List<int>> _stationItems;

	/// <summary>All collectible items, ordered by stage.</summary>
	public static List<ItemEntry> Tracked { get; private set; } = new();

	public static IEnumerable<ItemEntry> ItemsOf(string mod) => Tracked.Where(entry => entry.Mod == mod);

	/// <summary>The game first, then every mod with collectible items.</summary>
	public static List<string> Mods { get; private set; } = new();

	static readonly HashSet<int> _tracked = new();

	public static bool IsTracked(int type) => _tracked.Contains(type);

#if DUMP
	public static string BuiltWith;
#endif
	public static bool Ready => _entries != null;

	/// <summary>An item that places the given tile, or 0.</summary>
	public static int ItemPlacing(int tile) => _stationItems.TryGetValue(tile, out var items) ? items[0] : 0;

	public static ItemEntry Get(int type) => type > 0 && type < _entries.Length ? _entries[type] : _entries[0];

	public static void Clear()
	{
		_entries = null;
		_cost = null;
		_stationItems = null;
		Tracked = new();
		Mods = new();
		_tracked.Clear();
		WikiData.Clear();
		Stages.Unload();
	}

	/// <param name="read">Returns the contents of one of the mod's data files.</param>
	public static void Build(Func<string, byte[]> read)
	{
#if DUMP
		BuiltWith = $"{Recipe.numRecipes} recipes {Environment.StackTrace}";
#endif
		WikiData.Load(read);
		_entries = new ItemEntry[GameApi.ItemCount];
		for (int i = 0; i < _entries.Length; i++)
			_entries[i] = new ItemEntry { Type = i };

#if !VANILLA
		Stages.LoadModBosses();
#endif
		AddRecipes();
		AddNpcDrops();
#if !VANILLA
		AddContainers();
		AddShops();
#endif
		AddWikiLoot();
		AddItemProperties();
		NaturalSources.Register();
		AddWikiFallbacks();
		Resolve();

		foreach (ItemEntry entry in _entries) {
			// A bag's contents are no earlier than the bag itself.
			foreach (ItemSource source in entry.Sources)
				if (source.RequiredItem > 0)
					source.Stage = Max(source.Stage, _entries[source.RequiredItem].Stage);
			entry.Sources.Sort((a, b) => SortKey(a).CompareTo(SortKey(b)));
		}

		Tracked = _entries.Where(e => IsCollectible(e.Type))
			.OrderBy(e => e.Stage).ThenBy(e => e.Type).ToList();
		foreach (ItemEntry entry in Tracked)
			entry.Mod = GameApi.ModOf(ContentSamples.ItemsByType[entry.Type]);
		Mods = Tracked.Select(e => e.Mod).Distinct().OrderBy(mod => mod != Game).ThenBy(mod => mod).ToList();
		_tracked.UnionWith(Tracked.Select(e => e.Type));
	}

	/// <summary>Earliest first; at the same stage, plain gathering before drops and conversions.</summary>
	static (bool, Stage, int, float) SortKey(ItemSource s) =>
		(s.SeedOnly, s.Stage, s.Kind == SourceKind.Natural ? 0 : s.Kind == SourceKind.Shimmer ? 2 : 1, -s.Chance);

	static bool IsCollectible(int type)
	{
		if (type <= 0 || ItemID.Sets.Deprecated[type] || !NaturalSources.IsCollectible(type) || !ContentSamples.ItemsByType.TryGetValue(type, out Item item) || item.IsAir)
			return false;
		if (GameApi.IsPlaceholder(item))
			return false;
		return !WikiData.Items.TryGetValue(type, out var info) || !info.Unobtainable;
	}

	public static void Add(int type, ItemSource source)
	{
		if (type > 0 && type < _entries.Length)
			_entries[type].Sources.Add(source);
	}

	static void AddRecipes()
	{
		_stationItems = new();
		foreach (Item item in ContentSamples.ItemsByType.Values) {
			if (item.createTile < 0)
				continue;
			if (!_stationItems.TryGetValue(item.createTile, out var list))
				_stationItems[item.createTile] = list = new();
			list.Add(item.type);
		}
		for (int i = 0; i < Recipe.numRecipes; i++) {
			Recipe recipe = Main.recipe[i];
			if (!GameApi.Exists(recipe))
				continue;
			int result = recipe.createItem.type;
			_entries[result].Recipes.Add(recipe);
			foreach (Item ingredient in GameApi.Ingredients(recipe))
				foreach (int option in Options(recipe, ingredient.type))
					if (!_entries[option].UsedIn.Contains(result))
						_entries[option].UsedIn.Add(result);
		}
	}

	/// <summary>Every item that satisfies an ingredient, taking recipe groups ("any wood") into account.</summary>
	public static IEnumerable<int> Options(Recipe recipe, int ingredient)
	{
		RecipeGroup group = GroupOf(recipe, ingredient);
		return group != null ? group.ValidItems : new[] { ingredient };
	}

	/// <summary>The easiest item that satisfies an ingredient; the recipe's own choice wins ties.</summary>
	public static int EarliestOption(Recipe recipe, int ingredient)
	{
		int best = Options(recipe, ingredient).MinBy(option => _cost[option]);
		return _cost[best] < _cost[ingredient] ? best : ingredient;
	}

	public static RecipeGroup GroupOf(Recipe recipe, int ingredient)
	{
		foreach (int id in recipe.acceptedGroups)
			if (RecipeGroup.recipeGroups.TryGetValue(id, out RecipeGroup group) && group.ValidItems.Contains(ingredient))
				return group;
		return null;
	}

	static void AddNpcDrops()
	{
		// Global rules (souls, biome keys, ...) apply to every enemy, so they are listed once.
		var own = Main.ItemDropsDB.GetRulesForNPCID(NPCID.TargetDummy, false);
		foreach (IItemDropRule rule in Main.ItemDropsDB.GetRulesForNPCID(NPCID.TargetDummy, true).Except(own))
			AddRule(rule, SourceKind.Drop, Stage.PreBoss, null, 0, "");

		for (int id = NPCID.NegativeIDCount + 1; id < GameApi.NpcCount; id++) {
			if (id == 0)
				continue;
			var rules = Main.ItemDropsDB.GetRulesForNPCID(id, false);
			int banner = GameApi.BannerOf(id);
			if (rules.Count == 0 && banner <= 0)
				continue;
			Stage stage = Stages.OfNpc(id);
			string name = Lang.GetNPCNameValue(id);
			string environment = WikiData.FindNpc(id)?.Environment.Replace("+", ", ").Replace("/", " / ") ?? "";
			foreach (IItemDropRule rule in rules)
				AddRule(rule, SourceKind.Drop, stage, name, 0, environment);
			if (banner > 0) {
				int item = GameApi.BannerItem(banner);
				if (item > 0 && !_entries[item].Sources.Any(s => s.Kind == SourceKind.Banner && s.Name == name))
					Add(item, new ItemSource { Kind = SourceKind.Banner, Stage = stage, Name = name, Details = environment,
						Quantity = ItemID.Sets.KillsToBanner[item].ToString() });
			}
		}
	}

#if !VANILLA
	static void AddContainers()
	{
		for (int type = 1; type < _entries.Length; type++)
			foreach (IItemDropRule rule in Main.ItemDropsDB.GetRulesForItemID(type))
				AddRule(rule, SourceKind.Container, NaturalSources.ContainerStage(type), Lang.GetItemNameValue(type), type, "");
	}

#endif

	static void AddRule(IItemDropRule rule, SourceKind kind, Stage stage, string name, int container, string details)
	{
		var rates = new List<DropRateInfo>();
		rule.ReportDroprates(rates, new DropRateInfoChainFeed(1f));
		foreach (DropRateInfo info in rates) {
			Stage dropStage = stage;
			bool seedOnly = false, never = false;
			var notes = new List<string>();
			if (details != "")
				notes.Add(details);
			foreach (IItemDropRuleCondition condition in info.conditions ?? new()) {
				string conditionType = condition.GetType().Name;
				never |= conditionType == "NeverTrue";
				seedOnly |= Stages.IsSeedOnly(conditionType);
				dropStage = Max(dropStage, Stages.OfDropCondition(conditionType));
				string text = condition.GetConditionDescription();
				if (!string.IsNullOrWhiteSpace(text) && !notes.Contains(text))
					notes.Add(text);
			}
			if (never || info.itemId <= 0)
				continue;

			// Variants such as the many zombies share a name: keep only the best rate.
			ItemSource same = _entries[info.itemId].Sources.Find(s => s.Kind == kind && s.Name == (name ?? "AnyEnemy")
				&& s.SeedOnly == seedOnly && s.RequiredItem == container);
			if (same != null && same.Stage <= dropStage && same.Chance >= info.dropRate)
				continue;
			if (same != null && same.Stage >= dropStage && same.Chance <= info.dropRate)
				_entries[info.itemId].Sources.Remove(same);

			Add(info.itemId, new ItemSource {
				Kind = kind, Stage = dropStage, Name = name ?? "AnyEnemy", RequiredItem = container,
				Chance = info.dropRate, Rate = FormatChance(info.dropRate), SeedOnly = seedOnly,
				Quantity = info.stackMin == info.stackMax ? info.stackMin.ToString() : $"{info.stackMin}-{info.stackMax}",
				Details = string.Join("; ", notes)
			});
		}
	}

	static string FormatChance(float chance)
	{
		float percent = chance * 100f;
		return (percent >= 10 ? percent.ToString("0.#") : percent.ToString("0.##")) + "%";
	}

#if !VANILLA
	static void AddShops()
	{
		foreach (AbstractNPCShop shop in NPCShopDatabase.AllShops) {
			Stage npcStage = Stages.OfNpc(shop.NpcType);
			string name = Lang.GetNPCNameValue(shop.NpcType);
			foreach (AbstractNPCShop.Entry entry in shop.ActiveEntries) {
				if (entry.Item.IsAir)
					continue;
				Stage stage = npcStage;
				var notes = new List<string>();
				foreach (Condition condition in entry.Conditions) {
					stage = Max(stage, Stages.OfCondition(condition));
					notes.Add(condition.Description.Value);
				}
				Add(entry.Item.type, new ItemSource {
					Kind = SourceKind.Shop, Stage = stage, Name = name, Npc = shop.NpcType, Chance = 1f,
					Rate = FormatPrice(entry.Item), Details = string.Join("; ", notes)
				});
			}
		}
	}

	static string FormatPrice(Item item)
	{
		int price = item.shopCustomPrice ?? item.value;
		if (item.shopSpecialCurrency == CustomCurrencyID.DefenderMedals)
			return $"{price} {Lang.GetItemNameValue(ItemID.DefenderMedal)}";
		if (item.shopSpecialCurrency != -1 || price <= 0)
			return "";
		var parts = new List<string>();
		foreach (var (unit, coin) in new[] { (1000000, "p"), (10000, "g"), (100, "s"), (1, "c") })
			if (price / unit % (unit == 1000000 ? int.MaxValue : 100) is > 0 and int count)
				parts.Add(count + coin);
		return string.Join(" ", parts);
	}

#endif

	static void AddWikiLoot()
	{
		foreach (ItemSource shop in WikiData.Shops)
			Add(shop.RequiredItem, new ItemSource { Kind = SourceKind.Shop, Stage = shop.Stage, Npc = shop.Npc, Name = Lang.GetNPCNameValue(shop.Npc),
				Chance = 1f, Rate = shop.Rate, Details = shop.Details });
		foreach (WikiData.Loot loot in WikiData.ContainerLoot) {
			if (WikiData.Containers.TryGetValue(loot.Container, out int container)) {
				Add(loot.Item, new ItemSource { Kind = SourceKind.Container, Name = Lang.GetItemNameValue(container), RequiredItem = container,
					Stage = NaturalSources.ContainerStage(container), Quantity = loot.Quantity, Rate = loot.Rate, SeedOnly = loot.SeedOnly });
				continue;
			}
			bool shake = loot.Container.StartsWith("Shaking ");
			Add(loot.Item, new ItemSource {
				Kind = shake ? SourceKind.TreeShake : SourceKind.Chest,
				Name = shake ? loot.Container["Shaking ".Length..] : loot.Container,
				Quantity = loot.Quantity, Rate = loot.Rate, SeedOnly = loot.SeedOnly,
				Stage = loot.Container switch {
					"Shadow Chest" or "Gold Chest (Dungeon)" => Stage.Skeletron,
					"Jungle Chest" or "Corruption Chest" or "Crimson Chest" or "Hallowed Chest" or "Ice Chest" or "Desert Chest"
						or "Lihzahrd Chest" => Stage.Plantera,
					// A rare chest find, but kept next to the ore in the progression.
					_ when loot.Item == ItemID.MeteoriteBar => Stage.EvilBoss,
					_ => loot.Container.Contains("Pearlwood") ? Stage.WallOfFlesh : Stage.PreBoss
				}
			});
		}
	}

	static void AddItemProperties()
	{
		foreach (Item item in ContentSamples.ItemsByType.Values) {
			if (item.makeNPC > 0)
				Add(item.type, new ItemSource { Kind = SourceKind.Catch, Stage = Stages.OfNpc(item.makeNPC),
					Name = Lang.GetNPCNameValue(item.makeNPC), Details = WikiData.FindNpc(item.makeNPC)?.Environment ?? "" });

			int shimmered = ItemID.Sets.ShimmerTransformToItem[item.type];
			if (shimmered > 0)
				Add(shimmered, new ItemSource { Kind = SourceKind.Shimmer, RequiredItem = item.type, Name = item.Name,
					Stage = shimmered is ItemID.RodOfHarmony or ItemID.Clentaminator2 or ItemID.BottomlessShimmerBucket ? Stage.MoonLord : Stage.PreBoss });
		}
	}

	static void AddWikiFallbacks()
	{
		foreach (var (type, info) in WikiData.Items) {
			Stage stage = info.Hardmode ? Stage.WallOfFlesh : Stage.PreBoss;
			if (info.Tags.Contains("quest rewards") && ItemID.Search.GetName(type).EndsWith("Dye"))
				Add(type, new ItemSource { Kind = SourceKind.Natural, Name = "DyeTrader", Stage = stage });
			else if (info.Tags.Contains("quest rewards"))
				Add(type, new ItemSource { Kind = SourceKind.Angler, Stage = stage });
			else if (info.Tags.Contains("fished") || info.Tags.Contains("quest fish"))
				Add(type, new ItemSource { Kind = SourceKind.Fishing, Stage = NaturalSources.FishingStage(type, stage) });

			if (_entries[type].Sources.Count > 0)
				continue;
			foreach (string tag in info.Tags)
				if (tag.StartsWith("vendor:"))
					Add(type, new ItemSource { Kind = SourceKind.Shop, Stage = NaturalSources.VendorStage(type, stage),
						Name = System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(tag["vendor:".Length..]) });
		}
	}

	static Stage Max(Stage a, Stage b) => a > b ? a : b;

	// Costs pack (stage, crafting depth) into one int so that they compare lexicographically.
	static int Pack(int stage, int depth) => stage * 1000 + Math.Min(depth, 999);

	/// <summary>
	/// Finds the earliest stage of every item: the best over all sources and recipes, where a recipe is as late as
	/// its latest ingredient, crafting station or condition. Costs only decrease, so iterating reaches a fixed point.
	/// </summary>
	static void Resolve()
	{
		_cost = Enumerable.Repeat(Unreachable, _entries.Length).ToArray();
		Relax();

		// Whatever is still unknown gets the wiki's coarse hardmode flag. Raw materials go first, so that what is
		// crafted from them is still derived from its recipe.
		Estimate(craftable: false);
		Relax();
		Estimate(craftable: true);
		Relax();

		foreach (ItemEntry entry in _entries) {
			int cost = _cost[entry.Type];
			entry.Stage = cost == Unreachable ? Stage.Other : (Stage)(cost / 1000);
			// The game's own items stay under the game's own bosses, also when a mod changes how to get them.
			if (entry.Type < ItemID.Count)
				entry.Stage = Stages.GameStage(entry.Stage);
			entry.Depth = cost == Unreachable ? 0 : cost % 1000;
		}
	}

	static void Estimate(bool craftable)
	{
		foreach (ItemEntry entry in _entries) {
			if (entry.Type == 0 || entry.Type >= ItemID.Count || _cost[entry.Type] != Unreachable || entry.Recipes.Count > 0 != craftable)
				continue;
			entry.Estimated = true;
			bool hardmode = WikiData.Items.TryGetValue(entry.Type, out var info) && info.Hardmode;
			_cost[entry.Type] = Pack((int)(hardmode ? Stage.WallOfFlesh : Stage.PreBoss), 0);
		}
	}

	static void Relax()
	{
		bool changed;
		do {
			changed = false;
			foreach (ItemEntry entry in _entries) {
				foreach (ItemSource source in entry.Sources) {
					if (source.SeedOnly || source.Stage == Stage.Other)
						continue;
					int cost = Pack((int)source.Stage, 0);
					if (source.RequiredItem > 0) {
						int required = _cost[source.RequiredItem];
						if (required == Unreachable)
							continue;
						cost = Pack(Math.Max((int)source.Stage, required / 1000), required % 1000 + 1);
					}
					if (cost < _cost[entry.Type]) {
						_cost[entry.Type] = cost;
						entry.BestRecipe = null;
						changed = true;
					}
				}
				foreach (Recipe recipe in entry.Recipes) {
					int cost = RecipeCost(recipe);
					if (cost < _cost[entry.Type]) {
						_cost[entry.Type] = cost;
						entry.BestRecipe = recipe;
						changed = true;
					}
				}
			}
		} while (changed);
	}

	static int RecipeCost(Recipe recipe)
	{
		int stage = 0, depth = 0;
		foreach (Item ingredient in GameApi.Ingredients(recipe)) {
			int best = Options(recipe, ingredient.type).Min(option => _cost[option]);
			if (best == Unreachable)
				return Unreachable;
			stage = Math.Max(stage, best / 1000);
			depth = Math.Max(depth, best % 1000);
		}
		foreach (int tile in GameApi.Stations(recipe)) {
			// Stations nobody can place (altars) occur naturally.
			if (tile == TileID.DemonAltar || !_stationItems.TryGetValue(tile, out var stations))
				continue;
			int best = stations.Min(station => _cost[station]);
			if (best == Unreachable)
				return Unreachable;
			stage = Math.Max(stage, best / 1000);
		}
		stage = Math.Max(stage, (int)GameApi.ConditionStage(recipe));
		return Pack(stage, depth + 1);
	}

	public static Stage StageOf(Recipe recipe)
	{
		int cost = RecipeCost(recipe);
		return cost == Unreachable ? Stage.Other : (Stage)(cost / 1000);
	}

	/// <summary>The recipe a crafting tree should follow first.</summary>
	public static Recipe PreferredRecipe(ItemEntry entry) =>
		entry.BestRecipe ?? (entry.Recipes.Count == 0 ? null : entry.Recipes.MinBy(RecipeCost));

	public static int PreferredRecipeIndex(ItemEntry entry) => Math.Max(0, entry.Recipes.IndexOf(PreferredRecipe(entry)));

	/// <summary>The first item after the given one, in list order and from the same mod, that is not found yet; starts over at the end.</summary>
	public static ItemEntry NextMissing(int type, ISet<int> found)
	{
		List<ItemEntry> items = ItemsOf(Get(type).Mod).ToList();
		int start = items.FindIndex(entry => entry.Type == type) + 1;
		return items.Skip(start).Concat(items.Take(start)).FirstOrDefault(entry => !found.Contains(entry.Type));
	}

	public static string StationName(Recipe recipe)
	{
		var names = new List<string>();
		foreach (int tile in GameApi.Stations(recipe)) {
			string name = tile == TileID.DemonAltar ? "" : Lang.GetMapObjectName(MapHelper.TileToLookup(tile, Recipe.GetRequiredTileStyle(tile)));
			if (string.IsNullOrEmpty(name) && _stationItems.TryGetValue(tile, out var items))
				name = Lang.GetItemNameValue(items[0]);
			names.Add(string.IsNullOrEmpty(name) ? Loc.T("Altar") : name);
		}
		names.AddRange(GameApi.ConditionNames(recipe));
		return string.Join(" + ", names);
	}
}
