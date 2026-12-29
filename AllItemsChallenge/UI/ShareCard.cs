using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace AllItemsChallenge.UI;

/// <summary>Turns a character's progress into a picture for sharing: saved as a file and copied, ready to paste.</summary>
public static class ShareCard
{
	const int Width = 1200, Height = 675, Margin = 40;
	static readonly Color Background = new(22, 28, 54), Panel = new(38, 48, 88), Gold = new(255, 220, 90), Dim = new(170, 175, 200),
		Bar = new(70, 160, 90);

	static Action<string> _requested;

	/// <summary>Asks for a picture. It is made before the next frame, when nothing else is being drawn; then the result is told.</summary>
	public static void Request(Action<string> done) => _requested = done;

	/// <summary>Called at the start of every frame.</summary>
	public static void MakeRequested()
	{
		if (_requested == null)
			return;
		Action<string> done = _requested;
		_requested = null;
		if (Main.gameMenu || ItemTracker.Current == null)
			return;
		string result;
		try {
			result = Loc.T(Make() ? "Stats.ImageCopied" : "Stats.ImageSaved");
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or ExternalException) {
			result = Loc.T("Stats.ImageFailed", e.Message);
		}
		done(result);
	}

	/// <summary>Returns whether the picture was also copied.</summary>
	static bool Make()
	{
		GraphicsDevice device = Main.instance.GraphicsDevice;
		using var target = new RenderTarget2D(device, Width, Height);
		using var sb = new SpriteBatch(device);
		device.SetRenderTarget(target);
		try {
			device.Clear(Background);
			sb.Begin();
			Draw(sb);
			sb.End();
		}
		finally {
			device.SetRenderTarget(null);
		}

		var pixels = new Color[Width * Height];
		target.GetData(pixels);
		string folder = Folder();
		Directory.CreateDirectory(folder);
		string player = string.Concat(Main.LocalPlayer.name.Split(Path.GetInvalidFileNameChars()));
		using (FileStream file = File.Create(Path.Combine(folder, $"{player} {DateTime.Now:yyyy-MM-dd HH-mm-ss}.png")))
			target.SaveAsPng(file, Width, Height);
		return Environment.OSVersion.Platform == PlatformID.Win32NT && Copy(pixels);
	}

	static string Folder()
	{
#if DUMP
		if (Environment.GetEnvironmentVariable("ITEMCODEX_SHOTS") is string shots)
			return Path.Combine(shots, "card");
#endif
		string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
		return Path.Combine(pictures == "" ? Main.SavePath : pictures, "All Items Challenge");
	}

	static void Draw(SpriteBatch sb)
	{
		Player player = Main.LocalPlayer;
		ItemTracker tracker = ItemTracker.Current;
		var stages = CodexDatabase.ItemsOf(CodexDatabase.Game).GroupBy(e => e.Stage).OrderBy(g => g.Key)
			.Select(g => (Stage: g.Key, Found: g.Count(e => tracker.Found.Contains(e.Type)), Total: g.Count())).ToList();
		int found = stages.Sum(s => s.Found), total = stages.Sum(s => s.Total);

		Utils.DrawBorderStringBig(sb, "All Items Challenge", new Vector2(Margin, 30), Gold, 0.75f);
		string name = Render.Fit(player.name, 420, 1.5f);
		Render.Text(sb, name, Width - Margin - Render.TextWidth(name, 1.5f), 56, Color.White, 1.5f);

		string count = PlayStats.Share(found, total);
		Render.Text(sb, Loc.T("Stats.Items"), Margin, 112, Dim, 1.2f);
		Render.Text(sb, count, Width - Margin - Render.TextWidth(count, 1.3f), 112, Color.White, 1.3f);
		DrawBar(sb, new Rectangle(Margin, 132, Width - 2 * Margin, 26), found, total);

		const int columns = 4, gap = 12, tileHeight = 70;
		int tileWidth = (Width - 2 * Margin - (columns - 1) * gap) / columns, index = 0;
		foreach (var (label, value) in tracker.Stats.Highlights(player)) {
			var box = new Rectangle(Margin + index % columns * (tileWidth + gap), 176 + index / columns * (tileHeight + gap), tileWidth, tileHeight);
			index++;
			Render.Box(sb, box, Panel);
			Render.Text(sb, Render.Fit(label, box.Width - 24, 0.9f), box.X + 12, box.Y + 19, Dim, 0.9f);
			Render.Text(sb, Render.Fit(value, box.Width - 24, 1.35f), box.X + 12, box.Y + 47, Color.White, 1.35f);
		}

		int rows = (stages.Count + 1) / 2, columnWidth = (Width - 2 * Margin - 24) / 2;
		float rowHeight = Math.Min(30f, 290f / rows);
		for (int i = 0; i < stages.Count; i++) {
			var (stage, have, all) = stages[i];
			var box = new Rectangle(Margin + i / rows * (columnWidth + 24), (int)(346 + i % rows * rowHeight), columnWidth, (int)rowHeight - 3);
			DrawBar(sb, box, have, all);
			Render.StageIcon(sb, stage, new Vector2(box.X + 18, box.Center.Y), box.Height);
			string number = $"{have}/{all}";
			float numberWidth = Render.TextWidth(number, 0.9f);
			Render.Text(sb, Render.Fit(Loc.StageName(stage), box.Width - 56 - numberWidth, 0.9f), box.X + 38, box.Center.Y, Color.White, 0.9f);
			Render.Text(sb, number, box.Right - 8 - numberWidth, box.Center.Y, have == all ? Color.LightGreen : Color.White, 0.9f);
		}

		Render.Text(sb, Loc.T("Stats.ImageNote"), Margin, Height - 22, Dim, 0.75f);
		const string credit = "Mod: All Items Challenge - bisbilge";
		Render.Text(sb, credit, Width - Margin - Render.TextWidth(credit, 0.75f), Height - 22, Dim, 0.75f);
	}

	static void DrawBar(SpriteBatch sb, Rectangle area, int part, int whole)
	{
		Render.Box(sb, area, Panel);
		if (part > 0)
			Render.Box(sb, new Rectangle(area.X, area.Y, Math.Max(2, (int)(area.Width * (long)part / whole)), area.Height), Bar);
	}

	// ---- Clipboard: the game can only copy text, so the picture goes through Windows directly. ----

	const uint BitmapFormat = 8, Movable = 2;
	const int HeaderSize = 40;

	static bool Copy(Color[] pixels)
	{
		// A device independent bitmap: a header, then the rows from bottom to top as blue, green, red, unused.
		var data = new byte[HeaderSize + pixels.Length * 4];
		void Put(int at, int value) => BitConverter.GetBytes(value).CopyTo(data, at);
		Put(0, HeaderSize);
		Put(4, Width);
		Put(8, Height);
		Put(12, 1 | 32 << 16);
		Put(20, pixels.Length * 4);
		for (int y = 0, at = HeaderSize; y < Height; y++)
			for (int x = 0; x < Width; x++, at += 4) {
				Color c = pixels[(Height - 1 - y) * Width + x];
				data[at] = c.B;
				data[at + 1] = c.G;
				data[at + 2] = c.R;
				data[at + 3] = 255;
			}

		if (!OpenClipboard(IntPtr.Zero))
			return false;
		try {
			IntPtr memory = GlobalAlloc(Movable, (UIntPtr)(uint)data.Length);
			if (memory == IntPtr.Zero)
				return false;
			Marshal.Copy(data, 0, GlobalLock(memory), data.Length);
			GlobalUnlock(memory);
			EmptyClipboard();
			// From here on the memory belongs to Windows, unless it refuses it.
			if (SetClipboardData(BitmapFormat, memory) != IntPtr.Zero)
				return true;
			GlobalFree(memory);
			return false;
		}
		finally {
			CloseClipboard();
		}
	}

	[DllImport("user32.dll")] static extern bool OpenClipboard(IntPtr window);
	[DllImport("user32.dll")] static extern bool CloseClipboard();
	[DllImport("user32.dll")] static extern bool EmptyClipboard();
	[DllImport("user32.dll")] static extern IntPtr SetClipboardData(uint format, IntPtr memory);
	[DllImport("kernel32.dll")] static extern IntPtr GlobalAlloc(uint flags, UIntPtr bytes);
	[DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr memory);
	[DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr memory);
	[DllImport("kernel32.dll")] static extern IntPtr GlobalFree(IntPtr memory);
}
