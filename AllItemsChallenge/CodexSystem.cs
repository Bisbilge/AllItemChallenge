using System.Collections.Generic;
using System.IO;
using System.Linq;
using AllItemsChallenge.UI;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace AllItemsChallenge;

public class CodexSystem : ModSystem
{
	public static CodexSystem Instance => ModContent.GetInstance<CodexSystem>();
	public static ItemTracker CurrentTracker => Main.LocalPlayer.TryGetModPlayer(out CodexPlayer player) ? player.Tracker : null;

	public static void Notify(IInGameNotification message) => InGameNotificationsTracker.AddNotification(message);
	/// <summary>Keeps the mouse wheel from changing the selected item this frame.</summary>
	public static void LockScroll() => PlayerInput.LockVanillaMouseScroll("AllItemsChallenge/Codex");

	public static ModKeybind ToggleKey { get; private set; }

	UserInterface _interface;
	internal CodexUI _ui;
	GameTime _lastUpdate;

	public override void Load()
	{
		ToggleKey = KeybindLoader.RegisterKeybind(Mod, "OpenCodex", "K");
		if (!Main.dedServ)
			_interface = new UserInterface();
	}

	public override void Unload() => ToggleKey = null;

	/// <summary>
	/// tModLoader leaves the keys of newly added mods unbound, so the default is set here. Only once:
	/// a small file remembers it, so a key the player removes later stays removed.
	/// </summary>
	internal static void AssignDefaultKey()
	{
		string marker = Path.Combine(Main.SavePath, "AllItemsChallenge", "key-assigned.txt");
		if (File.Exists(marker))
			return;
		var bindings = PlayerInput.CurrentProfile.InputModes[InputMode.Keyboard].KeyStatus;
		// The game adds the keys of mods when it first reads the input; until then, leave it for the next world.
		if (!bindings.TryGetValue($"{Instance.Mod.Name}/OpenCodex", out List<string> keys))
			return;
		if (keys.Count == 0) {
			bool taken = bindings.Values.Any(used => used.Contains("K"));
			if (taken) {
				Main.NewText(Loc.T("Settings.KeyTaken"), Color.Gold);
			}
			else {
				keys.Add("K");
				PlayerInput.Save();
				Main.NewText(Loc.T("Settings.KeyAssigned"), Color.Gold);
			}
		}
		try {
			Directory.CreateDirectory(Path.GetDirectoryName(marker));
			File.WriteAllText(marker, "The default key was offered once. Change it under Settings > Controls.");
		}
		catch (IOException) { }
	}

#if DUMP
	public override void PostSetupRecipes()
	{
		// Only the headless server dumps; the client keeps the real code path below.
		if (!Main.dedServ)
			return;
		CodexDatabase.Build(Mod.GetFileBytes);
		Dump.Write();
	}
#endif

	public override void OnWorldLoad()
	{
		if (!Main.dedServ && !CodexDatabase.Ready)
			CodexDatabase.Build(Mod.GetFileBytes);
	}

	public override void OnWorldUnload() => Close();

	/// <summary>Opens the codex, on a given item if there is one; closes it when already open.</summary>
	public void Toggle(int item)
	{
		bool open = _interface.CurrentState != null;
		if (open && item <= 0) {
			Close();
			return;
		}
		if (!CodexDatabase.Ready)
			return;
		if (!open) {
			Main.playerInventory = false;
			_ui ??= new CodexUI(this);
			_interface.SetState(_ui);
			SoundOnOpen();
		}
		if (item > 0)
			_ui.ShowItem(item);
	}

	static void SoundOnOpen() => Terraria.Audio.SoundEngine.PlaySound(SoundID.MenuOpen);

	public void Close()
	{
		if (_interface?.CurrentState == null)
			return;
		_interface.SetState(null);
		if (!Main.gameMenu)
			Terraria.Audio.SoundEngine.PlaySound(SoundID.MenuClose);
	}

	public override void UpdateUI(GameTime gameTime)
	{
		_lastUpdate = gameTime;
		if (_interface?.CurrentState == null)
			return;
		if (PlayerInput.Triggers.JustPressed.Inventory)
			Close();
		else
			_interface.Update(gameTime);
	}

	public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
	{
		int index = layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");
		if (index < 0)
			return;
		layers.Insert(index, new LegacyGameInterfaceLayer("AllItemsChallenge: Codex", () => {
			if (_interface?.CurrentState == null)
				PinnedRecipe.Draw(Main.spriteBatch);
			else if (_lastUpdate != null)
				_interface.Draw(Main.spriteBatch, _lastUpdate);
			return true;
		}, InterfaceScaleType.UI));
	}
}
