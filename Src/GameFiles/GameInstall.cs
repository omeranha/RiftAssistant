using System;
using System.IO;
using System.Windows.Forms;

namespace RiftAssistant.GameFiles;

internal static class GameInstall
{
	public static string? Find(string savedFolder)
	{
		foreach (string candidate in new[] { savedFolder, DefaultFolder(Environment.SpecialFolder.ProgramFilesX86), DefaultFolder(Environment.SpecialFolder.ProgramFiles) }) {
			if (IsInstall(candidate)) return candidate;
		}

		return null;
	}

	public static bool IsInstall(string? folder)
	{
		return !string.IsNullOrWhiteSpace(folder) && File.Exists(Path.Combine(folder, ".build.info")) && Directory.Exists(Path.Combine(folder, "Data", "data"));
	}

	public static string? AskUser()
	{
		var proceed = MessageBox.Show("RiftAssistant could not find Diablo III in Program Files.\n\nSelect the Diablo III folder, the one that contains \"Diablo III.exe\" and the \"Data\" folder. The choice is saved.", "RiftAssistant", MessageBoxButtons.OKCancel, MessageBoxIcon.Information);
		if (proceed != DialogResult.OK) return null;

		using var dialog = new FolderBrowserDialog { Description = "Select the Diablo III folder", UseDescriptionForTitle = true, ShowNewFolderButton = false };
		while (dialog.ShowDialog() == DialogResult.OK) {
			if (IsInstall(dialog.SelectedPath)) return dialog.SelectedPath;

			var retry = MessageBox.Show($"This is not a Diablo III installation: {dialog.SelectedPath}\n\nThe folder must contain \".build.info\" and a \"Data\" folder.", "RiftAssistant", MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning);
			if (retry != DialogResult.Retry) return null;
		}

		return null;
	}

	private static string DefaultFolder(Environment.SpecialFolder programFiles) => Path.Combine(Environment.GetFolderPath(programFiles), "Diablo III");
}
