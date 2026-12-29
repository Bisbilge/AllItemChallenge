using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.OS;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.UI;

namespace AllItemsChallenge.UI;

/// <summary>Right column: sources, crafting tree and uses of the selected item, one entry per row.</summary>
public class DetailList : ScrollArea
{
	const int Indent = 20, Limit = 12;
	const float Scale = 0.8f;
	static readonly Color Heading = new(255, 220, 90), Dim = new(170, 175, 200);

	class Row
	{
		public string Text = "", Right = "", Hint;
		public Color Color = Color.White;
		public int Icon, Depth;
		public bool? Expanded;
		public bool Tree;
		public Action Click, Toggle;
	}

	readonly CodexUI _ui;
	readonly List<Row> _rows = new();
	readonly Dictionary<string, bool> _expanded = new();
	readonly Dictionary<int, int> _recipeChoice = new();
	readonly HashSet<string> _showAll = new();

	bool _stats;
#if DUMP
	public bool ShowingStats => _stats;
#endif
	int _statsAge, _copied, _imageShown;
	string _imageResult;

	public DetailList(CodexUI ui, UIScrollbar bar) : base(bar) => _ui = ui;

	protected override int RowCount => _rows.Count;
	protected override int RowHeight => 26;

	/// <summary>Shows the character's statistics instead of an item.</summary>
	public void ShowStats()
	{
		_stats = true;
		ScrollToTop();
		Rebuild(false);
	}

	/// <summary>Keeps the numbers current while they are on screen.</summary>
	public void RefreshStats()
	{
		if (_copied > 0)
			_copied--;
		if (_imageShown > 0)
			_imageShown--;
		if (_stats && ++_statsAge >= 30)
			Rebuild(false);
	}

	void AddStats()
	{
		_statsAge = 0;
		PlayStats stats = CodexUI.Player.Stats;
		_rows.Add(new Row { Text = Main.LocalPlayer.name, Color = Heading });
		_rows.Add(new Row { Text = Loc.T(_copied > 0 ? "Stats.Copied" : "Stats.Copy"), Color = _copied > 0 ? Color.LightGreen : Color.SkyBlue, Click = () => {
			Platform.Get<IClipboard>().Value = stats.ToText(Main.LocalPlayer, CodexUI.Player.Found);
			_copied = 180;
			Rebuild(false);
		} });
		_rows.Add(new Row { Text = _imageShown > 0 ? _imageResult : Loc.T("Stats.Image"), Color = _imageShown > 0 ? Color.LightGreen : Color.SkyBlue, Click = () =>
			ShareCard.Request(result => {
				_imageResult = result;
				_imageShown = 420;
				Rebuild(false);
			})
		});
#if VANILLA
		// tModLoader has a settings screen of its own.
		CodexConfig config = CodexConfig.Current;
		_rows.Add(new Row { Text = Loc.T("Settings.Language"), Color = Color.SkyBlue, Click = () => {
			config.Language = Loc.Turkish ? CodexLanguage.English : CodexLanguage.Turkish;
			config.Save();
			Rebuild(false);
		} });
		_rows.Add(new Row { Text = Loc.T(config.NewItemMessage ? "Settings.MessageOn" : "Settings.MessageOff"), Color = Color.SkyBlue, Click = () => {
			config.NewItemMessage = !config.NewItemMessage;
			config.Save();
			Rebuild(false);
		} });
		_rows.Add(new Row { Text = Loc.T("Settings.Key", config.Key), Color = Dim });
		_rows.Add(new Row());
#endif
		foreach (PlayStats.Line line in stats.Describe(Main.LocalPlayer, CodexUI.Player.Found)) {
			if (line.Heading)
				_rows.Add(new Row());
			_rows.Add(new Row { Text = line.Text, Right = line.Value, Color = line.Heading ? Heading : Color.White });
		}
	}

	public void Rebuild(bool newItem)
	{
		if (newItem) {
			_stats = false;
			_expanded.Clear();
			_recipeChoice.Clear();
			_showAll.Clear();
			ScrollToTop();
		}
		_rows.Clear();
		if (_stats) {
			AddStats();
			return;
		}
		int type = _ui.SelectedItem;
		if (type <= 0) {
			foreach (string key in new[] { "Help1", "Help2", "Help3", "Help4" })
				_rows.Add(new Row { Text = Loc.T(key), Color = Dim });
			return;
		}

		ItemEntry entry = CodexDatabase.Get(type);
		bool found = CodexUI.Player.Found.Contains(type);
		_rows.Add(new Row { Text = Lang.GetItemNameValue(type), Icon = type, Color = Heading });
		_rows.Add(new Row { Text = Loc.T("StageLine", Loc.StageName(entry.Stage)) + (entry.Estimated ? " " + Loc.T("Estimated") : "") });
		if (entry.Mod != CodexDatabase.Game)
			_rows.Add(new Row { Text = Loc.T("FromMod", entry.Mod) });
		_rows.Add(new Row {
			Text = Loc.T(found ? "IsFound" : "IsMissing"), Color = found ? Color.LightGreen : Color.Salmon,
			Click = () => CodexUI.Player.ToggleFound(type)
		});
		ItemTracker tracker = CodexUI.Player;
		int recipe = ChosenRecipe(entry);
		bool pinned = tracker.Pinned == type && tracker.PinnedRecipe == recipe;
		_rows.Add(new Row { Text = Loc.T(pinned ? "Unpin" : "Pin"), Color = pinned ? Color.LightGreen : Color.SkyBlue, Click = () => {
			if (pinned)
				tracker.Unpin();
			else
				tracker.Pin(type, recipe);
		} });

		AddHeading("Sources");
		var sources = entry.Sources.Select(s => new Row {
			Text = Describe(s) + (s.Details == "" ? "" : $" ({s.Details})"), Right = s.SeedOnly ? Loc.T("SeedOnly") : "",
			Color = s.SeedOnly ? Dim : Color.White, Icon = s.RequiredItem, Click = s.RequiredItem > 0 ? () => _ui.Navigate(s.RequiredItem) : null
		}).ToList();
		if (sources.Count > 0)
			AddLimited("sources", sources);
		else
			_rows.Add(new Row { Text = Loc.T(entry.Recipes.Count > 0 ? "OnlyCrafted" : entry.Mod == CodexDatabase.Game ? "SeeWiki" : "NoModData"), Color = Dim });

		if (entry.Recipes.Count > 0) {
			AddHeading("CraftTree");
			AddNode(type, 1, null, "", 0, new HashSet<int>());
		}
		if (entry.UsedIn.Count > 0) {
			AddHeading("UsedIn", entry.UsedIn.Count);
			AddLimited("uses", entry.UsedIn.Select(use => new Row {
				Text = Lang.GetItemNameValue(use), Icon = use, Click = () => _ui.Navigate(use)
			}).ToList());
		}
	}

	void AddHeading(string key, params object[] args)
	{
		_rows.Add(new Row());
		_rows.Add(new Row { Text = Loc.T(key, args), Color = Heading });
	}

	void AddLimited(string key, List<Row> rows)
	{
		if (rows.Count <= Limit + 1 || _showAll.Contains(key)) {
			_rows.AddRange(rows);
			return;
		}
		_rows.AddRange(rows.Take(Limit));
		_rows.Add(new Row { Text = Loc.T("ShowMore", rows.Count - Limit), Color = Color.SkyBlue, Click = () => {
			_showAll.Add(key);
			Rebuild(false);
		} });
	}

	void AddNode(int type, int count, string groupName, string path, int depth, HashSet<int> ancestors)
	{
		ItemEntry entry = CodexDatabase.Get(type);
		path += "/" + type;
		bool canExpand = entry.Recipes.Count > 0 && !ancestors.Contains(type) && depth < 12;
		// Things that are found rather than made (wood, stone) start collapsed.
		bool expanded = canExpand && _expanded.GetValueOrDefault(path, (entry.BestRecipe != null || entry.Stage == Stage.Other) && depth < 6);

		var node = new Row {
			Text = (count > 1 ? count + "x " : "") + (groupName ?? Lang.GetItemNameValue(type)), Icon = type, Depth = depth, Tree = true,
			Color = CodexUI.Player.Found.Contains(type) ? Color.LightGreen : Color.White, Expanded = canExpand ? expanded : null,
			Click = depth > 0 ? () => _ui.Navigate(type) : null,
			Right = !expanded && entry.Sources.Count > 0 ? Describe(entry.Sources[0]) : ""
		};
		if (canExpand)
			node.Toggle = () => {
				_expanded[path] = !expanded;
				Rebuild(false);
			};
		_rows.Add(node);
		if (!expanded)
			return;

		int choice = ChosenRecipe(entry);
		Recipe recipe = entry.Recipes[choice];
		string station = CodexDatabase.StationName(recipe);
		string text = station == "" ? Loc.T("ByHand") : Loc.T("Station", station);
		bool several = entry.Recipes.Count > 1;
		_rows.Add(new Row {
			Text = text, Right = several ? Loc.T("RecipeNumber", choice + 1, entry.Recipes.Count) : "", Depth = depth + 1, Tree = true,
			Color = Dim, Hint = several ? Loc.T("NextRecipe") : null,
			Click = several ? () => {
				_recipeChoice[type] = (choice + 1) % entry.Recipes.Count;
				Rebuild(false);
			} : null
		});

		int crafts = (count + recipe.createItem.stack - 1) / recipe.createItem.stack;
		ancestors.Add(type);
		foreach (Item ingredient in GameApi.Ingredients(recipe)) {
			RecipeGroup group = CodexDatabase.GroupOf(recipe, ingredient.type);
			AddNode(CodexDatabase.EarliestOption(recipe, ingredient.type), crafts * ingredient.stack, group?.GetText(), path, depth + 1, ancestors);
		}
		ancestors.Remove(type);
	}

	int ChosenRecipe(ItemEntry entry) =>
		_recipeChoice.TryGetValue(entry.Type, out int choice) ? choice : CodexDatabase.PreferredRecipeIndex(entry);

	internal static string Describe(ItemSource s)
	{
		string amount = s.Quantity is "" or "1" ? "" : $" x{s.Quantity}";
		string rate = s.Rate == "" ? "" : " " + s.Rate;
		string name = s.Name == "AnyEnemy" ? Loc.T("AnyEnemy") : s.Name;
		return s.Kind switch {
			SourceKind.Natural => Loc.T("Natural." + s.Name),
			SourceKind.Banner => Loc.T("Kind.Banner", name, s.Quantity),
			SourceKind.Shop => Loc.T("Kind.Shop", name) + (s.Rate == "" ? "" : ": " + s.Rate),
			_ => Loc.T("Kind." + s.Kind, name) + amount + rate
		};
	}

	Row RowAt(Vector2? local)
	{
		int index = local is Vector2 mouse && mouse.Y < VisibleRows * RowHeight ? FirstRow + (int)mouse.Y / RowHeight : -1;
		return index >= 0 && index < _rows.Count ? _rows[index] : null;
	}

	static int TextStart(Row row) => row.Depth * Indent + (row.Tree ? 18 : 0);

	public override void LeftClick(UIMouseEvent evt)
	{
		base.LeftClick(evt);
		Row row = RowAt(LocalMouse);
		if (row == null)
			return;
		bool onToggle = row.Toggle != null && (row.Click == null || LocalMouse.Value.X < TextStart(row));
		(onToggle ? row.Toggle : row.Click)?.Invoke();
	}

	protected override void DrawSelf(SpriteBatch sb)
	{
		CalculatedStyle area = GetDimensions();
		Row hovered = RowAt(LocalMouse);
		int last = Math.Min(_rows.Count, FirstRow + VisibleRows);
		for (int i = FirstRow; i < last; i++) {
			Row row = _rows[i];
			var box = new Rectangle((int)area.X, (int)area.Y + (i - FirstRow) * RowHeight, (int)area.Width, RowHeight);
			if (row == hovered && (row.Click ?? row.Toggle) != null)
				Render.Box(sb, box, Render.Hover);

			if (row.Tree)
				for (int level = 1; level <= row.Depth; level++)
					Render.Box(sb, new Rectangle(box.X + level * Indent - 12, box.Y, 2, box.Height), Dim * 0.35f);
			float x = box.X + row.Depth * Indent;
			if (row.Expanded is bool open) {
				Render.Box(sb, new Rectangle((int)x + 2, box.Center.Y - 1, 10, 2), Color.White);
				if (!open)
					Render.Box(sb, new Rectangle((int)x + 6, box.Center.Y - 5, 2, 10), Color.White);
			}
			x = box.X + TextStart(row);
			if (row.Icon > 0) {
				Render.ItemIcon(sb, row.Icon, new Vector2(x + 11, box.Center.Y), 22, Color.White);
				x += 28;
			}

			string text = row.Text, right = row.Right;
			float space = box.Right - x;
			string left = Render.Fit(text, right == "" ? space : Math.Max(space * 0.55f, space - Render.TextWidth(right, 0.7f) - 10), Scale);
			Render.Text(sb, left, x, box.Center.Y, row.Color, Scale);
			if (right != "") {
				string shown = Render.Fit(right, space - Render.TextWidth(left, Scale) - 10, 0.7f);
				Render.Text(sb, shown, box.Right - Render.TextWidth(shown, 0.7f), box.Center.Y, Dim, 0.7f);
			}

			if (row != hovered)
				continue;
			if (row.Icon > 0 && LocalMouse.Value.X < x - box.X)
				Render.ShowItemTooltip(row.Icon);
			else if (row.Hint != null)
				Main.instance.MouseText(row.Hint);
			else if (left != text || right != "")
				Main.instance.MouseText(right == "" ? text : text + "\n" + right);
		}
	}
}
