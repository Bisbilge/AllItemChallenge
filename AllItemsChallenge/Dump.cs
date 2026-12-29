#if DUMP
using System;
using System.IO;
using System.Linq;
using Terraria.ID;

namespace AllItemsChallenge;

/// <summary>Development aid: writes the computed database to a text file (built only with -define DUMP).</summary>
public static class Dump
{
	public static void Write()
	{
		using var writer = new StreamWriter(Environment.GetEnvironmentVariable("ITEMCODEX_DUMP"));
		foreach (ItemEntry e in CodexDatabase.Tracked) {
			var tags = WikiData.Items.TryGetValue(e.Type, out var info) ? string.Join(",", info.Tags) : "";
			writer.WriteLine(string.Join("\t", e.Type, ItemID.Search.GetName(e.Type), e.Stage, e.Depth, e.Estimated ? "EST" : "", e.Recipes.Count,
				string.Join(" | ", e.Sources.Take(6).Select(s => $"{s.Kind}:{s.Name}@{s.Stage} {s.Quantity} {s.Rate} ({s.Details})")), tags));
		}
		WriteShops();
	}

	/// <summary>Exports the shops, which plain Terraria only has as code, for the version without tModLoader.</summary>
	static void WriteShops()
	{
		string path = Environment.GetEnvironmentVariable("ITEMCODEX_SHOPS");
		if (path == null)
			return;
		var rows = CodexDatabase.Tracked.SelectMany(e => e.Sources.Where(s => s.Kind == SourceKind.Shop && s.Npc > 0).Select(s =>
			new object[] { NPCID.Search.GetName(s.Npc), ItemID.Search.GetName(e.Type), Stages.Index(s.Stage), s.Rate, s.Details }));
		File.WriteAllText(path, Newtonsoft.Json.JsonConvert.SerializeObject(rows));
	}
}

/// <summary>Development aid: tallies what a freshly generated world's chests contain, to check the wiki's rates.</summary>
public class LootDump : Terraria.ModLoader.ModSystem
{
	public override void PostWorldGen()
	{
		string path = Environment.GetEnvironmentVariable("ITEMCODEX_LOOT");
		if (path == null)
			return;
		using (var writer = new StreamWriter(path)) {
			foreach (Terraria.Chest chest in Terraria.Main.chest) {
				if (chest == null)
					continue;
				Terraria.Tile tile = Terraria.Main.tile[chest.x, chest.y];
				string layer = chest.y < Terraria.Main.worldSurface ? "surface" : chest.y < Terraria.Main.rockLayer ? "underground"
					: chest.y > Terraria.Main.maxTilesY - 200 ? "hell" : "cavern";
				writer.WriteLine($"{tile.TileType}/{tile.TileFrameX / 36}\t{layer}\t{tile.WallType}\t"
					+ string.Join(" ", chest.item.Where(i => !i.IsAir).Select(i => ItemID.Search.GetName(i.type) + ":" + i.stack)));
			}
		}
		Environment.Exit(0);
	}
}
#endif
