using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace AllItemsChallenge.UI;

/// <summary>The item the player pinned, drawn next to the minimap: where it comes from and which ingredients are still missing.</summary>
public static class PinnedRecipe
{
	const int Width = 230, Header = 30, RowHeight = 24, Gap = 24;
	const float Scale = 0.75f;
	static readonly Color Dim = new(170, 175, 200);

	record Line(string Text, Color Color, int Icon = 0, string Count = "");

#if DUMP
	/// <summary>Where it was last drawn.</summary>
	public static Rectangle Drawn;
	public static string Shown;
#endif

	public static void Draw(SpriteBatch sb)
	{
		ItemTracker tracker = ItemTracker.Current;
		if (tracker == null || tracker.Pinned <= 0 || !CodexDatabase.Ready || Main.mapFullscreen || Main.ingameOptionsWindow || Main.inFancyUI)
			return;
		ItemEntry entry = CodexDatabase.Get(tracker.Pinned);
		List<Line> lines = Describe(entry, tracker.PinnedRecipe, out bool ready);

		// Left of the minimap's place, whether or not the minimap is shown.
		var box = new Rectangle(Main.screenWidth - 52 - Main.miniMapWidth - Gap - Width, 90, Width, Header + lines.Count * RowHeight + 6);
		var close = new Rectangle(box.Right - 26, box.Y + 4, 22, 22);
#if DUMP
		Drawn = box;
		Shown = $"{Lang.GetItemNameValue(entry.Type)}: {string.Join(" / ", lines.Select(l => l.Text + l.Count))}";
#endif
		Render.Box(sb, box, new Color(33, 43, 79) * 0.75f);
		Clicks(sb, box, close, tracker);
		Render.ItemIcon(sb, entry.Type, new Vector2(box.X + 18, box.Y + Header / 2), 24, Color.White);
		Render.Text(sb, Render.Fit(Lang.GetItemNameValue(entry.Type), Width - 68, 0.85f), box.X + 34, box.Y + Header / 2,
			ready ? Color.LightGreen : new Color(255, 220, 90), 0.85f);
		Render.Text(sb, "X", close.Center.X - Render.TextWidth("X", Scale) / 2f, close.Center.Y, Color.White, Scale);

		int y = box.Y + Header + RowHeight / 2;
		foreach (Line line in lines) {
			float x = box.X + 8, countWidth = line.Count == "" ? 0f : Render.TextWidth(line.Count, Scale) + 6;
			if (line.Icon > 0) {
				Render.ItemIcon(sb, line.Icon, new Vector2(box.X + 18, y), 20, Color.White);
				x += 24;
			}
			Render.Text(sb, Render.Fit(line.Text, box.Right - 8 - countWidth - x, Scale), x, y, line.Color, Scale);
			if (line.Count != "")
				Render.Text(sb, line.Count, box.Right - 2 - countWidth, y, line.Color, Scale);
			y += RowHeight;
		}
	}

	/// <param name="ready">True when every ingredient is there.</param>
	static List<Line> Describe(ItemEntry entry, int choice, out bool ready)
	{
		var lines = new List<Line>();
		ready = entry.Recipes.Count > 0;
		// Not needed when crafting is the earliest way.
		if (entry.BestRecipe == null)
			lines.AddRange(entry.Sources.Take(ready ? 2 : 4).Select(source => new Line(DetailList.Describe(source), Color.White)));
		if (!ready) {
			if (lines.Count == 0)
				lines.Add(new Line(Loc.T(entry.Mod == CodexDatabase.Game ? "SeeWiki" : "NoModData"), Dim));
			return lines;
		}
		Recipe recipe = choice < entry.Recipes.Count ? entry.Recipes[choice] : CodexDatabase.PreferredRecipe(entry);
		string station = CodexDatabase.StationName(recipe);
		lines.Add(new Line(station == "" ? Loc.T("ByHand") : Loc.T("Station", station), Dim));
		foreach (Item ingredient in GameApi.Ingredients(recipe)) {
			int have = Owned(Main.LocalPlayer, CodexDatabase.Options(recipe, ingredient.type));
			bool enough = have >= ingredient.stack;
			ready &= enough;
			lines.Add(new Line(CodexDatabase.GroupOf(recipe, ingredient.type)?.GetText() ?? Lang.GetItemNameValue(ingredient.type),
				enough ? Color.LightGreen : Color.White, ingredient.type, $"{have}/{ingredient.stack}"));
		}
		return lines;
	}

	/// <summary>The X always works; the rest only while the inventory is open, so that it never gets in the way of a fight.</summary>
	static void Clicks(SpriteBatch sb, Rectangle box, Rectangle close, ItemTracker tracker)
	{
		bool onClose = close.Contains(Main.mouseX, Main.mouseY);
		if (!onClose && (!Main.playerInventory || !box.Contains(Main.mouseX, Main.mouseY)))
			return;
		Main.LocalPlayer.mouseInterface = true;
		Render.Box(sb, onClose ? close : box, Render.Hover);
		Main.instance.MouseText(Loc.T(onClose ? "PinClose" : "PinOpen"));
		if (!Main.mouseLeft || !Main.mouseLeftRelease)
			return;
		Main.mouseLeftRelease = false;
		if (onClose)
			tracker.Unpin();
		else
			CodexSystem.Instance.Toggle(tracker.Pinned);
	}

	/// <summary>Counts what crafting could use: the inventory, an open chest or bank and an open Void Bag.</summary>
	internal static int Owned(Player player, IEnumerable<int> options)
	{
		var types = new HashSet<int>(options);
		// The last slot is a copy of the item on the cursor.
		long count = Count(player.inventory.Take(58), types);
		if (Main.mouseItem != null && !Main.mouseItem.IsAir && types.Contains(Main.mouseItem.type))
			count += Main.mouseItem.stack;
		Item[] open = player.chest switch {
			>= 0 => Main.chest[player.chest]?.item,
			-2 => player.bank.item,
			-3 => player.bank2.item,
			-4 => player.bank3.item,
			-5 => player.bank4.item,
			_ => null
		};
		if (open != null)
			count += Count(open, types);
		if (player.chest != -5 && player.useVoidBag())
			count += Count(player.bank4.item, types);
		return (int)Math.Min(count, int.MaxValue);
	}

	static long Count(IEnumerable<Item> items, HashSet<int> types) =>
		items.Where(item => item != null && !item.IsAir && types.Contains(item.type)).Sum(item => (long)item.stack);
}
