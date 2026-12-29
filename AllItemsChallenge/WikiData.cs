using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json.Linq;
using Terraria;
using Terraria.ID;

namespace AllItemsChallenge;

/// <summary>Facts the game does not expose as data, generated from terraria.wiki.gg by tools/build_data.py.</summary>
public static class WikiData
{
	public record Npc(bool Hardmode, string Environment);
	public record ItemInfo(bool Hardmode, bool Unobtainable, HashSet<string> Tags);
	public record Loot(string Container, int Item, string Quantity, string Rate, bool SeedOnly);

	static readonly Dictionary<int, Npc> Npcs = new();
	static readonly Dictionary<int, Npc> NpcsByBanner = new();
	public static readonly Dictionary<int, ItemInfo> Items = new();
	public static readonly List<Loot> ContainerLoot = new();

	/// <summary>Bags and crates by name; tModLoader describes their contents itself, so only filled for plain Terraria.</summary>
	public static readonly Dictionary<string, int> Containers = new();
	/// <summary>Likewise; the item sold is in <see cref="ItemSource.RequiredItem"/>.</summary>
	public static readonly List<ItemSource> Shops = new();

	static string Text(byte[] file) => Encoding.UTF8.GetString(file);

	public static void Load(Func<string, byte[]> read)
	{
		Clear();
		JObject root = JObject.Parse(Text(read("Data/wiki.json")));

		foreach (var (key, value) in (JObject)root["npcs"]) {
			int id = int.Parse(key);
			if (id >= NPCID.Count)
				continue;
			var npc = new Npc((int)value["h"] == 1, (string)value["e"]);
			Npcs[id] = npc;
			int banner = GameApi.BannerOf(id);
			if (banner > 0)
				NpcsByBanner.TryAdd(banner, npc);
		}
		foreach (var (key, value) in (JObject)root["items"]) {
			if (!ItemID.Search.TryGetId(key, out int id))
				continue;
			var tags = new HashSet<string>();
			if (value["t"] is JArray array)
				foreach (JToken tag in array)
					tags.Add((string)tag);
			Items[id] = new ItemInfo(value["h"] != null, value["u"] != null, tags);
		}
		foreach (JToken row in root["loot"])
			if (ItemID.Search.TryGetId((string)row[1], out int id))
				ContainerLoot.Add(new Loot((string)row[0], id, (string)row[2], (string)row[3], ((JArray)row).Count > 4));
#if VANILLA
		foreach (var (name, item) in (JObject)root["containers"])
			if (ItemID.Search.TryGetId((string)item, out int id))
				Containers[name] = id;
		foreach (JToken row in JArray.Parse(Text(read("Data/shops.json"))))
			if (NPCID.Search.TryGetId((string)row[0], out int npc) && ItemID.Search.TryGetId((string)row[1], out int id))
				Shops.Add(new ItemSource { Npc = npc, RequiredItem = id, Stage = Stages.FromIndex((int)row[2]), Rate = (string)row[3], Details = (string)row[4] });
#endif
	}

	/// <summary>Looks up an NPC, falling back to its base type and then to any variant sharing its banner.</summary>
	public static Npc FindNpc(int netId)
	{
		int type = NPCID.FromNetId(netId);
		if (Npcs.TryGetValue(netId, out Npc npc) || Npcs.TryGetValue(type, out npc))
			return npc;
		int banner = GameApi.BannerOf(netId);
		return banner > 0 ? NpcsByBanner.GetValueOrDefault(banner) : null;
	}

	public static void Clear()
	{
		Npcs.Clear();
		NpcsByBanner.Clear();
		Items.Clear();
		ContainerLoot.Clear();
		Containers.Clear();
		Shops.Clear();
	}
}
