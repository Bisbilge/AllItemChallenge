using System.Collections.Generic;
using System.Linq;
using AllItemsChallenge.UI;
using Terraria;
using Terraria.ID;

namespace AllItemsChallenge;

/// <summary>Remembers which items a character has ever owned, and its statistics.</summary>
public class ItemTracker
{
	/// <summary>The tracker of the character being played.</summary>
	public static ItemTracker Current => CodexSystem.CurrentTracker;

	public readonly HashSet<int> Found = new();
	public readonly PlayStats Stats = new();
	/// <summary>Items of mods that are currently disabled; kept so their progress is not lost.</summary>
	readonly List<string> _unknown = new();
	/// <summary>Found but not announced yet.</summary>
	readonly List<int> _unannounced = new();
	ItemFoundPopup _popup;
	bool _silent;
	int _timer;

	/// <summary>Item shown next to the minimap, or 0, and which of its recipes.</summary>
	public int Pinned { get; private set; }
	public int PinnedRecipe { get; private set; }

	public void Pin(int type, int recipe)
	{
		(Pinned, PinnedRecipe) = (type, recipe);
		Version++;
	}

	public void Unpin() => Pin(0, 0);

	/// <summary>Once the pinned item is found, the next missing one of the list takes its place.</summary>
	void PinNext()
	{
		ItemEntry next = CodexDatabase.NextMissing(Pinned, Found);
		if (next == null)
			Unpin();
		else
			Pin(next.Type, CodexDatabase.PreferredRecipeIndex(next));
	}

	/// <summary>Changes whenever <see cref="Found"/> does.</summary>
	public int Version { get; private set; }

#if DUMP
	public bool MessageActive => _popup is { ShouldBeRemoved: false };
#endif

	public void EnterWorld()
	{
		// The first time a character is seen, what it already carries is recorded without a message.
		_silent = Found.Count == 0;
		_unannounced.Clear();
		_popup = null;
	}

	/// <summary>Called once per game tick.</summary>
	public void Tick(Player player)
	{
		Stats.Tick(player);
		if (++_timer < 30)
			return;
		_timer = 0;
		Mark(Main.mouseItem);
		Mark(player.inventory);
		Mark(player.armor);
		Mark(player.dye);
		Mark(player.miscEquips);
		Mark(player.miscDyes);
		foreach (var loadout in player.Loadouts) {
			Mark(loadout.Armor);
			Mark(loadout.Dye);
		}
		Mark(player.bank.item);
		Mark(player.bank2.item);
		Mark(player.bank3.item);
		Mark(player.bank4.item);
		if (player.chest >= 0 && Main.chest[player.chest]?.item is Item[] chest)
			Mark(chest);
		_silent = false;
		Announce();
	}

	/// <summary>Shows one message at a time; whatever is found meanwhile is grouped into the next one.</summary>
	void Announce()
	{
		if (!CodexConfig.Current.NewItemMessage)
			_unannounced.Clear();
		if (_unannounced.Count == 0 || _popup is { ShouldBeRemoved: false })
			return;
		_popup = new ItemFoundPopup(_unannounced[0], _unannounced.Count - 1);
		_unannounced.Clear();
		CodexSystem.Notify(_popup);
		GameApi.Play(SoundID.AchievementComplete);
	}

	void Mark(Item[] items)
	{
		foreach (Item item in items)
			Mark(item);
	}

	public void Mark(Item item)
	{
		if (item == null || item.IsAir)
			return;
		int type = NaturalSources.Canonical(item.type);
		if (!Found.Add(type))
			return;
		Version++;
		if (type == Pinned)
			PinNext();
		if (!_silent && CodexDatabase.IsTracked(type))
			_unannounced.Add(type);
	}

	public void ToggleFound(int type)
	{
		if (!Found.Remove(type) && Found.Add(type) && type == Pinned)
			PinNext();
		Version++;
	}

	public List<string> SaveFound() => Found.Select(ItemID.Search.GetName).Concat(_unknown).ToList();

	public string SavePin() => Pinned > 0 ? ItemID.Search.GetName(Pinned) + "=" + PinnedRecipe : "";

	public void Load(IEnumerable<string> found, IEnumerable<string> stats, string pin)
	{
		Unpin();
		int split = pin?.LastIndexOf('=') ?? -1;
		if (split > 0 && ItemID.Search.TryGetId(pin.Substring(0, split), out int pinned) && int.TryParse(pin.Substring(split + 1), out int recipe) && recipe >= 0)
			Pin(pinned, recipe);
		Found.Clear();
		_unknown.Clear();
		foreach (string name in found) {
			if (ItemID.Search.TryGetId(name, out int id))
				Found.Add(id);
			else
				_unknown.Add(name);
		}
		Stats.Load(stats);
		Version++;
	}
}
