using DMHelper.Core.Services;

namespace DMHelper.Core.Tests;

public class ConditionsTests
{
    [Theory]
    [InlineData("", "Prone", 0, "Prone")]
    [InlineData("Prone", "Poisoned", 3, "Prone, Poisoned (3)")]
    [InlineData("poisoned (1), Prone", "Poisoned", 5, "Prone, Poisoned (5)")]
    [InlineData("Poisoned (1)", "Poisoned", 0, "Poisoned")]
    [InlineData("Prone", "  ", 2, "Prone")]
    public void Adds_or_replaces(string list, string name, int turns, string expected) =>
        Assert.Equal(expected, Conditions.Add(list, name, turns));

    [Theory]
    [InlineData("", "")]
    [InlineData("Prone", "Prone")]
    [InlineData("Poisoned (3), Prone, Stunned (1)", "Poisoned (2), Prone")]
    [InlineData("Hexed (by Mira), Slowed(2)", "Hexed (by Mira), Slowed (1)")]
    [InlineData("Cursed (99999999999)", "Cursed (99999999999)")]
    public void Counts_a_turn_down(string list, string expected) =>
        Assert.Equal(expected, Conditions.EndTurn(list));
}
