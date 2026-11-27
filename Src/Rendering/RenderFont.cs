#nullable enable annotations
#nullable disable warnings
using System;
using System.Collections.Generic;
using System.Numerics;
using Vortice;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;

namespace RiftAssistant.Rendering;

public class RenderFont : ITransparent, IFont, IDisposable
{
	internal class TextLayoutCacheEntry(RenderFont font, string? text)
	{
		public readonly RenderFont Font = font;
		public TextLayout Layout = new(Overlay.Instance.directWriteFactory.CreateTextLayout(text ?? "", font.GetTextFormat(), font.MaxWidth, font.MaxHeight));
		public long LastAccessTicks;
	}

	private readonly Lazy<ID2D1SolidColorBrush> brush;
	private Lazy<ID2D1SolidColorBrush> shadowBrush;

	internal IDWriteTextFormat TextFormat { get; private set; }

	public float baseFontSize;

	private bool needsLayoutUpdate;
	public Alignment Alignment { get; private set; }

	private const long TextCacheMaxAgeTicks = 50_000_000;

	private const int TextCacheMaxEntries = 2000;

	internal static readonly Dictionary<string, List<TextLayoutCacheEntry>> TextCache = [];

	internal static int CachedLayoutCount { get; private set; }

	public float Opacity
	{
		get => brush.Value.Opacity;
		set {
			brush.Value.Opacity = value;
			shadowBrush?.Value.Opacity = value;
		}
	}

	public bool HeavyShadow { get; set; }

	public int MaxWidth
	{
		get;
		set {
			if (field != value) {
				field = value;
				needsLayoutUpdate = true;
			}
		}
	} = 10000;

	public int MaxHeight
	{
		get;
		set {
			if (field != value) {
				field = value;
				needsLayoutUpdate = true;
			}
		}
	} = 100;

	public bool WordWrap
	{
		get;
		set {
			if (field != value) {
				field = value;
				needsLayoutUpdate = true;
			}
		}
	}

	public RenderFont(int alpha, int red, int green, int blue, string fontFamily, bool isBold, bool isItalic, float fontSize, Alignment alignment, bool wordWrap, bool enableShadow)
	{
		baseFontSize = fontSize;
		float scaledSize = GetScaledFontSize();
		Alignment = alignment;
		RecreateTextFormat(fontFamily, isBold ? FontWeight.Bold : FontWeight.Normal, isItalic ? Vortice.DirectWrite.FontStyle.Italic : Vortice.DirectWrite.FontStyle.Normal, scaledSize, wordWrap ? WordWrapping.Wrap : WordWrapping.NoWrap);

		var dxColor = new Color4(red / 255f, green / 255f, blue / 255f, alpha / 255f);
		brush = new Lazy<ID2D1SolidColorBrush>(() => Overlay.Instance.renderTarget.CreateSolidColorBrush(dxColor));
		if (enableShadow) {
			shadowBrush = new Lazy<ID2D1SolidColorBrush>(() => Overlay.Instance.renderTarget.CreateSolidColorBrush(new Color4(0f, 0f, 0f, 32f / 51f)));
		}
	}

	public void Dispose()
	{
		if (brush is { IsValueCreated: true }) {
			brush.Value.Dispose();
		}
		if (shadowBrush is { IsValueCreated: true }) {
			shadowBrush.Value.Dispose();
		}
		TextFormat?.Dispose();
		GC.SuppressFinalize(this);
	}

	public void SetShadowBrush(int alpha, int red, int green, int blue, bool heavy = false)
	{
		shadowBrush = new Lazy<ID2D1SolidColorBrush>(() => Overlay.Instance.renderTarget.CreateSolidColorBrush(new Color4(red / 255f, green / 255f, blue / 255f, alpha / 255f)));
		HeavyShadow = heavy;
	}

	private float GetScaledFontSize()
	{
		float num = baseFontSize >= 0f ? baseFontSize / 600f * GameWindowManager.Window.Size.Height : -baseFontSize;
		return Math.Max(num, 6f);
	}

	private IDWriteTextFormat? GetTextFormat()
	{
		float scaledSize = GetScaledFontSize();
		if (TextFormat == null || TextFormat.FontSize != scaledSize) {
			var familyName = TextFormat?.FontFamilyName ?? "Arial";
			var weight = TextFormat?.FontWeight ?? FontWeight.Normal;
			var style = TextFormat?.FontStyle ?? Vortice.DirectWrite.FontStyle.Normal;
			var wrapping = TextFormat?.WordWrapping ?? (WordWrap ? WordWrapping.Wrap : WordWrapping.NoWrap);

			RecreateTextFormat(familyName, weight, style, scaledSize, wrapping);
		}
		return TextFormat;
	}

	private void RecreateTextFormat(string familyName, FontWeight weight, Vortice.DirectWrite.FontStyle style, float fontSize, WordWrapping wrapping)
	{
		TextFormat?.Dispose();
		TextFormat = Overlay.Instance.directWriteFactory.CreateTextFormat(familyName, weight, style, fontSize);
		if (TextFormat.WordWrapping != wrapping) {
			TextFormat.WordWrapping = wrapping;
		}
		needsLayoutUpdate = true;
	}

	public void SetMaxSize(int maxWidth, int maxHeight)
	{
		if (maxWidth != MaxWidth || maxHeight != MaxHeight) {
			MaxWidth = maxWidth;
			MaxHeight = maxHeight;
			needsLayoutUpdate = true;
		}
	}

	public TextLayout GetTextLayout(string? text)
	{
		return RetrieveTextLayout(text, true);
	}

	public TextLayout GetTextLayoutManualDispose(string text)
	{
		return RetrieveTextLayout(text, false);
	}

	public TextLayout RetrieveTextLayout(string? text, bool useCache = true)
	{
		if (useCache) {
			if (text != null && TextCache.TryGetValue(text, out var list) && list != null) {
				for (int i = 0; i < list.Count; i++) {
					if (list[i].Font == this) {
						if (needsLayoutUpdate) {
							list[i].Layout.Dispose();
							list.RemoveAt(i);
							CachedLayoutCount--;
							break;
						}
						list[i].LastAccessTicks = CoreCollector.CurrentRealTimeTicks;
						return list[i].Layout;
					}
				}
			} else {
				list = [];
				if (text != null) {
					TextCache[text] = list;
				}
			}

			needsLayoutUpdate = false;

			var entry = new TextLayoutCacheEntry(this, text);
			list.Add(entry);
			CachedLayoutCount++;
			entry.LastAccessTicks = CoreCollector.CurrentRealTimeTicks;

			entry.Layout.SetWordWrap(WordWrap);
			return entry.Layout;
		}

		var textLayout = new TextLayout(Overlay.Instance.directWriteFactory.CreateTextLayout(text ?? "", GetTextFormat(), MaxWidth, MaxHeight));
		textLayout.SetWordWrap(WordWrap);
		return textLayout;
	}

	public void DrawText(string text, ScreenCoordinate coordinate, bool enableLayoutCache = true)
	{
		DrawText(text, coordinate.X, coordinate.Y, enableLayoutCache);
	}

	public void DrawText(string text, float x, float y, bool enableLayoutCache = true)
	{
		if (enableLayoutCache) {
			TextLayout textLayout = GetTextLayout(text);
			if (shadowBrush != null) {
				if (HeavyShadow) {
					Overlay.Instance.renderTarget.DrawTextLayout(new Vector2(x - 1f, y), textLayout.Native, shadowBrush.Value);
					Overlay.Instance.renderTarget.DrawTextLayout(new Vector2(x + 1f, y), textLayout.Native, shadowBrush.Value);
					Overlay.Instance.renderTarget.DrawTextLayout(new Vector2(x, y - 1f), textLayout.Native, shadowBrush.Value);
					Overlay.Instance.renderTarget.DrawTextLayout(new Vector2(x, y + 1f), textLayout.Native, shadowBrush.Value);
					Overlay.Instance.renderTarget.DrawTextLayout(new Vector2(x - 1f, y - 1f), textLayout.Native, shadowBrush.Value);
					Overlay.Instance.renderTarget.DrawTextLayout(new Vector2(x + 1f, y - 1f), textLayout.Native, shadowBrush.Value);
					Overlay.Instance.renderTarget.DrawTextLayout(new Vector2(x - 1f, y + 1f), textLayout.Native, shadowBrush.Value);
				}
				Overlay.Instance.renderTarget.DrawTextLayout(new Vector2(x + 1f, y + 1f), textLayout.Native, shadowBrush.Value);
			}
			Overlay.Instance.renderTarget.DrawTextLayout(new Vector2(x, y), textLayout.Native, brush.Value);
			return;
		}

		var textFormat = GetTextFormat();
		if (shadowBrush != null) {
			if (HeavyShadow) {
				Overlay.Instance.renderTarget.DrawText(text, textFormat, new Rect(x - 1f, y, 2000f, 50f), shadowBrush.Value);
				Overlay.Instance.renderTarget.DrawText(text, textFormat, new Rect(x + 1f, y, 2000f, 50f), shadowBrush.Value);
				Overlay.Instance.renderTarget.DrawText(text, textFormat, new Rect(x, y - 1f, 2000f, 50f), shadowBrush.Value);
				Overlay.Instance.renderTarget.DrawText(text, textFormat, new Rect(x, y + 1f, 2000f, 50f), shadowBrush.Value);
				Overlay.Instance.renderTarget.DrawText(text, textFormat, new Rect(x - 1f, y - 1f, 2000f, 50f), shadowBrush.Value);
				Overlay.Instance.renderTarget.DrawText(text, textFormat, new Rect(x + 1f, y - 1f, 2000f, 50f), shadowBrush.Value);
				Overlay.Instance.renderTarget.DrawText(text, textFormat, new Rect(x - 1f, y + 1f, 2000f, 50f), shadowBrush.Value);
			}
			Overlay.Instance.renderTarget.DrawText(text, textFormat, new Rect(x + 1f, y + 1f, 2000f, 50f), shadowBrush.Value);
		}
		Overlay.Instance.renderTarget.DrawText(text, textFormat, new Rect(x, y, 2000f, 50f), brush.Value);
	}

	public void DrawText(TextLayout textLayout, ScreenCoordinate coordinate)
	{
		DrawText(textLayout, coordinate.X, coordinate.Y);
	}

	public void DrawText(TextLayout textLayout, float x, float y)
	{
		if (shadowBrush != null) {
			if (HeavyShadow) {
				Overlay.Instance.renderTarget.DrawTextLayout(new Vector2(x - 1f, y), textLayout.Native, shadowBrush.Value);
				Overlay.Instance.renderTarget.DrawTextLayout(new Vector2(x + 1f, y), textLayout.Native, shadowBrush.Value);
				Overlay.Instance.renderTarget.DrawTextLayout(new Vector2(x, y - 1f), textLayout.Native, shadowBrush.Value);
				Overlay.Instance.renderTarget.DrawTextLayout(new Vector2(x, y + 1f), textLayout.Native, shadowBrush.Value);
				Overlay.Instance.renderTarget.DrawTextLayout(new Vector2(x - 1f, y - 1f), textLayout.Native, shadowBrush.Value);
				Overlay.Instance.renderTarget.DrawTextLayout(new Vector2(x + 1f, y - 1f), textLayout.Native, shadowBrush.Value);
				Overlay.Instance.renderTarget.DrawTextLayout(new Vector2(x - 1f, y + 1f), textLayout.Native, shadowBrush.Value);
			}
			Overlay.Instance.renderTarget.DrawTextLayout(new Vector2(x + 1f, y + 1f), textLayout.Native, shadowBrush.Value);
		}
		Overlay.Instance.renderTarget.DrawTextLayout(new Vector2(x, y), textLayout.Native, brush.Value);
	}

	internal static void CleanupCache(bool forceClearAll)
	{
		if (forceClearAll) {
			foreach (var kvp in TextCache) {
				foreach (var entry in kvp.Value) {
					entry.Layout.Dispose();
				}
			}
			TextCache.Clear();
			CachedLayoutCount = 0;
			return;
		}

		long oldestAllowed = CoreCollector.CurrentRealTimeTicks - TextCacheMaxAgeTicks;
		RemoveEntries(entry => entry.LastAccessTicks < oldestAllowed);
		if (CachedLayoutCount <= TextCacheMaxEntries) return;

		var lastAccess = new List<long>(CachedLayoutCount);
		foreach (var kvp in TextCache) {
			foreach (var entry in kvp.Value) {
				lastAccess.Add(entry.LastAccessTicks);
			}
		}

		lastAccess.Sort();
		long cutoff = lastAccess[CachedLayoutCount - TextCacheMaxEntries * 3 / 4];
		RemoveEntries(entry => entry.LastAccessTicks < cutoff);
	}

	private static void RemoveEntries(Func<TextLayoutCacheEntry, bool> shouldRemove)
	{
		List<string>? emptyKeys = null;
		foreach (var kvp in TextCache) {
			kvp.Value.RemoveAll(entry => {
				if (!shouldRemove(entry)) return false;

				entry.Layout.Dispose();
				CachedLayoutCount--;
				return true;
			});

			if (kvp.Value.Count == 0) (emptyKeys ??= []).Add(kvp.Key);
		}

		if (emptyKeys == null) return;

		foreach (var key in emptyKeys) {
			TextCache.Remove(key);
		}
	}
}