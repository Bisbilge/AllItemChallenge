using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
#if !VANILLA
using Terraria.ModLoader;
#endif

namespace AllItemsChallenge;

/// <summary>The few places where tModLoader and plain Terraria (built with VANILLA) differ.</summary>
public static class GameApi
{
	public static IEnumerable<Item> Ingredients(Recipe recipe) => recipe.requiredItem.Where(item => item != null && !item.IsAir);

#if VANILLA
	public static int ItemCount => ItemID.Count;
	public static int NpcCount => NPCID.Count;
	public static bool Exists(Recipe recipe) => !recipe.createItem.IsAir;
	public static bool IsPlaceholder(Item item) => false;
	public static string ModOf(Item item) => CodexDatabase.Game;
	public static int BannerOf(int npc) => BannerSystem.NPCtoBanner(npc);
	public static int BannerItem(int banner) => BannerSystem.BannerToItem(banner);

	public static IEnumerable<int> Stations(Recipe recipe)
	{
		if (recipe.requiredTile >= 0)
			yield return recipe.requiredTile;
	}

	public static IEnumerable<string> ConditionNames(Recipe recipe)
	{
		if (recipe.needWater) yield return Loc.T("Near.Water");
		if (recipe.needHoney) yield return Loc.T("Near.Honey");
		if (recipe.needLava) yield return Loc.T("Near.Lava");
		if (recipe.needSnowBiome) yield return Loc.T("Near.Snow");
		if (recipe.needGraveyardBiome) yield return Loc.T("Near.Graveyard");
		if (recipe.needTorchGodsFavor) yield return Loc.T("Near.TorchGod");
		if (recipe.needMechdusa) yield return Loc.T("SeedOnly");
	}

	public static Stage ConditionStage(Recipe recipe) => recipe.needMechdusa ? Stage.SkeletronPrime : Stage.PreBoss;

	public static void Play(int sound) => SoundEngine.PlaySound(sound, -1, -1, 1, 1f, 0f);
	public static void Play(LegacySoundStyle sound) => SoundEngine.PlaySound(sound, -1, -1, 0f, 1f);
#else
	public static int ItemCount => ItemLoader.ItemCount;
	public static int NpcCount => NPCLoader.NPCCount;
	public static bool Exists(Recipe recipe) => !recipe.Disabled && !recipe.createItem.IsAir;
	/// <summary>tModLoader's own placeholder and contributor items.</summary>
	public static bool IsPlaceholder(Item item) => item.ModItem?.Mod.Name == "ModLoader";
	/// <summary>Name of the mod an item belongs to.</summary>
	public static string ModOf(Item item) => item.ModItem?.Mod.DisplayNameClean ?? CodexDatabase.Game;
	public static int BannerOf(int npc) => Item.NPCtoBanner(npc);
	public static int BannerItem(int banner) => Item.BannerToItem(banner);
	public static IEnumerable<int> Stations(Recipe recipe) => recipe.requiredTile.Where(tile => tile >= 0);
	public static IEnumerable<string> ConditionNames(Recipe recipe) => recipe.Conditions.Select(c => c.Description.Value);
	public static Stage ConditionStage(Recipe recipe) => recipe.Conditions.Select(Stages.OfCondition).DefaultIfEmpty(Stage.PreBoss).Max();
	public static void Play(SoundStyle sound) => SoundEngine.PlaySound(sound);
#endif
}
