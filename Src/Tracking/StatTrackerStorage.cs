using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;

namespace RiftAssistant.Tracking;

internal sealed record StatTrackerSnapshot
{
	public int Version { get; set; } = StatTrackerStorage.CurrentVersion;
	public uint AreaSno { get; set; }
	public long ElapsedMilliseconds { get; set; }
	public long TownMilliseconds { get; set; }
	public double Experience { get; set; }
	public long Gold { get; set; }
	public long MonsterKill { get; set; }
	public long EliteKill { get; set; }
	public long DropAll { get; set; }
	public long DropWhite { get; set; }
	public long DropMagic { get; set; }
	public long DropRare { get; set; }
	public long DropLegendary { get; set; }
	public long DropAncient { get; set; }
	public long DropPrimalAncient { get; set; }
	public long DropGold { get; set; }
	public long DropBloodShard { get; set; }
	public long Death { get; set; }
	public double DamageDealtAll { get; set; }
	public double DamageDealtCrit { get; set; }
	public double DamageTaken { get; set; }
	public double Healing { get; set; }
	public double WalkYards { get; set; }

	public bool IsPlausible()
	{
		long[] counters = [ElapsedMilliseconds, TownMilliseconds, Gold, MonsterKill, EliteKill, DropAll, DropWhite, DropMagic, DropRare, DropLegendary, DropAncient, DropPrimalAncient, DropGold, DropBloodShard, Death];
		double[] amounts = [Experience, DamageDealtAll, DamageDealtCrit, DamageTaken, Healing, WalkYards];
		return Array.TrueForAll(counters, value => value >= 0) && Array.TrueForAll(amounts, value => double.IsFinite(value) && value >= 0.0);
	}
}

internal sealed class StatTrackerFile
{
	public int FormatVersion { get; set; } = StatTrackerStorage.FileFormatVersion;
	public IDictionary<string, StatTrackerSnapshot> Trackers { get; set; } = new Dictionary<string, StatTrackerSnapshot>();
}

// All trackers of one owner (an account or a hero) live in a single file, so a save cycle writes a few files instead of one per tracker.
internal static partial class StatTrackerStorage
{
	public const int CurrentVersion = 1;
	public const int FileFormatVersion = 2;

	private const int DailyRetentionDays = 30;
	private static readonly long TimeOnlyWriteThresholdMilliseconds = (long)TimeSpan.FromMinutes(15).TotalMilliseconds;

	private static readonly JsonSerializerOptions JsonOptions = new();
	private static readonly Lock Gate = new();
	private static readonly Lock DrainLock = new();
	private static readonly Dictionary<string, Store> Stores = new(StringComparer.OrdinalIgnoreCase);
	private static readonly AutoResetEvent WorkAvailable = new(false);
	private static Thread? writerThread;

	[GeneratedRegex(@"^total_(?:[^_]+_)?(\d{8})$")]
	private static partial Regex DailyKeyPattern();

	public static StatTrackerSnapshot? Read(string id, string key)
	{
		var store = GetStore(id);
		lock (Gate) {
			return store.Entries.GetValueOrDefault(key);
		}
	}

	public static void Write(string id, string key, StatTrackerSnapshot snapshot, bool force)
	{
		var store = GetStore(id);
		bool queue;
		lock (Gate) {
			store.Entries[key] = snapshot;
			queue = ShouldPersist(store, key, snapshot, force);
			if (queue) store.Dirty = true;
		}

		if (queue) Signal();
	}

	public static void Flush()
	{
		WritePending();
	}

	private static bool ShouldPersist(Store store, string key, StatTrackerSnapshot snapshot, bool force)
	{
		if (!store.Persisted.TryGetValue(key, out var last)) return true;
		if (last == snapshot) return false;

		return force || !IsMinorTimeChange(last, snapshot);
	}

	private static bool IsMinorTimeChange(StatTrackerSnapshot last, StatTrackerSnapshot current)
	{
		if (current with { ElapsedMilliseconds = last.ElapsedMilliseconds, TownMilliseconds = last.TownMilliseconds } != last) return false;

		return current.ElapsedMilliseconds - last.ElapsedMilliseconds < TimeOnlyWriteThresholdMilliseconds && current.TownMilliseconds - last.TownMilliseconds < TimeOnlyWriteThresholdMilliseconds;
	}

	private static Store GetStore(string id)
	{
		Store? store;
		bool signal;
		lock (Gate) {
			string fileName = SanitizeFileName(id);
			if (!Stores.TryGetValue(fileName, out store)) {
				store = Load(fileName);
				Stores[fileName] = store;
			}

			signal = store.Dirty;
		}

		if (signal) Signal();
		return store;
	}

	private static Store Load(string fileName)
	{
		var store = new Store(Path.Combine(Program.StatTrackerFolder, fileName + ".json"));
		var oldestDay = DateTime.Now.Date.AddDays(-DailyRetentionDays);

		var file = ReadFile<StatTrackerFile>(store.Path);
		if (file?.Trackers != null) {
			foreach (var (key, snapshot) in file.Trackers) {
				if (snapshot == null || !snapshot.IsPlausible()) {
					Logger.LogException($"[stat tracker] {fileName}.json has impossible values for '{key}', that entry was ignored");
					store.Dirty = true;
					continue;
				}

				if (IsExpiredDay(key, oldestDay)) {
					store.Dirty = true;
					continue;
				}

				store.Entries[key] = snapshot;
				store.Persisted[key] = snapshot;
			}
		}

		if (!Directory.Exists(Program.StatTrackerFolder)) return store;

		string prefix = fileName + "_";
		int imported = 0;
		foreach (string legacyPath in Directory.GetFiles(Program.StatTrackerFolder, prefix + "*.json")) {
			string legacyName = Path.GetFileName(legacyPath);
			if (!legacyName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) continue;

			string key = legacyName[prefix.Length..^".json".Length];
			var snapshot = ReadFile<StatTrackerSnapshot>(legacyPath);
			if (snapshot == null) continue;

			if (!snapshot.IsPlausible()) {
				Logger.LogException($"[stat tracker] {legacyName} has impossible values and was ignored");
				KeepDamagedCopy(legacyPath);
				continue;
			}

			if (!store.Entries.ContainsKey(key) && !IsExpiredDay(key, oldestDay)) {
				store.Entries[key] = snapshot;
				imported++;
			}

			store.LegacyFiles.Add(legacyPath);
			store.Dirty = true;
		}

		if (imported > 0) Logger.Info($"[stat tracker] merged {imported} per-tracker files into {fileName}.json");
		return store;
	}

	private static T? ReadFile<T>(string path) where T : class
	{
		try {
			if (!File.Exists(path)) return null;

			return JsonSerializer.Deserialize<T>(File.ReadAllText(path, Encoding.UTF8), JsonOptions);
		} catch (JsonException ex) {
			Logger.LogException($"[stat tracker] {Path.GetFileName(path)} is damaged and was ignored: {ex.Message}");
			KeepDamagedCopy(path);
			return null;
		} catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
			Logger.LogException($"[stat tracker] could not read {Path.GetFileName(path)}: {ex.Message}");
			return null;
		}
	}

	private static bool IsExpiredDay(string key, DateTime oldestDay)
	{
		var match = DailyKeyPattern().Match(key);
		return match.Success && DateTime.TryParseExact(match.Groups[1].Value, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) && day < oldestDay;
	}

	private static void Signal()
	{
		EnsureWriterThread();
		WorkAvailable.Set();
	}

	private static void EnsureWriterThread()
	{
		if (writerThread != null) return;

		lock (Gate) {
			if (writerThread != null) return;

			writerThread = new Thread(() => {
				while (true) {
					WorkAvailable.WaitOne();
					WritePending();
				}
			}) {
				IsBackground = true,
				Name = "StatTrackerWriter"
			};
			writerThread.Start();
		}
	}

	private static void WritePending()
	{
		lock (DrainLock) {
			var failed = new HashSet<Store>();
			while (true) {
				Store? store = null;
				Dictionary<string, StatTrackerSnapshot>? entries = null;
				string[] legacyFiles = [];
				lock (Gate) {
					foreach (var candidate in Stores.Values) {
						if (!candidate.Dirty || failed.Contains(candidate)) continue;

						store = candidate;
						store.Dirty = false;
						entries = new Dictionary<string, StatTrackerSnapshot>(store.Entries);
						legacyFiles = [.. store.LegacyFiles];
						break;
					}
				}

				if (store == null) return;

				bool written = TryWriteFile(store.Path, entries!);
				lock (Gate) {
					if (written) {
						store.Persisted = entries!;
						store.LegacyFiles.RemoveAll(path => legacyFiles.Contains(path));
					} else {
						store.Dirty = true;
						failed.Add(store);
					}
				}

				if (written) DeleteLegacyFiles(legacyFiles);
			}
		}
	}

	private static bool TryWriteFile(string path, Dictionary<string, StatTrackerSnapshot> entries)
	{
		try {
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			string temporaryPath = path + ".tmp";
			var file = new StatTrackerFile { Trackers = new SortedDictionary<string, StatTrackerSnapshot>(entries, StringComparer.Ordinal) };
			File.WriteAllText(temporaryPath, JsonSerializer.Serialize(file, JsonOptions), Encoding.UTF8);
			File.Move(temporaryPath, path, true);
			return true;
		} catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
			Logger.LogException($"[stat tracker] could not save {Path.GetFileName(path)}: {ex.Message}");
			return false;
		}
	}

	private static void DeleteLegacyFiles(string[] paths)
	{
		foreach (string path in paths) {
			try {
				File.Delete(path);
			} catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
				Logger.LogException($"[stat tracker] could not remove merged file {Path.GetFileName(path)}: {ex.Message}");
			}
		}
	}

	private static string SanitizeFileName(string name)
	{
		var builder = new StringBuilder(name.Length);
		foreach (char c in name) {
			builder.Append(Array.IndexOf(Path.GetInvalidFileNameChars(), c) >= 0 ? '_' : c);
		}

		return builder.ToString();
	}

	private static void KeepDamagedCopy(string path)
	{
		try {
			File.Copy(path, path + ".damaged", true);
		} catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
		}
	}

	private sealed class Store(string path)
	{
		public string Path { get; } = path;
		public Dictionary<string, StatTrackerSnapshot> Entries { get; } = [];
		public Dictionary<string, StatTrackerSnapshot> Persisted { get; set; } = [];
		public List<string> LegacyFiles { get; } = [];
		public bool Dirty { get; set; }
	}
}
