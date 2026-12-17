using System.Globalization;
using System.Text.RegularExpressions;

namespace Maviray.Blazor.Components.Pro.Grid.UI.Tests.Fixtures;

/// <summary>
/// The colours of the grid's theme stylesheet, <c>maviray.material.theme.css</c>, which the test project copies into
/// <c>Assets/</c> of its output: the hex colour of a theme variable or of a class that names one, and WCAG 2 luminance
/// and contrast.
/// </summary>
public static class ThemeColors
{
    private static readonly Lazy<string> Theme =
        new(() => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assets", "maviray.material.theme.css")));

    /// <summary>
    /// The colour of the one class of the form <c>{prefix}-(--variable)</c>, such as
    /// <c>group-hover:bg-(--theme-default-two)</c> for the prefix <c>group-hover:bg</c>, or
    /// <c>{prefix}-[color-mix(in_srgb,var(--variable)_N%,black)]</c>: the variable's colour shaded towards black.
    /// </summary>
    public static string In(IEnumerable<string> classes, string prefix)
    {
        var pattern = $@"^{Regex.Escape(prefix)}-(?:\((?<variable>--[\w-]+)\)|\[color-mix\(in_srgb,var\((?<variable>--[\w-]+)\)_(?<percent>\d+)%,black\)\])$";
        var match = classes.Select(c => Regex.Match(c, pattern)).Single(m => m.Success);
        var hex = Hex(match.Groups["variable"].Value);
        return match.Groups["percent"].Success ? Shade(hex, int.Parse(match.Groups["percent"].Value, CultureInfo.InvariantCulture) / 100.0) : hex;
    }

    /// <summary>The hex colour of a theme variable, following <c>var()</c> references.</summary>
    public static string Hex(string variable)
    {
        var current = variable;
        for (var depth = 0; depth < 10; depth++)
        {
            var match = Regex.Match(Theme.Value, $@"(?m)^\s*{Regex.Escape(current)}\s*:\s*([^;]+);");
            if (!match.Success)
            {
                throw new InvalidOperationException($"{current} is not defined in the theme stylesheet.");
            }

            var value = match.Groups[1].Value.Trim();
            if (value.StartsWith('#'))
            {
                return value;
            }

            var reference = Regex.Match(value, @"^var\((--[\w-]+)\)$");
            if (!reference.Success)
            {
                throw new InvalidOperationException($"{current} has the unsupported value '{value}'.");
            }

            current = reference.Groups[1].Value;
        }

        throw new InvalidOperationException($"{variable} does not resolve to a colour.");
    }

    /// <summary>The relative luminance of a hex colour: 0 for black, 1 for white.</summary>
    public static double Luminance(string hex)
    {
        var digits = hex.TrimStart('#');
        return 0.2126 * Channel(digits[..2]) + 0.7152 * Channel(digits[2..4]) + 0.0722 * Channel(digits[4..6]);
    }

    /// <summary>The contrast ratio between two hex colours, from 1 to 21.</summary>
    public static double Contrast(string hexA, string hexB)
    {
        var (a, b) = (Luminance(hexA), Luminance(hexB));
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    // color-mix(in srgb, colour N%, black) scales each encoded channel by N%.
    private static string Shade(string hex, double keep)
    {
        var digits = hex.TrimStart('#');
        int Scaled(string pair) => (int)Math.Round(Convert.ToInt32(pair, 16) * keep);
        return $"#{Scaled(digits[..2]):X2}{Scaled(digits[2..4]):X2}{Scaled(digits[4..6]):X2}";
    }

    private static double Channel(string hexPair)
    {
        var value = Convert.ToInt32(hexPair, 16) / 255.0;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
