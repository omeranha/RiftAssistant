using System;
using System.Drawing;

namespace RiftAssistant;

internal static class AppIcon
{
	public static Icon? Load(int size)
	{
		string? path = Environment.ProcessPath;
		return path == null ? null : Icon.ExtractIcon(path, 0, size);
	}
}