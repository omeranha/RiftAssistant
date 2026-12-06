using System;

namespace RiftAssistant.Modules;

internal class ModuleCursorHint : Module
{
	public readonly RenderBrush backgroundBrush = new RenderBrush(192, 0, 0, 0, 0f);

	public static readonly RenderFont renderFont = new RenderFont(255, 255, 255, 255, "Arial", false, false, 7f, Alignment.Center, true, false);

	private string? hint;

	private string cachedHint = null!;

	private string? location;

	private int maxWidth = -1;

	public ModuleCursorHint() : base(true)
	{
		fadeOutEnabled = false;
		SetTransparentComponents(backgroundBrush, renderFont, renderFont);
	}

	protected void Dispose(bool disposing)
	{
		if (disposing) {
			backgroundBrush?.Dispose();
			renderFont?.Dispose();
		}
		base.Dispose();
	}

	public void SetHint(string? text, string? location, int maxWidth = -1)
	{
		this.hint = text;
		this.location = location;
		this.maxWidth = maxWidth;
	}

	public void Draw()
	{
		bool isVisible;
		if ((isVisible = hint != null && (!CoreCollector.IsGameReady || CoreCollector.LocalPlayer.AnimationState == AcdAnimationState.Idle)) && location != null) {
			string currentLocation = location;
			if ((currentLocation == "tooltip-top-left" || currentLocation == "tooltip-bottom-right") && !CoreCollector.UiElements.Tooltip2.Visible) {
				isVisible = false;
			}
		}
		if (!UpdateVisibility(isVisible)) {
			return;
		}
		if (hint != null) {
			cachedHint = hint;
		}
		renderFont.MaxWidth = ((maxWidth == -1) ? 10000 : maxWidth);
		renderFont.WordWrap = maxWidth != -1;
		int margin = GameWindowManager.Window.Size.Height / 200;
		TextLayout textLayout = renderFont.GetTextLayout(cachedHint);
		int boxWidth = Convert.ToInt32(textLayout.Metrics.Width + (float)(margin * 4));
		int boxHeight = Convert.ToInt32(textLayout.Metrics.Height + (float)(margin * 2));
		float boxX = (float)Math.Max(0, Math.Min(GameWindowManager.Window.CursorX - boxWidth, GameWindowManager.Window.Size.Width - boxWidth)) + 0.5f;
		float boxY = (float)Math.Max(0, Math.Min(Convert.ToInt32(GameWindowManager.Window.CursorY - boxHeight), GameWindowManager.Window.Size.Height - boxHeight)) + 0.5f;
		if (location != null) {
			string anchorLocation = location;
			if (!(anchorLocation == "tooltip-top-left")) {
				if (anchorLocation == "tooltip-bottom-right") {
					boxX = CoreCollector.UiElements.Tooltip2.rectangle.Right;
					boxY = CoreCollector.UiElements.Tooltip2.rectangle.Bottom - (float)boxHeight;
				}
			} else {
				boxX = CoreCollector.UiElements.Tooltip2.rectangle.Left;
				boxY = CoreCollector.UiElements.Tooltip2.rectangle.Top - (float)boxHeight;
			}
		}
		backgroundBrush.DrawRectangle(boxX, boxY, boxWidth, boxHeight);
		renderFont.DrawText(textLayout, boxX + (float)(margin * 2), boxY + (float)margin);
	}
}
