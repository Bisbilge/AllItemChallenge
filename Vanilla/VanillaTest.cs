#if DUMP
using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.IO;
using AllItemsChallenge.UI;

namespace AllItemsChallenge;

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

	// ---- Clicks and speed (ITEMCODEX_PLAY) ----

	static readonly bool Play = Environment.GetEnvironmentVariable("ITEMCODEX_PLAY") != null;
	static readonly System.Diagnostics.Stopwatch Clock = new();
	static int _clickStep, _clickTick, _draws, _ticks;
	static Vector2? _mouse;
	static bool _press, _inputHooked;
	public static double ModTime;

	/// <summary>Stands in for the mouse right after the game has read its input, before anything uses it.</summary>
	static void FakeMouse()
	{
		_ticks++;
		if (_mouse is not Vector2 at)
			return;
		const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
		foreach (var (axis, value) in new[] { ("X", (int)(at.X * Main.UIScale)), ("Y", (int)(at.Y * Main.UIScale)) })
			typeof(Terraria.GameInput.PlayerInput).GetField("_originalMouse" + axis, hidden).SetValue(null, value);
		Main.mouseLeft = _press;
		Terraria.GameInput.PlayerInput.Triggers.Current.MouseLeft = _press;
	}

	static void Measure(string name)
	{
		double seconds = Clock.Elapsed.TotalSeconds;
		Log($"{name}: {_draws / seconds:0} draws/s, {_ticks / seconds:0} updates/s, mod {ModTime / Math.Max(1, _draws):0.00} ms per frame");
		Reset();
	}

	static void Reset()
	{
		_draws = _ticks = 0;
		ModTime = 0;
		Clock.Restart();
	}

	static void PlayTest()
	{
		CodexSystem system = CodexSystem.Instance;
		if (!_inputHooked) {
			_inputHooked = true;
			Main.OnTickForInternalCodeOnly += FakeMouse;
			Log($"gpu={Main.instance.GraphicsDevice.Adapter.Description} profile={Main.instance.GraphicsDevice.GraphicsProfile} frameskip={Main.FrameSkipMode} scale={Main.UIScale} active={Main.instance.IsActive}");
			Reset();
		}
		_draws++;
		if (_clickStep == 0 && Clock.Elapsed.TotalSeconds > 4) {
			Reset();
			ItemTracker.Current.Pin(ItemID.AnkhShield, 0);
			_clickStep = 1;
		}
		else if (_clickStep == 1 && Clock.Elapsed.TotalSeconds > 6) {
			Measure("window closed");
			system.Toggle(0);
			_clickStep = 2;
		}
		else if (_clickStep == 2 && Clock.Elapsed.TotalSeconds > 6) {
			Measure("window open");
			_clickStep = 3;
			_clickTick = 0;
		}
		else if (_clickStep >= 3) {
			var targets = system._ui.ClickTargets();
			int index = _clickStep - 3;
			if (index >= targets.Count) {
				if (!PanelClicked())
					return;
				_mouse = null;
				Capture("clicks");
				ShareCard.Request(result => {
					Log($"card: {result}");
					File.WriteAllText(Folder + "/done.txt", "ok");
				});
				_clickStep = -1;
				return;
			}
			_clickTick++;
			_mouse = targets[index].At;
			_press = _clickTick is >= 8 and < 13;
			if (_clickTick == 7)
				_before = system._ui.State();
			if (_clickTick == 18) {
				string after = system._ui.State();
				Log($"click {targets[index].Name}: {(after != _before ? "ok" : "NOTHING")}  {_before} -> {after}  using={Main.LocalPlayer.UsingOrReusingItem} ui={Main.LocalPlayer.mouseInterface}");
				_clickTick = 0;
				_clickStep++;
			}
		}
	}

	static int _panelTick;

	/// <summary>With the inventory open, a left click on the pinned recipe opens it and the X removes it at any time.</summary>
	static bool PanelClicked()
	{
		CodexSystem system = CodexSystem.Instance;
		int tick = _panelTick++;
		_mouse = tick < 80 ? PinnedRecipe.Drawn.Center.ToVector2() : new Vector2(PinnedRecipe.Drawn.Right - 15, PinnedRecipe.Drawn.Y + 15);
		_press = false;
		if (tick is 0 or 40) {
			system.Close();
			Main.playerInventory = tick == 40;
			ItemTracker.Current.Pin(ItemID.AnkhShield, 0);
		}
		_press = tick is >= 8 and < 13 or >= 48 and < 53 or >= 88 and < 93;
		if (tick == 20)
			Log($"panel, inventory closed: opened={system.IsOpen} (False expected)");
		if (tick == 60) {
			Log($"panel, left click: opened={system.IsOpen} item={system._ui.SelectedItem == ItemID.AnkhShield}");
			system.Close();
		}
		if (tick == 100)
			Log($"panel, X with inventory closed: removed={ItemTracker.Current.Pinned == 0}");
		return tick >= 100;
	}

	static string _before;

	static void World()
	{
		if (Play) {
			PlayTest();
			return;
		}
		_frame++;
		Player player = Main.LocalPlayer;
		CodexSystem system = CodexSystem.Instance;
		if (_rounds == 2) {
			// Entered for the second time: everything must have come back from the file.
			if (_frame == 30) {
				Log($"after rejoin: pinned={ItemTracker.Current.Pinned} (8 expected) found={ItemTracker.Current.Found.Count} zombies={ItemTracker.Current.Stats["enemy/Zombie"]}");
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
			Log(PinTest(player));
			Log(NextTest());
			ItemTracker.Current.Pin(ItemID.AnkhShield, 0);
		}
		if (_frame == 350) {
			Capture("pin");
			Log("shows " + PinnedRecipe.Shown);
			ItemTracker.Current.Pin(ItemID.SlimeStaff, 0);
			Main.playerInventory = true;
		}
		if (_frame == 365)
{
			Capture("pin-inventory");
			Log("shows " + PinnedRecipe.Shown);
			ItemTracker.Current.Pin(ItemID.Torch, 0);
		}
		if (_frame == 370) {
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
