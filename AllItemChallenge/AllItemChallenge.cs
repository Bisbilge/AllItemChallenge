using Terraria;
using Terraria.ModLoader;

namespace AllItemChallenge;

public class AllItemChallenge : Mod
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
