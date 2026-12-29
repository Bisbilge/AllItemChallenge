#if DUMP
using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;

namespace AllItemsChallenge;

/// <summary>Development aid: enters a throwaway world, opens the codex and saves screenshots.</summary>
public class UiTest : ModSystem
{
	static readonly int[] Items = { 0, ItemID.NightsEdge, ItemID.Zenith, ItemID.SlimeStaff, ItemID.AnkhShield, ItemID.DemoniteOre, ItemID.Zenith };
	int _frames, _menuFrames;

	public override void Load()
	{
		if (!Main.dedServ && Environment.GetEnvironmentVariable("ITEMCODEX_SHOTS") != null)
			Main.OnPostDraw += Step;
	}

	public override void Unload() => Main.OnPostDraw -= Step;

	void Step(GameTime time)
	{
		string folder = Environment.GetEnvironmentVariable("ITEMCODEX_SHOTS");
		try {
			if (Main.gameMenu) {
				if (Main.menuMode == 0 && ++_menuFrames == 60) {
					string glyphs = "ğĞşŞıİöüçÖÜÇ–×";
					File.WriteAllText(folder + "/glyphs.txt", string.Concat(glyphs.Where(c => !FontAssets.MouseText.Value.IsCharacterSupported(c))));
					var player = new Player { name = "Test" };
					PlayerFileData.CreateAndSave(player);
					Main.LoadPlayers();
					Main.LoadWorlds();
					Main.SelectPlayer(Main.PlayerList[0]);
					Main.WorldList[0].SetAsActive();
					CodexSystem.AssignDefaultKey();
					// Done by the game itself as soon as its window has the focus.
					typeof(Terraria.GameInput.PlayerInput).GetMethod("ReInitialize", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
					WorldGen.playWorld();
				}
				return;
			}
			_frames++;
			var system = CodexSystem.Instance;
			int shot = _frames / 40 - 2;
			if (_frames % 40 == 0 && shot >= 0 && shot < Items.Length)
				system.Toggle(Items[shot]);
			if (_frames == 10) {
				// First entry assigned K; a key removed by the player must stay removed.
				var keys = CodexSystem.ToggleKey.GetAssignedKeys(Terraria.GameInput.InputMode.Keyboard);
				string first = string.Join(",", keys);
				keys.Clear();
				CodexSystem.AssignDefaultKey();
				File.WriteAllText(folder + "/key.txt", $"first=[{first}] after removing=[{string.Join(",", keys)}]\n");
				keys.Add("K");
			}
			if (_frames == 20)
				Main.LocalPlayer.inventory[0].SetDefaults(ItemID.Shellphone);
			if (_frames == 45) {
				Main.LocalPlayer.inventory[1].SetDefaults(ItemID.TerraBlade);
				Main.LocalPlayer.inventory[2].SetDefaults(ItemID.Wood);
				Main.LocalPlayer.inventory[3].SetDefaults(ItemID.Heart);
			}
			if (_frames == 79)
				Capture(folder + "/popup.png");
			// After the first message has expired: switched off, a find is recorded without a new message.
			if (_frames == 330) {
				CodexConfig.Current.NewItemMessage = false;
				Main.LocalPlayer.inventory[4].SetDefaults(ItemID.Zenith);
			}
			if (_frames == 372) {
				var log = ItemTracker.Current;
				File.AppendAllText(folder + "/checks.txt", $"off: found={log.Found.Contains(ItemID.Zenith)} messageActive={log.MessageActive}\n");
				CodexConfig.Current.NewItemMessage = true;
				Main.LocalPlayer.inventory[5].SetDefaults(ItemID.Megashark);
			}
			if (_frames == 412)
				File.AppendAllText(folder + "/checks.txt", $"on again: messageActive={ItemTracker.Current.MessageActive}\n");
			if (_frames == 235)
				CodexConfig.Current.Language = CodexLanguage.Turkish;
			// The game does not simulate while its window is unfocused, so drive the hook directly in that case.
			if (_frames < 100 && !Main.hasFocus)
				ItemTracker.Current.Tick(Main.LocalPlayer);
			if (_frames == 100) {
				var player = Main.LocalPlayer.GetModPlayer<CodexPlayer>();
				ItemTracker codex = player.Tracker;
				var tag = new Terraria.ModLoader.IO.TagCompound();
				player.SaveData(tag);
				string saved = string.Join(",", tag.GetList<string>("found"));
				player.LoadData(tag);
				File.WriteAllText(folder + "/checks.txt", $"focus={Main.hasFocus} saved={saved} reloaded={codex.Found.Contains(ItemID.ShellphoneDummy)} "
					+ $"tracked={CodexDatabase.Tracked.Count}\n");
			}
			if (_frames % 40 == 30 && shot >= 0) {
				if (shot == Items.Length) {
					StatsTest(folder);
					system._ui.ShowStats();
					return;
				}
				if (shot == Items.Length + 1) {
					Capture(folder + "/stats.png");
					UI.ShareCard.Request(result => File.AppendAllText(folder + "/checks.txt", $"card: {result}\n"));
					Item stack = Main.LocalPlayer.inventory.FirstOrDefault(i => i.type == ItemID.StoneBlock);
					File.AppendAllText(folder + "/checks.txt", $"stone in inventory={stack?.stack} all stacks={Main.LocalPlayer.inventory.Sum(i => i.stack)}\n");
					File.AppendAllText(folder + "/checks.txt", $"picked up={ItemTracker.Current.Stats["sum/picked"]} (25 expected)\n");
					return;
				}
				if (shot >= Items.Length) {
					if (_frames < 500)
						return;
					if (_frames > 510) {
						ModsTest(folder, system, (_frames - 510) / 40);
						return;
					}
					File.AppendAllText(folder + "/checks.txt", $"search zenith={system._ui.SearchCount("zenith")} empty={system._ui.SearchCount("qqqq")} all={system._ui.SearchCount("")}\n");
					system.Close();
					File.AppendAllText(folder + "/checks.txt", PinTest(Main.LocalPlayer) + "\n" + NextTest() + "\n");
					ItemTracker.Current.Pin(ItemID.AnkhShield, 0);
					return;
				}
				Capture($"{folder}/shot{shot}.png");
			}
		}
		catch (Exception e) {
			File.WriteAllText(folder + "/error.txt", e.ToString());
		}
	}

	/// <summary>Pins a recipe, gives part of its ingredients and checks what the panel counts; the last ones make it ready.</summary>
	static string PinTest(Player player)
	{
		ItemTracker tracker = ItemTracker.Current;
		ItemEntry entry = CodexDatabase.Get(ItemID.Torch);
		Recipe recipe = entry.Recipes[0];
		int wood = GameApi.Ingredients(recipe).Last().type;
		var options = CodexDatabase.Options(recipe, wood).ToList();
		int before = UI.PinnedRecipe.Owned(player, options);
		player.inventory[30].SetDefaults(ItemID.Ebonwood);
		player.inventory[30].stack = 7;
		int inInventory = UI.PinnedRecipe.Owned(player, options) - before;
		player.bank.item[0].SetDefaults(ItemID.Wood);
		player.bank.item[0].stack = 3;
		int closed = UI.PinnedRecipe.Owned(player, options) - before;
		player.chest = -2;
		int open = UI.PinnedRecipe.Owned(player, options) - before;
		player.chest = -1;
		tracker.Pin(ItemID.Torch, 1);
		string saved = tracker.SavePin();
		var copy = new ItemTracker();
		copy.Load(tracker.SaveFound(), tracker.Stats.Save(), saved);
		return $"pin: groups={options.Count} +7={inInventory} bank closed={closed} open={open} saved={saved} loaded={copy.Pinned}/{copy.PinnedRecipe} garbage={Garbage("x=1")}{Garbage("=")}{Garbage("Torch=-4")}{Garbage(null)}";
	}

	/// <summary>Finding the pinned item moves on to the next missing one, by hand or in the inventory, and starts over at the end.</summary>
	static string NextTest()
	{
		var tracker = new ItemTracker();
		var list = CodexDatabase.ItemsOf(CodexDatabase.Game).ToList();
		tracker.Found.Add(list[11].Type);
		tracker.Pin(list[10].Type, 0);
		tracker.Mark(ContentSamples.ItemsByType[list[20].Type]);
		bool stays = tracker.Pinned == list[10].Type;
		tracker.Mark(ContentSamples.ItemsByType[list[10].Type]);
		bool skips = tracker.Pinned == list[12].Type;
		tracker.ToggleFound(list[12].Type);
		bool byHand = tracker.Pinned == list[13].Type;
		tracker.Pin(list[^1].Type, 0);
		tracker.Mark(ContentSamples.ItemsByType[list[^1].Type]);
		bool wraps = tracker.Pinned == list[0].Type;
		foreach (ItemEntry entry in list.Skip(1))
			tracker.Found.Add(entry.Type);
		tracker.ToggleFound(list[0].Type);
		return $"next: stays={stays} skips found={skips} by hand={byHand} wraps={wraps} all done={tracker.Pinned == 0}";
	}

	static int Garbage(string pin)
	{
		var tracker = new ItemTracker();
		tracker.Load(new string[0], new string[0], pin);
		return tracker.Pinned;
	}

	/// <summary>Breaks real tiles and kills real enemies through the game's own methods, then checks what was counted.</summary>
	static void StatsTest(string folder)
	{
		Player player = Main.LocalPlayer;
		PlayStats stats = ItemTracker.Current.Stats;
		player.inventory[player.selectedItem].SetDefaults(ItemID.Picksaw);
		int x = (int)(player.Center.X / 16f), y = (int)(player.Bottom.Y / 16f) + 6, broken = 0;
		for (int i = 0; i < 5; i++) {
			WorldGen.KillTile(x + i, y, noItem: true);
			WorldGen.PlaceTile(x + i, y, TileID.Stone, mute: true, forced: true);
			for (int hit = 0; hit < 10 && Main.tile[x + i, y].HasTile; hit++)
				player.PickTile(x + i, y, 210);
			broken += Main.tile[x + i, y].HasTile ? 0 : 1;
		}
		foreach (int type in new[] { NPCID.Zombie, NPCID.BaldZombie, NPCID.BlueSlime, NPCID.Bunny, NPCID.KingSlime }) {
			NPC npc = Main.npc[NPC.NewNPC(null, (int)player.Center.X, (int)player.Center.Y - 200, type)];
			player.ApplyDamageToNPC(npc, 999999, 0f, 1);
		}
		// Lands on the player and is picked up during the next updates.
		Item.NewItem(null, player.Hitbox, ItemID.StoneBlock, 25);
		string text = stats.ToText(player, ItemTracker.Current.Found);
		var copy = new PlayStats();
		copy.Load(stats.Save());
		File.WriteAllText(folder + "/stats.txt", $"broken={broken} same after reload={copy.Save().OrderBy(l => l).SequenceEqual(stats.Save().OrderBy(l => l))}\n"
			+ string.Join("\n", stats.Save()) + "\n\n" + text);
	}

	/// <summary>With other mods installed: their tab, the order of their bosses and the pinned recipe in the game.</summary>
	void ModsTest(string folder, CodexSystem system, int step)
	{
		var names = CodexDatabase.Mods;
		if (step == 1) {
			Capture(folder + "/pin.png");
			ItemTracker.Current.Pin(ItemID.Torch, 0);
			Main.playerInventory = true;
		}
		else if (step == 2) {
			Capture(folder + "/pin-inventory.png");
			Main.playerInventory = false;
			File.AppendAllText(folder + "/checks.txt", $"mods={string.Join(",", names)} recipes={Recipe.numRecipes} built with={CodexDatabase.BuiltWith}\n" + string.Join("\n", CodexDatabase.Tracked.Where(e => e.Mod != CodexDatabase.Game)
				.Select(e => $"  {e.Mod}/{Lang.GetItemNameValue(e.Type)}: {Loc.StageName(e.Stage)} ({(int)e.Stage}) {string.Join(" | ", e.Sources.Select(s => $"{s.Kind} {s.Name} {s.Rate} {s.Details}"))}"))
				+ $"\n  Zenith stays: {CodexDatabase.Get(ItemID.Zenith).Stage}\n");
			system.Toggle(names.Count > 1 ? ItemID.Search.GetId("CodexTestMod/LateSword") : ItemID.Wood);
		}
		else if (step == 3) {
			Capture(folder + "/mods.png");
			CodexConfig.Current.Language = CodexLanguage.English;
			system._ui.ShowMod(0);
		}
		else if (step == 4) {
			Capture(folder + "/tab-game.png");
			int type = names.Count > 1 ? ItemID.Search.GetId("CodexTestMod/WoodThing") : ItemID.Torch;
			var tracker = ItemTracker.Current;
			tracker.Found.Remove(type);
			tracker.Pin(type, 0);
			tracker.Mark(new Item(type));
			File.AppendAllText(folder + "/checks.txt", $"next mod item={Lang.GetItemNameValue(tracker.Pinned)}\n");
			File.WriteAllText(folder + "/done.txt", "ok");
		}
	}

	static void Capture(string path)
	{
		GraphicsDevice device = Main.instance.GraphicsDevice;
		int width = device.PresentationParameters.BackBufferWidth, height = device.PresentationParameters.BackBufferHeight;
		var pixels = new Color[width * height];
		device.GetBackBufferData(pixels);
		for (int i = 0; i < pixels.Length; i++)
			pixels[i].A = 255;
		using var texture = new Texture2D(device, width, height);
		texture.SetData(pixels);
		using var file = File.Create(path);
		texture.SaveAsPng(file, width, height);
	}
}
#endif
