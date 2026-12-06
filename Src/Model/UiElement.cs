using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;

namespace RiftAssistant.Model;

public class UiElement
{
	public long Address;

	public readonly ulong hashPath;

	internal readonly int hash;

	internal UiElement? RequiredVisible;

	internal UiElement? uiElement1;

	public int Bucket = -1;

	public bool IsResolved;

	public RectangleF rectangle;

	public float PaddingX;

	public float PaddingY;

	internal UiElementData Data { get; set; } = new UiElementData();

	public string Path { get; }

	public bool Visible { get; set; }

	public RectangleF Rectangle => rectangle;

	public int AnimState
	{
		get {
			if (!IsResolved) {
				return 0;
			}
			return Data.Index;
		}
	}

	public uint TextureSno
	{
		get {
			if (!IsResolved) {
				return 0u;
			}
			return Data.State;
		}
	}

	public float MinimapOffsetX => GameWindowManager.Read<float>(Address + 3216);

	public float MinimapOffsetY => GameWindowManager.Read<float>(Address + 3220);

	public uint LegendaryGemAcdId => GameWindowManager.Read<uint>(Address + 3944);

	public uint AcdId => GameWindowManager.Read<uint>(Address + 3248);

	public UiElement ReplacementWhenNotVisible { get; internal set; } = null!;

	public UiElement(string path, UiElement? inGameBottomHudUiElement = null, UiElement? requiredHidden = null)
	{
		Path = path;
		hashPath = HashPath(path.ToLower(CultureInfo.InvariantCulture));
		hash = (int)hashPath;
		rectangle = default(RectangleF);
		RequiredVisible = inGameBottomHudUiElement;
		uiElement1 = requiredHidden;
	}

	private static ulong HashPath(string toLower)
	{
		ulong hashValue = 14695981039346656037uL;
		for (int i = 0; i < toLower.Length; i++) {
			hashValue ^= (byte)toLower[i];
			hashValue *= 1099511628211L;
		}
		return hashValue;
	}

	public string? ReadText(Encoding? encoding = null, bool removeColors = false)
	{
		if (Data.TextAddress != 0L) {
			string text = GameWindowManager.ReadString(Data.TextAddress, 256, encoding ?? Encoding.ASCII, false);
			if (text.Length > 1 && text.StartsWith("\0c", ignoreCase: false, CultureInfo.InvariantCulture)) {
				int nullIndex = text.IndexOf('\0', 2);
				if (nullIndex > -1) {
					text = text.Remove(nullIndex).Trim();
				}
			} else {
				int nullIndex = text.IndexOf('\0');
				if (nullIndex > -1) {
					text = text.Remove(nullIndex).Trim();
				}
			}
			if (removeColors) {
				text = text.Replace("{/c}", "");
				while (true) {
					int colorStart = text.IndexOf("{c:");
					if (colorStart == -1) {
						break;
					}
					int colorEnd = text.IndexOf("}", colorStart);
					if (colorEnd == -1) {
						break;
					}
					text = text.Remove(colorStart, colorEnd - colorStart + 1);
				}
			}
			return text;
		}
		return null;
	}

	public void Refresh()
	{
		CoreCollector.UiElements.Resolve(this);
	}

	public unsafe void CollectChildPaths(string prefix, List<string> childPaths)
	{
		if (Data.ChildCount <= 0 || Data.ChildCount >= 10000) {
			return;
		}
		r_UIID[] childIds = new r_UIID[Data.ChildCount];
		childIds = GameWindowManager.ReadArray<r_UIID>(Data.ChildEntries, Data.ChildCount);
		for (int i = 0; i < Data.ChildCount; i++) {
			fixed (r_UIID* pUiid = &childIds[i]) {
				sbyte* pName = pUiid->struct24_0;
				string childPath = new string(pName);
				if (childPath.StartsWith(prefix)) {
					childPaths.Add(childPath);
				}
			}
		}
	}

	internal int GetChildCount()
	{
		return Data.ChildCount;
	}

	internal long ReadChildDataAddress(int index)
	{
		return GameWindowManager.Read<long>(Data.ChildEntries + 536 * index + 520);
	}

	public List<(string Text, int Top, int Bottom)> GetChildTextMetrics(Encoding? encoding = null)
	{
		var list = new List<(string Text, int Top, int Bottom)>();
		for (int i = 0; i < Data.ChildCount; i++) {
			long address = GameWindowManager.Read<long>(Data.ChildEntries + 536 * i + 520);
			var uiData = GameWindowManager.Read<UiElementData>(address);
			if (uiData.TextAddress == 0L) {
				continue;
			}

			float windowHeightScale = (float)GameWindowManager.Window.Size.Height / 1200f;
			float topF = Math.Min(2.1474836E+09f, Math.Max(-2.1474836E+09f, uiData.Top * windowHeightScale));
			float bottomF = Math.Min(2.1474836E+09f, Math.Max(-2.1474836E+09f, (uiData.Bottom - 1f) * windowHeightScale));
			string text = GameWindowManager.ReadString(uiData.TextAddress, 256, encoding ?? Encoding.ASCII, true);
			list.Add((text, Convert.ToInt32(topF), Convert.ToInt32(bottomF)));
		}
		return list;
	}

	public bool CoordinateInsideRectangle(int x, int y)
	{
		if ((float)x >= Rectangle.Left && (float)y >= Rectangle.Top && (float)x < Rectangle.Left + rectangle.Width) {
			return (float)y < Rectangle.Top + rectangle.Height;
		}
		return false;
	}
}
