using Terraria;
using Terraria.ModLoader;

namespace AllItemsChallenge;

public class AllItemsChallenge : Mod
{
	public override void Load()
	{
		if (!Main.dedServ)
			PlayStats.Hook(() => CodexSystem.CurrentTracker?.Stats);
	}

	public override void Unload()
	{
		PlayStats.Unhook();
		CodexDatabase.Clear();
	}
}
