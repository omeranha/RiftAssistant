using System;
using System.Globalization;

namespace RiftAssistant.Model;

public static class Formatting
{
	private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

	private static readonly (double Divisor, string Suffix)[] Units = {
		(1e3,  "K"),
		(1e6,  "M"),
		(1e9,  "B"),
		(1e12, "T"),
		(1e15, "Qa")
	};
	public static string? ValueToString(long value, ValueFormat format)
	{
		if (value < 0)
			return "-" + ValueToString(-(double)value, format);

		return ValueToString((double)value, format);
	}

	public static string? ValueToString(double value, ValueFormat format)
	{
		if (value < 0)
			return "-" + ValueToString(-value, format);

		switch (format) {
			case ValueFormat.NormalNumber:
				return value.ToString("#,0.0", Culture);

			case ValueFormat.NormalNumberNoDecimal:
				return value.ToString("#,0", Culture);

			case ValueFormat.LongNumber:
				return FormatScaled(value, false);

			case ValueFormat.ShortNumber:
				return FormatScaled(value, true);

			case ValueFormat.AlwaysK:
				return (value / 1e3).ToString("#,0.0K", Culture);

			case ValueFormat.AlwaysKNoDecimal:
				return (value / 1e3).ToString("#,0K", Culture);

			case ValueFormat.AlwaysM:
				return (value / 1e6).ToString("#,0.0M", Culture);

			case ValueFormat.AlwaysMNoDecimal:
				return (value / 1e6).ToString("#,0M", Culture);

			case ValueFormat.LongTime:
			{
				var ts = TimeSpan.FromTicks((long)value);
				return (ts.Hours > 0 ? $"{ts.Hours}h " : "") + ts.ToString("m\\m\\ ss\\s", Culture);
			}

			case ValueFormat.LongTimeNoSeconds:
			{
				var ts = TimeSpan.FromTicks((long)value);
				return (ts.Hours > 0 ? $"{ts.Hours}h " : "") + ts.ToString("m\\m", Culture);
			}

			default:
				return null;
		}
	}

	private static string FormatScaled(double value, bool useShortDecimals)
	{
		if (value == 0)
			return "0";

		if (value < 100)
			return value.ToString("0.0", Culture);

		if (value < 1000)
			return value.ToString("0", Culture);

		if (value < 10000)
			return value.ToString("#,0", Culture);

		int maxDecimals = useShortDecimals ? 1 : 2;
		for (int i = 0; i < Units.Length; i++) {
			double scaled = value / Units[i].Divisor;
			int decimals = scaled < 10 ? maxDecimals : scaled < 100 ? 1 : 0;
			double rounded = Math.Round(scaled, decimals, MidpointRounding.AwayFromZero);
			if (rounded >= 1000 && i < Units.Length - 1)
				continue;

			string pattern = decimals == 0 ? "#,0" : "#,0." + new string('#', decimals);
			return rounded.ToString(pattern, Culture) + Units[i].Suffix;
		}

		return value.ToString("#,0", Culture);
	}
}