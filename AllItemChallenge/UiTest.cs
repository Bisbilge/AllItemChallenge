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

namespace AllItemChallenge;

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
				if (++_menuFrames == 60) {
					string glyphs = "ğĞşŞıİöüçÖÜÇ–×";
					File.WriteAllText(folder + "/glyphs.txt", string.Concat(glyphs.Where(c => !FontAssets.MouseText.Value.IsCharacterSupported(c))));
					var player = new Player { name = "Test" };
					PlayerFileData.CreateAndSave(player);
					Main.LoadPlayers();
					Main.LoadWorlds();
					Main.SelectPlayer(Main.PlayerList[0]);
					Main.WorldList[0].SetAsActive();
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
					File.AppendAllText(folder + "/checks.txt", $"search zenith={system._ui.SearchCount("zenith")} empty={system._ui.SearchCount("qqqq")} all={system._ui.SearchCount("")}\n");
					File.WriteAllText(folder + "/done.txt", "ok");
					return;
				}
				Capture($"{folder}/shot{shot}.png");
			}
		}
		catch (Exception e) {
			File.WriteAllText(folder + "/error.txt", e.ToString());
		}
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
