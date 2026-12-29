using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework.Input;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Terraria;
using Terraria.IO;

namespace AllItemsChallenge;

/// <summary>Settings, kept in a text file next to the progress.</summary>
public class CodexConfig
{
	public static CodexConfig Current { get; private set; } = new();

	[JsonConverter(typeof(StringEnumConverter))]
	public CodexLanguage Language = CodexLanguage.English;
	public bool NewItemMessage = true;
	[JsonConverter(typeof(StringEnumConverter))]
	public Keys Key = Keys.K;

	static string FilePath => Path.Combine(Storage.Folder, "config.json");

	public static void Load() => Current = Storage.Read<CodexConfig>(FilePath) ?? new();

	public void Save() => Storage.Write(FilePath, this);
}

/// <summary>Progress lives in files of its own, so the game's own saves are never touched.</summary>
public static class Storage
{
	class Progress
	{
		public long PlayTime;
		public List<string> Found = new(), Stats = new();
		public string Pin = "";
	}

	public static string Folder => Path.Combine(Program.SavePath, "AllItemsChallenge");

	static string PathOf(PlayerFileData file) => Path.Combine(Folder, "Players", Path.GetFileNameWithoutExtension(file.Path) + ".json");

	public static ItemTracker Load(PlayerFileData file)
	{
		var tracker = new ItemTracker();
		string path = PathOf(file);
		Progress progress = Read<Progress>(path);
		if (progress == null)
			return tracker;
		if (file.GetPlayTime() + TimeSpan.FromHours(1) < TimeSpan.FromTicks(progress.PlayTime)
			|| file.GetPlayTime() < TimeSpan.FromMinutes(1) && progress.PlayTime > TimeSpan.FromMinutes(5).Ticks) {
			// Another character that got the name of a deleted one: keep the old progress aside and start over.
			File.Copy(path, Path.ChangeExtension(path, DateTime.Now.ToString("yyyyMMddHHmmss") + ".old"), true);
			return tracker;
		}
		tracker.Load(progress.Found, progress.Stats, progress.Pin);
		return tracker;
	}

	public static void Save(PlayerFileData file, ItemTracker tracker) =>
		Write(PathOf(file), new Progress { PlayTime = file.GetPlayTime().Ticks, Found = tracker.SaveFound(), Stats = tracker.Stats.Save(), Pin = tracker.SavePin() });

	/// <summary>Null when the file does not exist; an unreadable one is set aside rather than overwritten.</summary>
	public static T Read<T>(string path) where T : class
	{
		if (!File.Exists(path))
			return null;
		try {
			return JsonConvert.DeserializeObject<T>(File.ReadAllText(path));
		}
		catch (JsonException) {
			File.Copy(path, path + ".broken", true);
			return null;
		}
	}

	/// <summary>Writes to a second file first, so that a crash cannot leave a half-written one.</summary>
	public static void Write(string path, object value)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		File.WriteAllText(path + ".tmp", JsonConvert.SerializeObject(value, Formatting.Indented));
		if (File.Exists(path))
			File.Replace(path + ".tmp", path, null);
		else
			File.Move(path + ".tmp", path);
	}
}
