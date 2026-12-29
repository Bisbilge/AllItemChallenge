using Terraria;
using Terraria.Localization;

namespace AllItemsChallenge;

public enum CodexLanguage { English, Turkish }

/// <summary>Terraria has no Turkish culture, so the mod's own texts are picked by a config option.</summary>
public static class Loc
{
	public static bool Turkish => CodexConfig.Current.Language == CodexLanguage.Turkish;

	public static string T(string key, params object[] args)
	{
		string language = Turkish ? "TR" : "EN";
		#if VANILLA
		return Texts.Get($"{language}.{key}", args);
#else
		return Language.GetTextValue($"Mods.AllItemsChallenge.{language}.{key}", args);
#endif
	}

	public static string StageName(Stage stage) => stage switch {
		Stage.PreBoss => T("PreBoss"),
		Stage.Other => T("OtherStage"),
		Stage.EvilBoss => Lang.GetNPCNameValue(Terraria.ID.NPCID.EaterofWorldsHead) + " / " + Lang.GetNPCNameValue(Terraria.ID.NPCID.BrainofCthulhu),
		Stage.Golem => Lang.GetNPCNameValue(Terraria.ID.NPCID.Golem),
		Stage.Twins => Language.GetTextValue("Enemies.TheTwins"),
		Stage.MoonLord => Language.GetTextValue("Enemies.MoonLord"),
		_ => Stages.ModBosses.TryGetValue(stage, out var boss) ? boss.Name.ToString() : Lang.GetNPCNameValue(Stages.NpcOf(stage))
	};
}
