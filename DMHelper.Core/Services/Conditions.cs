using System.Text.RegularExpressions;

namespace DMHelper.Core.Services;

/// <summary>
/// Reads and changes a list such as "Prone, Poisoned (3)". The number is how many of the
/// creature's own turns are left. It stays plain text, so it can be edited by hand.
/// </summary>
public static partial class Conditions
{
    public static IReadOnlyList<string> Common { get; } = new[]
    {
        "Blinded", "Charmed", "Concentrating", "Deafened", "Frightened", "Grappled", "Incapacitated", "Invisible",
        "Paralyzed", "Petrified", "Poisoned", "Prone", "Restrained", "Stunned", "Unconscious"
    };

    /// <summary>Adds a condition, or replaces it when it is already there. With 0 turns it has no end.</summary>
    public static string Add(string list, string name, int turns)
    {
        name = name.Replace(",", " ").Trim();
        if (name.Length == 0)
            return list;

        var others = Split(list).Where(c => !string.Equals(NameOf(c), name, StringComparison.OrdinalIgnoreCase));
        return string.Join(", ", others.Append(turns > 0 ? $"{name} ({turns})" : name));
    }

    /// <summary>Counts one turn down, and drops the conditions that are over.</summary>
    public static string EndTurn(string list) => string.Join(", ", Split(list).Select(Shorten).OfType<string>());

    private static string? Shorten(string condition)
    {
        if (Timer().Match(condition) is not { Success: true } timer || !int.TryParse(timer.Groups["turns"].Value, out var turns))
            return condition;
        return turns > 1 ? $"{NameOf(condition)} ({turns - 1})" : null;
    }

    private static string NameOf(string condition) => Timer().Replace(condition, string.Empty);

    private static string[] Split(string list) =>
        list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    [GeneratedRegex(@"\s*\((?<turns>\d+)\)$", RegexOptions.ECMAScript)]
    private static partial Regex Timer();
}
