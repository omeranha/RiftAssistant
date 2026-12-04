using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace RiftAssistant.GameFiles;

// Game data generated from the installed game and kept in the user data folder.
internal static class GameDataCache
{
	private const int GeneratorVersion = 6;
	private const string StampName = "cache.txt";
	private const string DefaultLanguage = "enUS";
	private static readonly string[] NonLanguagePackages = ["Base", "Windows", "Mac"];

	private static List<string> languages = [];

	public static string Folder { get; } = Path.Combine(Program.UserDataFolder, "data");

	public static IReadOnlyList<string> Languages => languages;

	public static bool HasLanguage(string language) => languages.Contains(language);

	public static string PathOf(string fileName) => Path.Combine(Folder, fileName);

	public static string ResolveLanguage(string? requested)
	{
		string? match = languages.FirstOrDefault(language => string.Equals(language, requested?.Trim(), StringComparison.OrdinalIgnoreCase));
		if (match != null) return match;

		string fallback = languages.Contains(DefaultLanguage) ? DefaultLanguage : languages[0];
		if (!string.IsNullOrWhiteSpace(requested)) Logger.Info($"Language '{requested}' is not installed in the game, using {fallback}. Installed: {string.Join(", ", languages)}");
		return fallback;
	}

	public static void Prepare(string configuredGameFolder)
	{
		if (TryLoadStamp()) return;

		string gameFolder = GameInstall.Find(configuredGameFolder) ?? GameInstall.AskUser() ?? throw new StartupException("Diablo III was not found.\n\nRiftAssistant reads its game data from the installed game. Install Diablo III, or set GamePath in settings.json to the game folder.");
		if (gameFolder != configuredGameFolder) {
			SettingsManager.Current.GamePath = gameFolder;
			SettingsManager.Save();
		}

		try {
			Generate(gameFolder);
		} catch (Exception ex) when (ex is not StartupException) {
			throw new StartupException($"The game data could not be read from the Diablo III files.\n\nGame folder:\n{gameFolder}\n\n{ex.GetType().Name}: {ex.Message}", ex);
		}

		// Reading the game archives leaves a few hundred MB of arrays behind, which the GC would otherwise keep committed for the whole session.
		GC.Collect(2, GCCollectionMode.Aggressive, blocking: true, compacting: true);
	}

	private static void Generate(string gameFolder)
	{
		var watch = Stopwatch.StartNew();
		using var assets = DiabloAssets.Open(gameFolder);
		var installed = assets.Locales.Where(name => !NonLanguagePackages.Contains(name)).OrderBy(name => name, StringComparer.Ordinal).ToList();
		if (installed.Count == 0) throw new StartupException($"No game language is installed in {gameFolder}.\n\nStart the game once through the Battle.net launcher so it downloads its text files.");

		Directory.CreateDirectory(Folder);
		foreach (string file in Directory.GetFiles(Folder)) File.Delete(file);
		if (Directory.Exists(GameAtlases.Folder)) Directory.Delete(GameAtlases.Folder, true);

		var powers = new Lazy<(byte[] Powers, byte[] FormulaData)>(() => PowerTables.Build(assets));
		var scenes = new Lazy<(byte[] Scenes, byte[] Cells, byte[] Squares)>(() => WorldTables.BuildScenes(assets));
		var textures = new Lazy<(byte[] Index, List<int> Atlases)>(() => TextureTables.BuildIndex(assets));
		var executable = new Lazy<GameExecutable>(() => GameExecutable.Open(gameFolder));
		var outputs = new List<(string Name, Func<byte[]> Build)> {
			("gamebalance_item_types.bin", () => GameBalanceTables.BuildItemTypes(assets)),
			("gamebalance_monster_affixes.bin", () => GameBalanceTables.BuildMonsterAffixes(assets)),
			("gamebalance_item_affixes.bin", () => GameBalanceTables.BuildItemAffixes(assets)),
			("gamebalance_item_socketed_effects.bin", () => GameBalanceTables.BuildSocketedEffects(assets)),
			("gamebalance_power_formulas.bin", () => GameBalanceTables.BuildPowerFormulas(assets)),
			("gamebalance_actor_inventory_index.bin", () => ActorTables.BuildInventoryIndex(assets)),
			("experience_paragon.bin", ParagonExperience.Build),
			("powers.bin", () => powers.Value.Powers),
			("power_formula_data.bin", () => powers.Value.FormulaData),
			("tagmap_powers.bin", () => ExecutableTables.BuildPowerTags(executable.Value)),
			("acts.bin", () => WorldTables.BuildActs(assets)),
			("scene.bin", () => scenes.Value.Scenes),
			("scene_cell.bin", () => scenes.Value.Cells),
			("scene_square.bin", () => scenes.Value.Squares),
			("resource_index.bin", () => textures.Value.Index),
		};
		foreach (string language in installed) {
			string current = language;
			outputs.Add(($"strings_{current}.bin", () => StringTables.Build(assets, current)));
		}

		foreach (var (name, build) in outputs) {
			File.WriteAllBytes(PathOf(name), build());
		}

		GameAtlases.Build(assets, textures.Value.Atlases);
		var files = outputs.Select(output => output.Name).Concat(Directory.GetFiles(GameAtlases.Folder).Select(path => Path.GetRelativePath(Folder, path))).ToList();
		File.WriteAllLines(PathOf(StampName), [$"{GeneratorVersion}", .. files]);
		languages = installed;
		Logger.Info($"Game data generated from Diablo III {assets.Version} in {watch.ElapsedMilliseconds} ms");
	}

	private static bool TryLoadStamp()
	{
		string stamp = PathOf(StampName);
		if (!File.Exists(stamp)) return false;

		var lines = File.ReadAllLines(stamp);
		if (lines.Length < 2 || lines[0] != GeneratorVersion.ToString()) return false;

		var files = lines.Skip(1).ToList();
		if (!files.All(name => File.Exists(PathOf(name)))) return false;

		languages = [.. files.Where(name => name.StartsWith("strings_", StringComparison.Ordinal)).Select(name => Path.GetFileNameWithoutExtension(name)["strings_".Length..])];
		return languages.Count > 0;
	}
}
