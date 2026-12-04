using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace RiftAssistant.GameFiles;

// Texture atlases are decoded from the game once, when the game data is generated, and kept as PNG files in the cache folder.
internal static class GameAtlases
{
	public static string Folder { get; } = Path.Combine(GameDataCache.Folder, "atlas");

	public static string PathOf(long sno) => Path.Combine(Folder, $"{sno}.png");

	public static byte[] Read(long sno)
	{
		string path = PathOf(sno);
		return File.Exists(path) ? File.ReadAllBytes(path) : [];
	}

	public static void Build(DiabloAssets assets, IEnumerable<int> atlases)
	{
		Directory.CreateDirectory(Folder);
		Parallel.ForEach(atlases, sno => {
			byte[] raw;
			lock (assets) {
				if (!assets.TryReadSno(sno, out raw)) return;
			}

			if (TextureImages.TryDecode(raw, out int width, out int height, out var bgra)) File.WriteAllBytes(PathOf(sno), PngWriter.Encode(width, height, bgra));
		});
	}
}
