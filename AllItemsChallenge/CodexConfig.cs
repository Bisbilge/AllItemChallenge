using System.ComponentModel;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace AllItemsChallenge;

public class CodexConfig : ModConfig
{
	public static CodexConfig Current => ModContent.GetInstance<CodexConfig>();

	public override ConfigScope Mode => ConfigScope.ClientSide;

	[DefaultValue(CodexLanguage.English)]
	public CodexLanguage Language;

	[DefaultValue(true)]
	public bool NewItemMessage;
}
