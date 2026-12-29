using System.Collections.Generic;
using System.IO;

namespace AllItemsChallenge;

/// <summary>Reads the mod's texts from the same file tModLoader uses (a simple subset of Hjson).</summary>
public static class Texts
{
	static Dictionary<string, string> _texts;

	public static string Get(string key, params object[] args)
	{
		_texts ??= Parse(new StreamReader(Files.Open("Texts.hjson")));
		return _texts.TryGetValue(key, out string text) ? args.Length == 0 ? text : string.Format(text, args) : key;
	}

	static Dictionary<string, string> Parse(TextReader reader)
	{
		var texts = new Dictionary<string, string>();
		var path = new Stack<string>();
		path.Push("");
		while (reader.ReadLine() is string line) {
			line = line.Trim();
			if (line == "}")
				path.Pop();
			int split = line.IndexOf(':');
			if (split < 0 || line[0] is '#' or '/')
				continue;
			string key = path.Peek() + line.Substring(0, split).Trim(), value = line.Substring(split + 1).Trim();
			if (value == "{")
				path.Push(key + ".");
			else
				texts[key] = value.Length > 1 && value[0] == '"' ? value.Substring(1, value.Length - 2).Replace("\\\"", "\"").Replace(@"\\", @"\") : value;
		}
		return texts;
	}
}

/// <summary>Files embedded in the mod's executable.</summary>
public static class Files
{
	public static Stream Open(string name) => typeof(Files).Assembly.GetManifestResourceStream(name);

	public static byte[] Read(string name)
	{
		using Stream stream = Open(name);
		var data = new MemoryStream();
		stream.CopyTo(data);
		return data.ToArray();
	}
}
