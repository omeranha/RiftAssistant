#nullable enable annotations
#nullable disable warnings
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using RiftAssistant.GameFiles;

namespace RiftAssistant.Engine;

internal static class TextureManager
{
	private static readonly Dictionary<long, Vortice.Direct2D1.ID2D1Bitmap> atlasPositionToBitmap = [];

	private static readonly Dictionary<uint, Texture> textureIdToTexture = [];

	private static readonly Dictionary<uint, string> sceneSnoToMinimapPath = [];

	private static readonly Dictionary<uint, Vortice.Direct2D1.ID2D1Bitmap> sceneSnoToMinimapBitmap = [];

	private static readonly Dictionary<uint, long> sceneSnoToLastAccessTicks = [];

	public static Texture? GetItemTexture(SnoItem snoItem)
	{
		return GetItemTexture(snoItem, HeroClass.Wizard, isFemale: true);
	}

	public static Texture? GetItemTexture(SnoItem snoItem, HeroClass heroClass, bool isFemale)
	{
		uint[] textureMap = snoItem.SnoActor.TextureMap;
		if (textureMap == null) {
			return null;
		}

		uint textureId = textureMap[(int)heroClass * 2 + ((!isFemale) ? 1 : 0)];
		if (textureId == 0) {
			textureId = textureMap[(int)heroClass * 2];
		}
		if (textureId == 0) {
			for (int i = 0; i < textureMap.Length; i++) {
				textureId = textureMap[i];
				if (textureId != 0) {
					break;
				}
			}
		}
		if (textureId != 0) {
			return GetTextureById(textureId);
		}
		return null;
	}

	public static Texture? GetTextureByName(string textureName)
	{
		return GetTextureById(HashTextureName(textureName, toLowerCase: false));
	}

	public static uint HashTextureName(string textureName, bool toLowerCase)
	{
		uint hash = 0u;
		byte[] bytes = Encoding.ASCII.GetBytes(toLowerCase ? textureName.ToLower() : textureName);
		foreach (byte b in bytes) {
			hash = hash * 33 + b;
		}
		return hash;
	}

	public static Texture? GetTextureById(uint textureId)
	{
		if (textureIdToTexture.TryGetValue(textureId, out Texture atlasTex) && atlasTex != null) {
			return atlasTex;
		}

		TextureIndexEntry? textureIndexEntry = SnoData.GetTextureIndexEntry(textureId);
		if (!textureIndexEntry.HasValue) {
			textureIdToTexture[textureId] = null;
			return null;
		}
		atlasTex = new Texture(new Lazy<Vortice.Direct2D1.ID2D1Bitmap>(delegate {
			if (!atlasPositionToBitmap.TryGetValue(textureIndexEntry.Value.AtlasPosition, out Vortice.Direct2D1.ID2D1Bitmap bitmap) || bitmap == null) {
				Bitmap atlasBitmap = (Bitmap)Image.FromStream(new MemoryStream(GameAtlases.Read(textureIndexEntry.Value.AtlasPosition)));
				bitmap = Overlay.Instance.ToDirect2DBitmap(atlasBitmap);
				atlasPositionToBitmap[textureIndexEntry.Value.AtlasPosition] = bitmap;
			}
			return bitmap;
		}), textureIndexEntry.Value.X, textureIndexEntry.Value.Y, textureIndexEntry.Value.W, textureIndexEntry.Value.H);
		textureIdToTexture[textureId] = atlasTex;
		return atlasTex;
	}
	public static Texture? GetTextureBySnoAndAnim(uint snoId, int animState)
	{
		if (animState < 0) {
			animState = 0;
		}
		TextureIndexEntry? textureIndexEntryBySnoIdWithAnimState = SnoData.GetTextureIndexEntryBySnoIdWithAnimState(((ulong)snoId << 32) + (uint)animState);
		if (!textureIndexEntryBySnoIdWithAnimState.HasValue) {
			return null;
		}
		return GetTextureById(textureIndexEntryBySnoIdWithAnimState.Value.Id);
	}

	public static Vortice.Direct2D1.ID2D1Bitmap? GetSceneMinimapBitmap(SnoScene scene)
	{
		string minimapPath = sceneSnoToMinimapPath[scene.Sno];
		if (string.IsNullOrEmpty(minimapPath)) {
			return null;
		}
		if (minimapPath == null) {
			minimapPath = "mmap\\mmap_" + scene.Code.ToLower(CultureInfo.InvariantCulture) + ".png";
			if (!File.Exists(minimapPath)) {
				sceneSnoToMinimapPath.Add(scene.Sno, "");
				return null;
			}
			sceneSnoToMinimapPath[scene.Sno] = minimapPath;
			Bitmap bitmap = new(minimapPath);
			bitmap.RotateFlip(RotateFlipType.Rotate90FlipNone);
			Vortice.Direct2D1.ID2D1Bitmap minimapBitmap = Overlay.Instance.ToDirect2DBitmap(bitmap);
			sceneSnoToMinimapBitmap[scene.Sno] = minimapBitmap;
		}
		sceneSnoToLastAccessTicks[scene.Sno] = CoreCollector.CurrentRealTimeTicks;
		return sceneSnoToMinimapBitmap[scene.Sno];
	}

	public static void CleanupCaches(long maxAgeTicks)
	{
		List<uint> expiredScenes = [];
		foreach (KeyValuePair<uint, Vortice.Direct2D1.ID2D1Bitmap> entry in (IEnumerable<KeyValuePair<uint, Vortice.Direct2D1.ID2D1Bitmap>>)sceneSnoToMinimapBitmap) {
			long lastAccessTicks = sceneSnoToLastAccessTicks[entry.Key];
			if (maxAgeTicks == -1 || maxAgeTicks - lastAccessTicks > 200000000) {
				entry.Value.Dispose();
				expiredScenes.Add(entry.Key);
			}
		}
		foreach (uint sceneSno in expiredScenes) {
			sceneSnoToMinimapBitmap.Remove(sceneSno);
			sceneSnoToMinimapPath.Remove(sceneSno);
		}
	}
}
