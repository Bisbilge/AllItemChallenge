using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.UI;

namespace AllItemsChallenge.UI;

public static class Render
{
	public static readonly Color Hover = Color.White * 0.12f;
	public static readonly Color Selected = new Color(255, 220, 90) * 0.28f;

	public static void Box(SpriteBatch sb, Rectangle area, Color color) => sb.Draw(TextureAssets.MagicPixel.Value, area, color);

	public static float TextWidth(string text, float scale) => FontAssets.MouseText.Value.MeasureString(text).X * scale;

	public static string Fit(string text, float width, float scale)
	{
		if (TextWidth(text, scale) <= width)
			return text;
		int low = 0, high = text.Length;
		while (low < high) {
			int middle = (low + high + 1) / 2;
			if (TextWidth(text[..middle] + "...", scale) <= width) low = middle;
			else high = middle - 1;
		}
		return text[..low] + "...";
	}

	/// <summary>Draws one line, vertically centred on <paramref name="centerY"/>.</summary>
	public static void Text(SpriteBatch sb, string text, float x, float centerY, Color color, float scale) =>
		Utils.DrawBorderString(sb, text, new Vector2(x, centerY + 2f), color, scale, 0f, 0.5f);

	public static void ItemIcon(SpriteBatch sb, int type, Vector2 center, float size, Color color)
	{
		Main.instance.LoadItem(type);
		Texture2D texture = TextureAssets.Item[type].Value;
		Rectangle frame = Main.itemAnimations[type]?.GetFrame(texture) ?? texture.Frame();
		float scale = Math.Min(1f, size / Math.Max(frame.Width, frame.Height));
		sb.Draw(texture, center, frame, color, 0f, frame.Size() / 2f, scale, SpriteEffects.None, 0f);
	}

	/// <summary>The map head of the stage's boss, if it has one.</summary>
	public static void StageIcon(SpriteBatch sb, Stage stage, Vector2 center, float size)
	{
		int npc = Stages.NpcOf(stage), head = npc > 0 ? NPCID.Sets.BossHeadTextures[npc] : -1;
		if (head < 0)
			return;
		Texture2D texture = TextureAssets.NpcHeadBoss[head].Value;
		float scale = Math.Min(1f, size / Math.Max(texture.Width, texture.Height));
		sb.Draw(texture, center, null, Color.White, 0f, texture.Size() / 2f, scale, SpriteEffects.None, 0f);
	}

	public static void ShowItemTooltip(int type)
	{
		Item item = ContentSamples.ItemsByType[type];
		Main.HoverItem = item.Clone();
		Main.hoverItemName = item.Name;
	}
}

/// <summary>Base of the scrolling areas. Scrolls by whole rows, so nothing ever needs clipping.</summary>
public abstract class ScrollArea : UIElement
{
	readonly UIScrollbar _bar;

	protected ScrollArea(UIScrollbar bar) => _bar = bar;

	protected abstract int RowCount { get; }
	protected abstract int RowHeight { get; }

	protected int VisibleRows => Math.Max(1, (int)GetDimensions().Height / RowHeight);
	protected int FirstRow => (int)Math.Round(_bar.ViewPosition);

	/// <summary>Mouse position relative to this element, or null when it is elsewhere.</summary>
	protected Vector2? LocalMouse
	{
		get {
			Vector2 mouse = UserInterface.ActiveInstance.MousePosition;
			return IsMouseHovering && ContainsPoint(mouse) ? mouse - GetDimensions().Position() : null;
		}
	}

	public void ScrollToTop() => _bar.ViewPosition = 0f;

	public void ScrollToRow(int row)
	{
		UpdateBar();
		if (row < FirstRow || row >= FirstRow + VisibleRows)
			_bar.ViewPosition = row - VisibleRows / 2;
	}

	void UpdateBar() => _bar.SetView(VisibleRows, Math.Max(VisibleRows, RowCount));

	public override void Update(GameTime gameTime)
	{
		base.Update(gameTime);
		UpdateBar();
	}

	public override void ScrollWheel(UIScrollWheelEvent evt)
	{
		base.ScrollWheel(evt);
		_bar.ViewPosition -= Math.Sign(evt.ScrollWheelValue) * 3;
	}
}

public class TextButton : UIElement
{
	readonly Func<string> _text;
	readonly Func<bool> _selected;

	public TextButton(Func<string> text, Action click, Action rightClick = null, Func<bool> selected = null)
	{
		_text = text;
		_selected = selected;
		if (rightClick != null)
			OnRightClick += (_, _) => {
				GameApi.Play(SoundID.MenuTick);
				rightClick();
			};
		OnLeftClick += (_, _) => {
			GameApi.Play(SoundID.MenuTick);
			click();
		};
	}

	protected override void DrawSelf(SpriteBatch sb)
	{
		Rectangle area = GetDimensions().ToRectangle();
		Render.Box(sb, area, new Color(30, 40, 90) * 0.8f);
		if (_selected?.Invoke() == true)
			Render.Box(sb, area, Render.Selected);
		if (IsMouseHovering)
			Render.Box(sb, area, Render.Hover);
		string text = Render.Fit(_text(), area.Width - 8, 0.85f);
		Render.Text(sb, text, area.Center.X - Render.TextWidth(text, 0.85f) / 2f, area.Center.Y, Color.White, 0.85f);
	}
}

public class SearchBox : UIElement
{
	readonly Action _changed;
	bool _focused;

	/// <summary>Whether keys currently go into a search box.</summary>
	public static bool Typing { get; private set; }

	public string Text { get; private set; } = "";

	public SearchBox(Action changed) => _changed = changed;

	public void Unfocus() => _focused = Typing = false;

	public void Clear() => Text = "";

	public override void LeftClick(UIMouseEvent evt)
	{
		base.LeftClick(evt);
		_focused = true;
		Main.clrInput();
	}

	public override void RightClick(UIMouseEvent evt)
	{
		base.RightClick(evt);
		Set("");
		_focused = true;
	}

	internal void Set(string text)
	{
		if (text == Text)
			return;
		Text = text;
		_changed();
	}

	public override void Update(GameTime gameTime)
	{
		base.Update(gameTime);
		if (_focused && Main.mouseLeft && !IsMouseHovering)
			_focused = false;
		Typing = _focused;
	}

	protected override void DrawSelf(SpriteBatch sb)
	{
		if (_focused) {
			PlayerInput.WritingText = true;
			Main.instance.HandleIME();
			string text = Main.GetInputText(Text);
			if (Main.inputTextEscape || Main.inputTextEnter) {
				Main.inputTextEscape = Main.inputTextEnter = false;
				_focused = false;
			}
			Set(text.Length > 40 ? text[..40] : text);
		}
		Rectangle area = GetDimensions().ToRectangle();
		Render.Box(sb, area, Color.Black * 0.45f);
		bool empty = Text.Length == 0 && !_focused;
		string shown = empty ? Loc.T("Search") : Text + (_focused && Main.GlobalTimeWrappedHourly % 1f < 0.5f ? "|" : "");
		Render.Text(sb, shown, area.X + 8, area.Center.Y, empty ? Color.Gray : Color.White, 0.9f);
	}
}
