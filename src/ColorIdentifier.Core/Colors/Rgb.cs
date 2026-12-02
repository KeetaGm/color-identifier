using System.Globalization;

namespace ColorIdentifier.Core.Colors;

/// <summary>An sRGB color with 8 bits per channel.</summary>
public readonly record struct Rgb(byte R, byte G, byte B)
{
    /// <summary>Returns the color as "#RRGGBB" in upper case.</summary>
    public string ToHex() => $"#{R:X2}{G:X2}{B:X2}";

    /// <summary>Parses "#RRGGBB" or "RRGGBB" (case-insensitive).</summary>
    public static Rgb FromHex(string hex)
    {
        ArgumentNullException.ThrowIfNull(hex);
        var s = hex.Trim();
        if (s.StartsWith('#')) s = s[1..];
        if (s.Length != 6 || !int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v))
            throw new FormatException($"Invalid hex color: '{hex}'");
        return new Rgb((byte)(v >> 16), (byte)(v >> 8), (byte)v);
    }
}
