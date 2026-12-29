using Terraria;
using Terraria.GameInput;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace AllItemsChallenge;

/// <summary>Connects a character to its <see cref="ItemTracker"/> and saves it with the character.</summary>
public class CodexPlayer : ModPlayer
{
	public readonly ItemTracker Tracker = new();

	public override void ProcessTriggers(TriggersSet triggersSet)
	{
		if (CodexSystem.ToggleKey.JustPressed)
			CodexSystem.Instance.Toggle(Main.HoverItem?.type ?? 0);
	}

	public override void OnEnterWorld()
	{
		CodexSystem.AssignDefaultKey();
		Tracker.EnterWorld();
	}

	public override bool OnPickup(Item item)
	{
		Tracker.Mark(item);
		return true;
	}

	public override void PostUpdate()
	{
		if (Player.whoAmI == Main.myPlayer)
			Tracker.Tick(Player);
	}

	public override void SaveData(TagCompound tag)
	{
		tag["found"] = Tracker.SaveFound();
		tag["stats"] = Tracker.Stats.Save();
		tag["pin"] = Tracker.SavePin();
	}

	public override void LoadData(TagCompound tag) => Tracker.Load(tag.GetList<string>("found"), tag.GetList<string>("stats"), tag.GetString("pin"));
}
