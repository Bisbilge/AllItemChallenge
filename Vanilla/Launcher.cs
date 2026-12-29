using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AllItemsChallenge;

/// <summary>Starts the player's own, unmodified Terraria.exe with the mod loaded next to it.</summary>
static class Launcher
{
	static readonly Dictionary<string, Assembly> Loaded = new();
	static Assembly _game;

	[STAThread]
	static int Main(string[] args)
	{
		try {
			string folder = FindGame();
			if (folder == null) {
				Fail("Terraria was not found. Put AllItemsChallenge.exe into the folder that contains Terraria.exe and start it from there.");
				return 1;
			}
			Directory.SetCurrentDirectory(folder);
			AppDomain.CurrentDomain.AssemblyResolve += Resolve;
			_game = Assembly.LoadFrom(Path.Combine(folder, "Terraria.exe"));
			PointContentTo(folder);
			PreferFastGraphicsCard();
			Start(args);
			return 0;
		}
		catch (Exception e) {
			Fail("Terraria could not be started with the mod. This version of the game may not be supported yet.\n\n" + e);
			return 1;
		}
	}

	static void Fail(string message) => MessageBox.Show(message, "All Items Challenge", MessageBoxButtons.OK, MessageBoxIcon.Error);

	static string FindGame()
	{
		var folders = new List<string> { AppDomain.CurrentDomain.BaseDirectory };
		if (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) is string steam) {
			folders.Add(Path.Combine(steam, @"steamapps\common\Terraria"));
			string libraries = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
			if (File.Exists(libraries))
				foreach (Match match in Regex.Matches(File.ReadAllText(libraries), "\"path\"\\s+\"([^\"]+)\""))
					folders.Add(Path.Combine(match.Groups[1].Value.Replace(@"\\", @"\"), @"steamapps\common\Terraria"));
		}
		return folders.FirstOrDefault(folder => File.Exists(Path.Combine(folder, "Terraria.exe")));
	}

	/// <summary>Terraria carries its libraries inside its executable. Each is loaded once, so the game and the mod share it.</summary>
	static Assembly Resolve(object sender, ResolveEventArgs e)
	{
		string name = new AssemblyName(e.Name).Name;
		if (name == "Terraria")
			return _game;
		if (Loaded.TryGetValue(name, out Assembly assembly) || _game == null)
			return assembly;
		string resource = _game.GetManifestResourceNames().FirstOrDefault(r => r.EndsWith("." + name + ".dll"));
		if (resource == null)
			return null;
		using Stream stream = _game.GetManifestResourceStream(resource);
		var data = new byte[stream.Length];
		for (int read = 0; read < data.Length;)
			read += stream.Read(data, read, data.Length - read);
		return Loaded[name] = Assembly.Load(data);
	}

	/// <summary>XNA looks for the game's files next to the program that was started, which is the mod.</summary>
	static void PointContentTo(string folder)
	{
		Type location = typeof(Microsoft.Xna.Framework.TitleContainer).Assembly.GetType("Microsoft.Xna.Framework.TitleLocation");
		location.GetField("_titleLocation", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, folder);
	}

	/// <summary>
	/// On laptops with two graphics cards the NVIDIA driver knows Terraria.exe by name, but not this program, and would leave
	/// it on the slow one. A program that has the driver's library loaded gets the fast card. Nothing is changed in Windows.
	/// </summary>
	static void PreferFastGraphicsCard()
	{
#if DUMP
		if (Environment.GetEnvironmentVariable("ITEMCODEX_SLOW") != null)
			return;
#endif
		// Not there without an NVIDIA card, which is fine.
		LoadLibraryEx("nvapi.dll", IntPtr.Zero, SearchSystem32);
	}

	const uint SearchSystem32 = 0x800;

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	static extern IntPtr LoadLibraryEx(string file, IntPtr reserved, uint flags);

	[MethodImpl(MethodImplOptions.NoInlining)]
	static void Start(string[] args)
	{
		// The same first steps as Program.LaunchGame: the game's classes read these as soon as the mod touches them.
		Terraria.Program.LaunchParameters = Terraria.Utils.ParseArguements(args);
		Terraria.Program.SavePath = Terraria.Program.LaunchParameters.TryGetValue("-savedirectory", out string path) ? path
			: ReLogic.OS.Platform.Get<ReLogic.OS.IPathService>().GetStoragePath("Terraria");
		Terraria.Localization.LanguageManager.Instance.SetLanguage(Terraria.Localization.GameCulture.DefaultCulture);
		CodexSystem.Install();
#if DUMP
		if (Environment.GetEnvironmentVariable("ITEMCODEX_SHOTS") != null) {
			VanillaTest.RunWithoutSteam();
			return;
		}
#endif
		_game.GetType("Terraria.WindowsLaunch").GetMethod("Main", BindingFlags.Static | BindingFlags.NonPublic)
			.Invoke(null, new object[] { args });
	}
}
