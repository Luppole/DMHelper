using DMHelper.Core.Services;

namespace DMHelper.Core.Tests;

public class DiceRollerTests
{
    private readonly DiceRoller _dice = new(new Random(1));

    [Fact]
    public void Rolls_stay_within_the_die()
    {
        var rolls = Enumerable.Range(0, 500).Select(_ => _dice.Roll("d6").Total).ToList();
        Assert.Equal(1, rolls.Min());
        Assert.Equal(6, rolls.Max());
    }

    [Fact]
    public void Adds_and_subtracts_every_term()
    {
        var result = _dice.Roll("2d6 + 1d4 - 1");
        Assert.Equal(3, result.Rolls.Count);
        Assert.Equal(result.Rolls.Sum() - 1, result.Total);
    }

    [Fact]
    public void Subtracts_dice()
    {
        var result = _dice.Roll("10-1d4");
        Assert.Equal(10 - result.Rolls[0], result.Total);
    }

    [Theory]
    [InlineData("7", 7)]
    [InlineData("3D1+2", 5)]
    public void Handles_constants_and_capitals(string expression, int total) =>
        Assert.Equal(total, _dice.Roll(expression).Total);

    [Theory]
    [InlineData("")]
    [InlineData("d")]
    [InlineData("2d")]
    [InlineData("2d6+")]
    [InlineData("fireball")]
    [InlineData("1d0")]
    [InlineData("99999d6")]
    [InlineData("99999999999")]
    public void Rejects_bad_notation(string expression) =>
        Assert.Throws<FormatException>(() => _dice.Roll(expression));
}
