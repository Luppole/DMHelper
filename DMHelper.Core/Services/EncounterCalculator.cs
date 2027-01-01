using DMHelper.Core.Models;

namespace DMHelper.Core.Services;

public enum Difficulty { Trivial, Easy, Medium, Hard, Deadly }

public record EncounterRating(int BaseXp, double Multiplier, int AdjustedXp, Difficulty Difficulty);

/// <summary>Rates an encounter with the fifth edition (2014) XP thresholds.</summary>
public static class EncounterCalculator
{
    private static readonly Dictionary<string, int> XpByChallengeRating = new()
    {
        ["0"] = 10, ["1/8"] = 25, ["1/4"] = 50, ["1/2"] = 100,
        ["1"] = 200, ["2"] = 450, ["3"] = 700, ["4"] = 1100, ["5"] = 1800,
        ["6"] = 2300, ["7"] = 2900, ["8"] = 3900, ["9"] = 5000, ["10"] = 5900,
        ["11"] = 7200, ["12"] = 8400, ["13"] = 10000, ["14"] = 11500, ["15"] = 13000,
        ["16"] = 15000, ["17"] = 18000, ["18"] = 20000, ["19"] = 22000, ["20"] = 25000,
        ["21"] = 33000, ["22"] = 41000, ["23"] = 50000, ["24"] = 62000, ["25"] = 75000,
        ["26"] = 90000, ["27"] = 105000, ["28"] = 120000, ["29"] = 135000, ["30"] = 155000
    };

    // Easy, medium, hard and deadly XP for one character of each level, from 1 to 20.
    private static readonly int[][] Thresholds =
    {
        new[] { 25, 50, 75, 100 }, new[] { 50, 100, 150, 200 },
        new[] { 75, 150, 225, 400 }, new[] { 125, 250, 375, 500 },
        new[] { 250, 500, 750, 1100 }, new[] { 300, 600, 900, 1400 },
        new[] { 350, 750, 1100, 1700 }, new[] { 450, 900, 1400, 2100 },
        new[] { 550, 1100, 1600, 2400 }, new[] { 600, 1200, 1900, 2800 },
        new[] { 800, 1600, 2400, 3600 }, new[] { 1000, 2000, 3000, 4500 },
        new[] { 1100, 2200, 3400, 5100 }, new[] { 1250, 2500, 3800, 5700 },
        new[] { 1400, 2800, 4300, 6400 }, new[] { 1600, 3200, 4800, 7200 },
        new[] { 2000, 3900, 5900, 8800 }, new[] { 2100, 4200, 6300, 9500 },
        new[] { 2400, 4900, 7300, 10900 }, new[] { 2800, 5700, 8500, 12700 }
    };

    private static readonly double[] Multipliers = { 0.5, 1, 1.5, 2, 2.5, 3, 4, 5 };

    public static EncounterRating Rate(int partySize, int partyLevel, IEnumerable<MonsterGroup> monsters)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(partySize, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(partyLevel, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(partyLevel, Thresholds.Length);

        var baseXp = 0;
        var count = 0;
        foreach (var group in monsters.Where(m => m.Count > 0))
        {
            if (!XpByChallengeRating.TryGetValue(group.ChallengeRating.Trim(), out var xp))
                throw new FormatException($"{group.ChallengeRating} is not a challenge rating.");
            baseXp += xp * group.Count;
            count += group.Count;
        }

        var multiplier = count == 0 ? 1 : MultiplierFor(count, partySize);
        var adjusted = (int)(baseXp * multiplier);
        var passed = Thresholds[partyLevel - 1].Count(perCharacter => adjusted >= perCharacter * partySize);

        return new EncounterRating(baseXp, multiplier, adjusted, (Difficulty)passed);
    }

    private static double MultiplierFor(int monsters, int partySize)
    {
        var step = monsters switch { 1 => 1, 2 => 2, <= 6 => 3, <= 10 => 4, <= 14 => 5, _ => 6 };

        // Small parties move one step up the table and large parties one step down.
        if (partySize < 3) step++;
        else if (partySize > 5) step--;

        return Multipliers[step];
    }
}
