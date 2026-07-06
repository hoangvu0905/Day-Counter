using System.Text.RegularExpressions;

namespace Annum.Core.Common;

/// <summary>Validation and normalization helpers for "#RRGGBB" color strings.</summary>
public static partial class ColorHex
{
    /// <summary>Matches a 6-digit hex color with a leading '#'.</summary>
    [GeneratedRegex("^#(?:[0-9a-fA-F]{6})$")]
    private static partial Regex HexPattern();

    /// <summary>Returns true when <paramref name="value"/> is a valid "#RRGGBB" string.</summary>
    public static bool IsValid(string? value) => value is not null && HexPattern().IsMatch(value);

    /// <summary>
    /// Returns the upper-cased "#RRGGBB" form.
    /// Throws <see cref="ArgumentException"/> when <paramref name="value"/> is invalid.
    /// </summary>
    public static string Normalize(string value)
    {
        if (!IsValid(value))
            throw new ArgumentException($"'{value}' is not a valid #RRGGBB color.", nameof(value));

        return value.ToUpperInvariant();
    }
}
