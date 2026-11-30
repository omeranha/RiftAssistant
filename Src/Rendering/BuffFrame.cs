using System;

namespace RiftAssistant.Rendering;

internal static class BuffFrame
{
	private static readonly RenderBrush BuffOutline = new(255, 224, 156, 0, 1f);
	private static readonly RenderBrush BuffInner = new(255, 88, 40, 0, 1f);
	private static readonly RenderBrush DebuffOutline = new(255, 149, 0, 0, 1f);
	private static readonly RenderBrush DebuffInner = new(255, 48, 0, 0, 1f);

	public static void Draw(float x, float y, float width, float height, bool harmful, float opacity)
	{
		float ring = Math.Max(1f, width * 3f / 58f);
		var outline = harmful ? DebuffOutline : BuffOutline;
		var inner = harmful ? DebuffInner : BuffInner;

		outline.Opacity = opacity;
		outline.StrokeWidth = ring;
		outline.DrawRectangle(x + ring / 2f, y + ring / 2f, width - ring, height - ring);

		inner.Opacity = opacity;
		inner.StrokeWidth = ring;
		inner.DrawRectangle(x + ring * 1.5f, y + ring * 1.5f, width - ring * 3f, height - ring * 3f);
	}
}