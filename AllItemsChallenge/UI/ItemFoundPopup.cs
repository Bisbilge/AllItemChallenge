using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.UI;

namespace AllItemsChallenge.UI;

/// <summary>"New item found" message, shown where the game shows unlocked achievements.</summary>
public class ItemFoundPopup : IInGameNotification
{
	const int Duration = 240, FadeIn = 15, FadeOut = 30, IconSize = 32;

	readonly int _item;
	readonly string _title, _name;
	int _timeLeft = Duration;

	public ItemFoundPopup(int item, int others)
	{
		_item = item;
		_title = Loc.T("NewItem");
		_name = Lang.GetItemNameValue(item) + (others > 0 ? " " + Loc.T("AndMore", others) : "");
	}

#if VANILLA
	public object CreationObject => null;

	public void DrawInNotificationsArea(SpriteBatch sb, Rectangle area, ref int gamepadPointLocalIndexTouse) { }
#endif

	public bool ShouldBeRemoved => _timeLeft <= 0;

	float Scale => Math.Min(1f, Math.Min(_timeLeft / (float)FadeOut, (Duration - _timeLeft) / (float)FadeIn));

	// Like the game's own popup: invisible during the first half of the scaling.
	float Opacity => Math.Max(0f, Scale * 2f - 1f);

	public void Update() => _timeLeft--;

	public void PushAnchor(ref Vector2 positionAnchorBottom) => positionAnchorBottom.Y -= 66f * Opacity;

	public void DrawInGame(SpriteBatch sb, Vector2 bottomAnchorPosition)
	{
		float opacity = Opacity, scale = Scale;
		if (opacity <= 0f)
			return;
		var font = FontAssets.MouseText.Value;
		float textWidth = Math.Max(font.MeasureString(_title).X, font.MeasureString(_name).X * 0.9f);
		Vector2 size = new Vector2(textWidth + IconSize + 34f, 58f) * scale;
		Rectangle box = Utils.CenteredRectangle(bottomAnchorPosition - new Vector2(0f, size.Y * 0.5f), size);
		bool hovered = box.Contains(Main.MouseScreen.ToPoint());
		Utils.DrawInvBG(sb, box, new Color(64, 109, 164) * (hovered ? 0.75f : 0.5f) * opacity);

		Render.ItemIcon(sb, _item, new Vector2(box.X + (12f + IconSize / 2f) * scale, box.Center.Y), IconSize * scale, Color.White * opacity);
		float x = box.X + (22f + IconSize) * scale;
		Render.Text(sb, _title, x, box.Y + 18f * scale, new Color(255, 220, 90) * opacity, scale);
		Render.Text(sb, _name, x, box.Y + 41f * scale, Color.White * opacity, 0.9f * scale);

		if (!hovered)
			return;
		Main.LocalPlayer.mouseInterface = true;
		if (Main.mouseLeft && Main.mouseLeftRelease) {
			Main.mouseLeftRelease = false;
			_timeLeft = Math.Min(_timeLeft, FadeOut);
			CodexSystem.Instance.Toggle(_item);
		}
	}
}
