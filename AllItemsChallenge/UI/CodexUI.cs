using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace AllItemsChallenge.UI;

public enum FoundFilter { All, Missing, Found }

public class CodexUI : UIState
{
	// Column edges as fractions of the panel, so that small windows keep all three columns usable.
	const float GridStart = 0.23f, DetailStart = 0.6f, HeaderHeight = 44f, TabHeight = 32f, NoteHeight = 40f;

	readonly CodexSystem _system;
	readonly Stack<int> _history = new();
	UIPanel _panel;
	ItemGrid _grid;
	DetailList _details;
	SearchBox _search;
	FoundFilter _filter;
	StageList _stages;
	TextButton _modButton;
	/// <summary>Index in <see cref="CodexDatabase.Mods"/>; the first one is the game itself, everything else is on the mods tab.</summary>
	int _mod, _lastMod = 1;
	int _version = -1;

	/// <summary>Selected stage, or null for all of them.</summary>
	public Stage? SelectedStage { get; private set; } = Stage.PreBoss;
	public int SelectedItem { get; private set; }
	public List<ItemEntry> Visible { get; private set; } = new();
	/// <summary>The stages that have items in the current tab, with their completion.</summary>
	public List<(Stage Stage, int Found, int Total)> Progress { get; private set; } = new();
	public int FoundCount { get; private set; }
	public int TotalCount { get; private set; }
	public bool ModsTab => _mod > 0;

	public static ItemTracker Player => ItemTracker.Current;

	public CodexUI(CodexSystem system) => _system = system;

	public override void OnInitialize()
	{
		_panel = new UIPanel { HAlign = 0.5f, VAlign = 0.5f, BackgroundColor = new Color(33, 43, 79) * 0.95f };
		_panel.Width.Set(-40, 1f);
		_panel.MaxWidth.Set(1300, 0f);
		_panel.Height.Set(-60, 1f);
		_panel.MaxHeight.Set(820, 0f);
		_panel.SetPadding(10);
		Append(_panel);

		_search = new SearchBox(() => {
			if (_search.Text.Length > 0)
				SelectedStage = null;
			Refresh(true);
		});
		Place(_search, GridStart, 0.2f, 0);
		Place(new TextButton(() => Loc.T("Filter" + _filter), () => {
			_filter = (FoundFilter)(((int)_filter + 1) % 3);
			Refresh(true);
		}), GridStart + 0.2f, DetailStart - GridStart - 0.2f, 0);
		Place(new TextButton(() => Loc.T("Back"), Back), DetailStart, 0.12f, 0);
		Place(new TextButton(() => Loc.T("Stats.Title"), ShowStats), DetailStart + 0.12f, 0.15f, 0);

		var close = new TextButton(() => "X", _system.Close);
		Place(close, 1f, 0f, 0);
		close.Left.Set(-32, 1f);
		close.Width.Set(32, 0f);

		_stages = new StageList(this);
		Place(_stages, 0f, GridStart, HeaderHeight);
		if (CodexDatabase.Mods.Count > 1) {
			PlaceTab(new TextButton(() => CodexDatabase.Game, () => ShowMod(0), selected: () => !ModsTab), 0f);
			PlaceTab(new TextButton(() => Loc.T("Mods.Tab"), () => ShowMod(_lastMod), selected: () => ModsTab), GridStart / 2);
			int mods = CodexDatabase.Mods.Count - 1;
			_modButton = new TextButton(() => $"{CodexDatabase.Mods[_lastMod]} ({_lastMod}/{mods})",
				() => ShowMod(_lastMod % mods + 1), () => ShowMod((_lastMod + mods - 2) % mods + 1));
			_modButton.Left.Set(0f, 0f);
			_modButton.Width.Set(-10f, GridStart);
			_modButton.Top.Set(HeaderHeight + TabHeight, 0f);
			_modButton.Height.Set(TabHeight - 4, 0f);
			_stages.Top.Set(HeaderHeight + TabHeight, 0f);
			_stages.Height.Set(-HeaderHeight - TabHeight, 1f);
		}
		_grid = new ItemGrid(this, AddScrollbar(DetailStart));
		Place(_grid, GridStart, DetailStart - GridStart, HeaderHeight, 24);
		_details = new DetailList(this, AddScrollbar(1f));
		Place(_details, DetailStart, 1f - DetailStart, HeaderHeight, 24);
	}

	/// <summary>Places an element in a column; anything below the header fills the remaining height.</summary>
	void Place(UIElement element, float left, float width, float top, float reserved = 0f)
	{
		element.Left.Set(0f, left);
		element.Width.Set(-10f - reserved, width);
		element.Top.Set(top, 0f);
		if (top > 0f)
			element.Height.Set(-top, 1f);
		else
			element.Height.Set(32f, 0f);
		_panel.Append(element);
	}

	void PlaceTab(TextButton tab, float left)
	{
		Place(tab, left, GridStart / 2, 0);
		tab.Width.Set(left == 0f ? -2f : -10f, GridStart / 2);
		tab.Top.Set(HeaderHeight, 0f);
		tab.Height.Set(TabHeight - 4, 0f);
	}

	/// <summary>Shows the items of the game (0) or of one mod, which has a tab with a second row to choose the mod.</summary>
	public void ShowMod(int index)
	{
		bool wasMods = ModsTab;
		_mod = index;
		if (ModsTab) {
			_lastMod = index;
			if (!wasMods)
				_panel.Append(_modButton);
		}
		else {
			_modButton?.Remove();
		}
		float top = HeaderHeight + TabHeight * (ModsTab ? 2 : 1), bottom = ModsTab ? NoteHeight : 0f;
		_stages.Top.Set(top, 0f);
		_stages.Height.Set(-top - bottom, 1f);
		_panel.Recalculate();
		SelectStage(ModsTab ? null : Stage.PreBoss);
	}

	UIScrollbar AddScrollbar(float columnEnd)
	{
		var bar = new UIScrollbar();
		bar.Left.Set(columnEnd == 1f ? -20f : -30f, columnEnd);
		bar.Top.Set(HeaderHeight + 6, 0f);
		bar.Height.Set(-HeaderHeight - 12, 1f);
		_panel.Append(bar);
		return bar;
	}

	public override void OnDeactivate() => _search?.Unfocus();

	public void SelectStage(Stage? stage)
	{
		SelectedStage = stage;
		Refresh(true);
	}

	/// <summary>Shows an item's details and remembers the previous one for the back button.</summary>
	public void Navigate(int type)
	{
		if (SelectedItem > 0 && type != SelectedItem)
			_history.Push(SelectedItem);
		Select(type);
	}

#if DUMP
	public List<(string Name, Vector2 At)> ClickTargets()
	{
		var targets = new List<(string, Vector2)>();
		foreach (UIElement e in _panel.Children) {
			Vector2 at = e.GetDimensions().Position(), middle = e.GetDimensions().Center();
			if (e is StageList) targets.Add(("stage", at + new Vector2(60, 150)));
			if (e is ItemGrid) targets.Add(("grid item", at + new Vector2(60, 60)));
			if (e is DetailList) targets.Add(("detail row", at + new Vector2(60, 2 * 26 + 10)));
			if (e is TextButton && !(at.X > _panel.GetInnerDimensions().ToRectangle().Right - 40)) targets.Add(("button", middle));
		}
		return targets.OrderBy(t => t.Item1 == "button").ToList();
	}

	public string State() => $"{SelectedStage}/{SelectedItem}/{_filter}/{Player.Version}/{_details.ShowingStats}";

	public int SearchCount(string text)
	{
		_search.Set(text);
		return Visible.Count;
	}
#endif

	public void ShowStats() => _details.ShowStats();

	void Back()
	{
		if (_history.TryPop(out int type))
			Select(type);
	}

	void Select(int type)
	{
		SelectedItem = type;
		_details.Rebuild(true);
	}

	/// <summary>Navigates to an item and brings it into view in the grid.</summary>
	public void ShowItem(int type)
	{
		type = NaturalSources.Canonical(type);
		Navigate(type);
		if (Visible.All(e => e.Type != type)) {
			_filter = FoundFilter.All;
			_search.Clear();
			ItemEntry entry = CodexDatabase.Get(type);
			if (CodexDatabase.Mods.IndexOf(entry.Mod) is >= 0 and int mod && mod != _mod)
				ShowMod(mod);
			SelectedStage = entry.Stage;
			Refresh(true);
		}
		_grid.Reveal(type);
	}

	void Refresh(bool resetScroll)
	{
		_version = Player.Version;
		List<ItemEntry> items = CodexDatabase.ItemsOf(CodexDatabase.Mods[_mod]).ToList();
		Progress = items.GroupBy(e => e.Stage).OrderBy(g => g.Key).Select(g => (g.Key, g.Count(e => Player.Found.Contains(e.Type)), g.Count())).ToList();
		FoundCount = Progress.Sum(p => p.Found);
		TotalCount = items.Count;
		Visible = new();
		foreach (ItemEntry entry in items) {
			bool found = Player.Found.Contains(entry.Type);
			if (SelectedStage is Stage stage && entry.Stage != stage)
				continue;
			if (_filter == FoundFilter.Found && !found || _filter == FoundFilter.Missing && found)
				continue;
			if (_search.Text.Length > 0 && !Lang.GetItemNameValue(entry.Type).Contains(_search.Text.Trim(), StringComparison.OrdinalIgnoreCase))
				continue;
			Visible.Add(entry);
		}
		if (resetScroll)
			_grid.ScrollToTop();
		_details.Rebuild(false);
	}

	public override void Update(GameTime gameTime)
	{
		if (_version != Player.Version)
			Refresh(false);
		_details.RefreshStats();
		base.Update(gameTime);
		if (_panel.ContainsPoint(UserInterface.ActiveInstance.MousePosition)) {
			Main.LocalPlayer.mouseInterface = true;
			CodexSystem.LockScroll();
		}
	}

	protected override void DrawChildren(SpriteBatch sb)
	{
		base.DrawChildren(sb);
		CalculatedStyle area = _panel.GetInnerDimensions();
		string title = $"All Items Challenge  {FoundCount}/{TotalCount}";
		float width = area.Width * GridStart - 14, scale = MathHelper.Clamp(width / Render.TextWidth(title, 1f), 0.6f, 0.95f);
		Render.Text(sb, Render.Fit(title, width, scale), area.X + 4, area.Y + 16, new Color(255, 220, 90), scale);
#if !VANILLA
		if (ModsTab)
			DrawNote(sb, Loc.T(Stages.HasBossChecklist ? "Mods.Checklist" : "Mods.NoChecklist"), area.X + 4, area.Y + area.Height - NoteHeight + 12, width);
#endif
	}

	/// <summary>Small text on two lines.</summary>
	static void DrawNote(SpriteBatch sb, string text, float x, float y, float width)
	{
		const float scale = 0.68f;
		int split = text.Length;
		while (split > 0 && Render.TextWidth(text[..split], scale) > width)
			split = text.LastIndexOf(' ', split - 1);
		split = Math.Max(split, 0);
		var color = new Color(170, 175, 200);
		Render.Text(sb, text[..split], x, y, color, scale);
		Render.Text(sb, Render.Fit(text[split..].Trim(), width, scale), x, y + 17, color, scale);
	}
}

/// <summary>Left column: the bosses in progression order with their completion. Scrolls when there are too many to fit.</summary>
public class StageList : UIElement
{
	const float SmallestRow = 24f;
	readonly CodexUI _ui;
	int _first;

	public StageList(CodexUI ui) => _ui = ui;

	// Row 0 is "all items".
	int Rows => 1 + _ui.Progress.Count;
	float RowHeight => MathHelper.Clamp(GetDimensions().Height / Rows, SmallestRow, 38f);
	int VisibleRows => Math.Max(1, (int)(GetDimensions().Height / RowHeight + 0.01f));
	int First => _first = Utils.Clamp(_first, 0, Math.Max(0, Rows - VisibleRows));

	int RowAt(Vector2 mouse)
	{
		int row = (int)((mouse.Y - GetDimensions().Y) / RowHeight);
		return row >= 0 && row < VisibleRows && First + row < Rows ? First + row : -1;
	}

	public override void LeftClick(UIMouseEvent evt)
	{
		base.LeftClick(evt);
		int row = RowAt(evt.MousePosition);
		if (row >= 0)
			_ui.SelectStage(row == 0 ? null : _ui.Progress[row - 1].Stage);
	}

	public override void ScrollWheel(UIScrollWheelEvent evt)
	{
		base.ScrollWheel(evt);
		_first -= Math.Sign(evt.ScrollWheelValue) * 3;
	}

	protected override void DrawSelf(SpriteBatch sb)
	{
		CalculatedStyle area = GetDimensions();
		int hovered = IsMouseHovering ? RowAt(UserInterface.ActiveInstance.MousePosition) : -1;
		int first = First, last = Math.Min(Rows, first + VisibleRows);
		bool scrolls = last - first < Rows;
		int width = (int)area.Width - (scrolls ? 8 : 0);
		for (int row = first; row < last; row++) {
			var (stage, found, total) = row == 0 ? ((Stage?)null, _ui.FoundCount, _ui.TotalCount) : _ui.Progress[row - 1];
			var box = new Rectangle((int)area.X, (int)(area.Y + (row - first) * RowHeight), width, (int)RowHeight - 2);

			Render.Box(sb, box, Color.Black * 0.25f);
			if (total > 0)
				Render.Box(sb, new Rectangle(box.X, box.Y, (int)(box.Width * (long)found / total), box.Height), new Color(70, 160, 90) * 0.4f);
			if (_ui.SelectedStage == stage)
				Render.Box(sb, box, Render.Selected);
			else if (row == hovered)
				Render.Box(sb, box, Render.Hover);

			if (stage is Stage boss)
				Render.StageIcon(sb, boss, new Vector2(box.X + 16, box.Center.Y), box.Height - 2f);
			string count = $"{found}/{total}";
			float countWidth = Render.TextWidth(count, 0.75f);
			string name = stage is Stage named ? Loc.StageName(named) : Loc.T("AllItems");
			Render.Text(sb, Render.Fit(name, box.Width - 44 - countWidth, 0.8f), box.X + 34, box.Center.Y, Color.White, 0.8f);
			Render.Text(sb, count, box.Right - 4 - countWidth, box.Center.Y, total > 0 && found == total ? Color.LightGreen : Color.LightGray, 0.75f);
		}
		if (scrolls) {
			float height = RowHeight * (last - first);
			var track = new Rectangle((int)(area.X + area.Width) - 5, (int)area.Y, 4, (int)height);
			Render.Box(sb, track, Color.Black * 0.35f);
			Render.Box(sb, new Rectangle(track.X, track.Y + (int)(height * first / Rows), track.Width, (int)(height * (last - first) / Rows)), Color.White * 0.5f);
		}
	}
}

/// <summary>Middle column: item icons. Left click selects, right click toggles the found mark.</summary>
public class ItemGrid : ScrollArea
{
	const int Cell = 44;
	readonly CodexUI _ui;

	public ItemGrid(CodexUI ui, UIScrollbar bar) : base(bar) => _ui = ui;

	int Columns => Math.Max(1, (int)GetDimensions().Width / Cell);
	protected override int RowHeight => Cell;
	protected override int RowCount => (_ui.Visible.Count + Columns - 1) / Columns;

	public void Reveal(int type)
	{
		int index = _ui.Visible.FindIndex(e => e.Type == type);
		if (index >= 0)
			ScrollToRow(index / Columns);
	}

	int IndexAt(Vector2? local)
	{
		if (local is not Vector2 mouse || mouse.X >= Columns * Cell || mouse.Y >= VisibleRows * Cell)
			return -1;
		int index = (FirstRow + (int)mouse.Y / Cell) * Columns + (int)mouse.X / Cell;
		return index < _ui.Visible.Count ? index : -1;
	}

	public override void LeftClick(UIMouseEvent evt)
	{
		base.LeftClick(evt);
		int index = IndexAt(LocalMouse);
		if (index >= 0)
			_ui.Navigate(_ui.Visible[index].Type);
	}

	public override void RightClick(UIMouseEvent evt)
	{
		base.RightClick(evt);
		int index = IndexAt(LocalMouse);
		if (index >= 0)
			CodexUI.Player.ToggleFound(_ui.Visible[index].Type);
	}

	protected override void DrawSelf(SpriteBatch sb)
	{
		CalculatedStyle area = GetDimensions();
		int hovered = IndexAt(LocalMouse), columns = Columns, first = FirstRow * columns;
		int last = Math.Min(_ui.Visible.Count, first + VisibleRows * columns);
		for (int i = first; i < last; i++) {
			int type = _ui.Visible[i].Type;
			bool found = CodexUI.Player.Found.Contains(type);
			var cell = new Rectangle((int)area.X + (i - first) % columns * Cell, (int)area.Y + (i - first) / columns * Cell, Cell - 3, Cell - 3);
			Render.Box(sb, cell, found ? new Color(50, 120, 70) * 0.75f : Color.Black * 0.35f);
			if (type == _ui.SelectedItem)
				Render.Box(sb, cell, Render.Selected);
			if (i == hovered)
				Render.Box(sb, cell, Render.Hover);
			Render.ItemIcon(sb, type, cell.Center.ToVector2(), 32, found ? Color.White : Color.White * 0.55f);
		}
		if (_ui.Visible.Count == 0)
			Render.Text(sb, Loc.T("Nothing"), area.X + 8, area.Y + 20, Color.Gray, 0.9f);
		if (hovered >= 0)
			Render.ShowItemTooltip(_ui.Visible[hovered].Type);
	}
}
