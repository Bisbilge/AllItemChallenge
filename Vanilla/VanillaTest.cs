#if DUMP
using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.IO;

namespace AllItemChallenge;

/// <summary>Development aid (built with DUMP): plays a throwaway character, checks what is counted and takes screenshots.</summary>
static class VanillaTest
{
	static readonly string Folder = Environment.GetEnvironmentVariable("ITEMCODEX_SHOTS");
	static readonly int[] Items = { 0, ItemID.Zenith, ItemID.SlimeStaff, ItemID.DemoniteOre, ItemID.KingSlimeBossBag, ItemID.FlamingArrow };
	static int _menu, _frame, _rounds;
	static uint _last;
	static bool _hooked;

	/// <summary>The steps of Program.RunGame, but without Steam: no account, achievements or cloud saves are involved.</summary>
	public static void RunWithoutSteam()
	{
		foreach (string library in new[] { "msvcr100.dll", "msvcp100.dll", "d3dx9_41.dll", "X3DAudio1_7.dll" })
			typeof(WindowsLaunch).GetMethod("Preload", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, new object[] { library });
		var game = new Main();
		// Reading the screen back needs this profile.
		Main.graphics.GraphicsProfile = GraphicsProfile.HiDef;
		Lang.InitializeLegacyLocalization();
		Terraria.Social.SocialAPI.Initialize(Terraria.Social.SocialMode.None);
		Terraria.Initializers.LaunchInitializer.LoadParameters(game);
		Main.OnEnginePreload += Program.StartForceLoad;
		game.Run();
	}

	static void Log(string text) => File.AppendAllText(Folder + "/checks.txt", text + "\n");

	static bool Same(ItemTracker a, ItemTracker b) => a.Found.SetEquals(b.Found)
		&& a.Stats.Save().Where(l => !l.StartsWith("sum/time")).OrderBy(l => l).SequenceEqual(b.Stats.Save().Where(l => !l.StartsWith("sum/time")).OrderBy(l => l));

	public static void Step()
	{
		if (Folder == null)
			return;
		if (!_hooked) {
			_hooked = true;
			Main.OnPostDraw += Draw;
		}
	}

	static void Draw(GameTime time)
	{
		try {
			if (Main.gameMenu)
				Menu();
			else
				World();
		}
		catch (Exception e) {
			File.WriteAllText(Folder + "/error.txt", e.ToString());
		}
	}

	static void Menu()
	{
		if (++_menu != 120)
			return;
		if (_rounds++ == 0)
			PlayerFileData.CreateAndSave(new Player { name = "Test" });
		Main.LoadPlayers();
		Main.LoadWorlds();
		Log($"menu: players={Main.PlayerList.Count} worlds={Main.WorldList.Count} save={Main.SavePath}");
		// Never anything but the character made above, in the throwaway folder.
		PlayerFileData test = Main.PlayerList.Single(p => p.Name == "Test" && !p.IsCloudSave && p.Path.StartsWith(Main.SavePath));
		Main.SelectPlayer(test);
		Main.WorldList.First(w => !w.IsCloudSave).SetAsActive();
		WorldGen.playWorld();
	}

	static void World()
	{
		_frame++;
		Player player = Main.LocalPlayer;
		CodexSystem system = CodexSystem.Instance;
		if (_rounds == 2) {
			// Entered for the second time: everything must have come back from the file.
			if (_frame == 30) {
				Log($"after rejoin: found={ItemTracker.Current.Found.Count} zombies={ItemTracker.Current.Stats["enemy/Zombie"]}");
				File.WriteAllText(Folder + "/done.txt", "ok");
			}
			return;
		}
		if (_frame == 20) {
			Log($"version={Main.versionNumber} tracked={CodexDatabase.Tracked.Count} of {ItemID.Count} estimated={CodexDatabase.Tracked.Count(e => e.Estimated)} focus={Main.instance.IsActive}");
			Dump();
		}
		if (_frame == 60)
			player.inventory[10].SetDefaults(ItemID.TerraBlade);
		if (_frame == 110)
			Capture("popup");
		int shot = _frame / 20 - 6;
		if (shot >= 0 && shot < Items.Length) {
			if (_frame % 20 == 0)
				system.Toggle(Items[shot]);
			if (_frame % 20 == 15)
				Capture("shot" + shot);
		}
		if (_frame == 245) {
			CodexConfig.Current.Language = CodexLanguage.Turkish;
			Log($"search zenith={system._ui.SearchCount("zenith")} none={system._ui.SearchCount("qqqq")} all={system._ui.SearchCount("")}");
			Item.NewItem(null, player.Center, ItemID.StoneBlock, 25);
			system._ui.ShowStats();
		}
		if (_frame == 290) {
			Log($"picked up={ItemTracker.Current.Stats["sum/picked"]} (25 expected)");
			Actions(player);
		}
		if (_frame == 330) {
			Capture("stats");
			File.WriteAllText(Folder + "/stats.txt", ItemTracker.Current.Stats.ToText(player, ItemTracker.Current.Found));
			system.Close();
		}
		if (_frame == 340) {
			Storage.Save(Main.ActivePlayerFileData, ItemTracker.Current);
			Log($"file round trip={Same(ItemTracker.Current, Storage.Load(Main.ActivePlayerFileData))}");
			_menu = 0;
			_frame = 0;
			_rounds = 1;
			WorldGen.SaveAndQuit();
		}
	}

	/// <summary>Real mining, killing and picking up through the game's own methods.</summary>
	static void Actions(Player player)
	{
		player.inventory[player.selectedItem].SetDefaults(ItemID.Picksaw);
		int x = (int)(player.Center.X / 16f), y = (int)(player.Bottom.Y / 16f) + 6, broken = 0;
		for (int i = 0; i < 5; i++) {
			WorldGen.KillTile(x + i, y, false, false, true);
			WorldGen.PlaceTile(x + i, y, TileID.Stone, true, true);
			for (int hit = 0; hit < 10 && Main.tile[x + i, y].active(); hit++)
				player.PickTile(x + i, y, 210);
			broken += Main.tile[x + i, y].active() ? 0 : 1;
		}
		foreach (int type in new int[] { NPCID.Zombie, NPCID.BaldZombie, NPCID.BlueSlime, NPCID.Bunny }) {
			NPC npc = Main.npc[NPC.NewNPC(null, (int)player.Center.X, (int)player.Center.Y - 200, type)];
			player.ApplyDamageToNPC(npc, 99999, 0f, 1, false);
		}
		Log($"broken={broken}");
	}

	static void Dump()
	{
		using var writer = new StreamWriter(Folder + "/dump.txt");
		foreach (ItemEntry e in CodexDatabase.Tracked)
			writer.WriteLine(string.Join("\t", e.Type, ItemID.Search.GetName(e.Type), e.Stage, e.Depth, e.Estimated ? "EST" : "", e.Recipes.Count,
				string.Join(" | ", e.Sources.Take(6).Select(s => $"{s.Kind}:{s.Name}@{s.Stage} {s.Quantity} {s.Rate} ({s.Details})"))));
	}

	static void Capture(string name)
	{
		GraphicsDevice device = Main.instance.GraphicsDevice;
		int width = device.PresentationParameters.BackBufferWidth, height = device.PresentationParameters.BackBufferHeight;
		var pixels = new Color[width * height];
		device.GetBackBufferData(pixels);
		for (int i = 0; i < pixels.Length; i++)
			pixels[i].A = 255;
		using var texture = new Texture2D(device, width, height);
		texture.SetData(pixels);
		using var file = File.Create($"{Folder}/{name}.png");
		texture.SaveAsPng(file, width, height);
	}
}
#endif
