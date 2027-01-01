using System.Text.RegularExpressions;

namespace DMHelper.Core.Services;

public record DiceResult(string Expression, IReadOnlyList<int> Rolls, int Total)
{
    public override string ToString() => $"{Expression} = {Total}  [{string.Join(", ", Rolls)}]";
}

/// <summary>Rolls dice written in the usual notation, such as "d20+5" or "2d6 + 1d4 - 1".</summary>
public partial class DiceRoller
{
    private const int MaxDice = 1000;
    private const int MaxSides = 1000;

    private readonly Random _random;

    public DiceRoller(Random? random = null)
    {
        _random = random ?? Random.Shared;
    }

    public int RollD20() => _random.Next(1, 21);

    public DiceResult Roll(string expression)
    {
        var compact = Whitespace().Replace(expression ?? string.Empty, string.Empty).ToLowerInvariant();
        if (!WholeExpression().IsMatch(compact))
            throw new FormatException("Write dice like 2d6+3.");

        var rolls = new List<int>();
        var total = 0;

        foreach (Match term in Term().Matches(compact))
        {
            var sign = term.Groups["sign"].Value == "-" ? -1 : 1;

            if (!term.Groups["sides"].Success)
            {
                total += sign * ParseNumber(term.Groups["count"].Value, 1_000_000);
                continue;
            }

            var count = term.Groups["count"].Length == 0 ? 1 : ParseNumber(term.Groups["count"].Value, MaxDice);
            var sides = ParseNumber(term.Groups["sides"].Value, MaxSides);
            if (sides == 0 || rolls.Count + count > MaxDice)
                throw new FormatException($"Use up to {MaxDice} dice with 1 to {MaxSides} sides.");

            for (var i = 0; i < count; i++)
            {
                var roll = _random.Next(1, sides + 1);
                rolls.Add(roll);
                total += sign * roll;
            }
        }

        return new DiceResult(compact, rolls, total);
    }

    private static int ParseNumber(string text, int max)
    {
        if (!int.TryParse(text, out var number) || number > max)
            throw new FormatException($"{text} is too large.");
        return number;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"^[+-]?(\d*d\d+|\d+)([+-](\d*d\d+|\d+))*$", RegexOptions.ECMAScript)]
    private static partial Regex WholeExpression();

    [GeneratedRegex(@"(?<sign>[+-]?)(?=[\dd])(?<count>\d*)(d(?<sides>\d+))?(?=[+-]|$)", RegexOptions.ECMAScript)]
    private static partial Regex Term();
}
