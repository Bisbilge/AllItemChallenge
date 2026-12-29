using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using AllItemsChallenge.UI;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.IO;
using Terraria.UI;

namespace AllItemsChallenge;

/// <summary>Runs the mod inside plain Terraria through the game's public events; no game code is changed.</summary>
public class CodexSystem
{
	const int SaveEvery = 60 * 60;
	const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;

	public static CodexSystem Instance { get; private set; }
	public static ItemTracker CurrentTracker => Instance?._tracker;

	static readonly FieldInfo Layers = typeof(Main).GetField("_gameInterfaceLayers", Hidden);
	static readonly FieldInfo Notifications = typeof(InGameNotificationsTracker).GetField("_notifications", Hidden);

	readonly UserInterface _interface = new();
#if DUMP
	public bool IsOpen => _interface.CurrentState != null;
#endif
	internal CodexUI _ui;
	ItemTracker _tracker;
	PlayerFileData _file;
	uint _lastTick;
	/// <summary>Real time between drawn frames. The game's own value only covers its last update, which can be far shorter.</summary>
	readonly Stopwatch _clock = Stopwatch.StartNew();
	TimeSpan _lastDraw;
	int _sinceSave, _lockedSlot = -1;
	bool _keyWasDown, _failed;

	public static void Install()
	{
		Instance = new CodexSystem();
		Main.OnTickForThirdPartySoftwareOnly += () => Instance.Guard(Instance.Tick);
		AppDomain.CurrentDomain.ProcessExit += (_, _) => Instance.Save();
		PlayStats.Hook(() => CurrentTracker?.Stats);
	}

	/// <summary>A mistake in the mod must not take the game down: it is written to a file and the mod stops.</summary>
	void Guard(Action action)
	{
		if (_failed)
			return;
		try {
#if DUMP
			long start = System.Diagnostics.Stopwatch.GetTimestamp();
#endif
			action();
#if DUMP
			VanillaTest.ModTime += (System.Diagnostics.Stopwatch.GetTimestamp() - start) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
#endif
		}
		catch (Exception e) {
			_failed = true;
			Directory.CreateDirectory(Storage.Folder);
			File.WriteAllText(Path.Combine(Storage.Folder, "error.txt"), $"{Main.versionNumber}\n{e}");
			if (!Main.gameMenu)
				Main.NewText("All Items Challenge stopped because of an error. See error.txt in " + Storage.Folder, 255, 120, 120);
		}
	}

	void Tick()
	{
#if DUMP
		VanillaTest.Step();
#endif
		if (Main.gameMenu) {
			LeaveWorld();
			return;
		}
		if (_tracker == null)
			EnterWorld();
		HandleKey();

		// The game raises the event far more often than it updates.
		if (Main.GameUpdateCount == _lastTick)
			return;
		_lastTick = Main.GameUpdateCount;
		AddLayer();
		if (_lockedSlot >= 0 && PlayerInput.ScrollWheelDelta != 0)
			Main.LocalPlayer.selectedItemState.Select(_lockedSlot);
		_lockedSlot = -1;
		if (Main.gamePaused)
			return;
		_tracker.Tick(Main.LocalPlayer);
		if (++_sinceSave >= SaveEvery)
			Save();
	}

	void EnterWorld()
	{
		if (!CodexDatabase.Ready) {
			CodexConfig.Load();
			CodexDatabase.Build(Files.Read);
		}
		_file = Main.ActivePlayerFileData;
		_tracker = Storage.Load(_file);
		_tracker.EnterWorld();
	}

	void LeaveWorld()
	{
		if (_tracker == null)
			return;
		Close();
		Save();
		_tracker = null;
		_ui = null;
	}

	void Save()
	{
		_sinceSave = 0;
		if (_tracker != null)
			Storage.Save(_file, _tracker);
	}

	void HandleKey()
	{
		bool down = Main.keyState.IsKeyDown(CodexConfig.Current.Key);
		bool typing = Main.drawingPlayerChat || Main.editSign || Main.editChest || Main.blockInput || PlayerInput.WritingText || SearchBox.Typing;
		if (down && !_keyWasDown && !typing && FocusHelper.AllowInputProcessing)
			Toggle(Main.HoverItem?.type ?? 0);
		_keyWasDown = down;
	}

	/// <summary>Opens the codex, on a given item if there is one; closes it when already open.</summary>
	public void Toggle(int item)
	{
		bool open = _interface.CurrentState != null;
		if (open && item <= 0) {
			Close();
			return;
		}
		if (_tracker == null)
			return;
		if (!open) {
			Main.playerInventory = false;
			_ui ??= new CodexUI(this);
			_interface.SetState(_ui);
			GameApi.Play(SoundID.MenuOpen);
		}
		if (item > 0)
			_ui.ShowItem(item);
	}

	public void Close()
	{
		if (_interface.CurrentState == null)
			return;
		_interface.SetState(null);
		if (!Main.gameMenu)
			GameApi.Play(SoundID.MenuClose);
	}

	public static void Notify(IInGameNotification message) => ((List<IInGameNotification>)Notifications.GetValue(null)).Add(message);

	/// <summary>Keeps the mouse wheel from changing the selected item: whatever it selects is undone on the next tick.</summary>
	public static void LockScroll() => Instance._lockedSlot = Main.LocalPlayer.selectedItem;

	void AddLayer()
	{
		const string name = "AllItemsChallenge: Codex";
		if (Layers.GetValue(Main.instance) is not List<GameInterfaceLayer> layers || layers.Exists(layer => layer.Name == name))
			return;
		int index = layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");
		if (index >= 0)
			layers.Insert(index, new LegacyGameInterfaceLayer(name, () => {
				Guard(DrawInterface);
				return true;
			}, InterfaceScaleType.UI));
	}

	void DrawInterface()
	{
		if (_interface.CurrentState == null) {
			PinnedRecipe.Draw(Main.spriteBatch);
			return;
		}
		if (PlayerInput.Triggers.JustPressed.Inventory || Main.playerInventory) {
			Main.playerInventory = false;
			Close();
			return;
		}
		// Updated here because the mouse position is already in interface coordinates.
		TimeSpan now = _clock.Elapsed;
		var time = new GameTime(now, now - _lastDraw);
		_lastDraw = now;
		_interface.Use();
		_interface.Update(time);
		if (_interface.CurrentState != null)
			_interface.Draw(Main.spriteBatch, time);
	}
}
