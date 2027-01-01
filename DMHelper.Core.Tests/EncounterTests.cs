using DMHelper.Core.Models;
using DMHelper.Core.Services;
using DMHelper.Core.ViewModels;

namespace DMHelper.Core.Tests;

public class EncounterTests
{
    private static MonsterGroup Group(string cr, int count) => new() { ChallengeRating = cr, Count = count };

    [Theory]
    [InlineData(4, 1, "1/4", 1, 50, Difficulty.Trivial)]
    [InlineData(4, 1, "1/4", 2, 150, Difficulty.Easy)]
    [InlineData(4, 1, "1/4", 4, 400, Difficulty.Deadly)]
    [InlineData(4, 5, "5", 1, 1800, Difficulty.Easy)]
    [InlineData(2, 5, "5", 1, 2700, Difficulty.Deadly)]
    [InlineData(6, 5, "5", 1, 900, Difficulty.Trivial)]
    public void Rates_by_adjusted_xp(int size, int level, string cr, int count, int adjusted, Difficulty expected)
    {
        var rating = EncounterCalculator.Rate(size, level, new[] { Group(cr, count) });
        Assert.Equal(adjusted, rating.AdjustedXp);
        Assert.Equal(expected, rating.Difficulty);
    }

    [Fact]
    public void Editing_a_monster_updates_the_rating()
    {
        var encounter = new EncounterViewModel(new CombatTrackerViewModel(new DiceRoller()));
        encounter.AddMonsterCommand.Execute(null);
        encounter.SelectedMonster!.ChallengeRating = "10";
        Assert.Equal("Deadly", encounter.Difficulty);

        encounter.PartyLevel = 0;
        Assert.Equal("Check the party", encounter.Difficulty);
    }

    [Fact]
    public void Sends_numbered_monsters_to_combat()
    {
        var combat = new CombatTrackerViewModel(new DiceRoller());
        var encounter = new EncounterViewModel(combat);
        encounter.Monsters.Add(new MonsterGroup { Name = "Goblin", Count = 2, HitPoints = 7 });
        encounter.SendToCombatCommand.Execute(null);
        Assert.Equal(new[] { "Goblin 1", "Goblin 2" }, combat.Combatants.Select(c => c.Name));
        Assert.All(combat.Combatants, c => Assert.Equal(7, c.MaxHitPoints));
    }
}
