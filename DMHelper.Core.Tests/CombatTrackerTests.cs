using DMHelper.Core.Models;
using DMHelper.Core.Services;
using DMHelper.Core.ViewModels;

namespace DMHelper.Core.Tests;

public class CombatTrackerTests
{
    private readonly CombatTrackerViewModel _combat = new(new DiceRoller(new Random(1)));

    private string Current => _combat.Combatants.Single(c => c.IsCurrentTurn).Name;

    private void Add(string name, int initiative, bool isPlayer = false) => _combat.Combatants.Add(new Combatant
    {
        Name = name, Initiative = initiative, HitPoints = 10, MaxHitPoints = 10, IsPlayer = isPlayer
    });

    [Fact]
    public void Goes_round_in_initiative_order()
    {
        Add("Slow", 3);
        Add("Fast", 18);
        _combat.StartEncounterCommand.Execute(null);
        Assert.Equal("Fast", Current);

        _combat.NextTurnCommand.Execute(null);
        Assert.Equal("Slow", Current);
        Assert.Equal(1, _combat.Round);

        _combat.NextTurnCommand.Execute(null);
        Assert.Equal("Fast", Current);
        Assert.Equal(2, _combat.Round);
    }

    [Fact]
    public void Skips_dead_monsters_but_not_downed_players()
    {
        Add("Hero", 20, isPlayer: true);
        Add("Goblin", 15);
        Add("Cleric", 10, isPlayer: true);
        _combat.StartEncounterCommand.Execute(null);
        _combat.Combatants[1].Damage(99);
        _combat.Combatants[2].Damage(10);

        _combat.NextTurnCommand.Execute(null);
        Assert.Equal("Cleric", Current);

        _combat.Combatants[2].Damage(99);
        _combat.NextTurnCommand.Execute(null);
        _combat.NextTurnCommand.Execute(null);
        Assert.Equal("Hero", Current);
        Assert.Equal(3, _combat.Round);
    }

    [Fact]
    public void Removing_the_active_combatant_passes_the_turn()
    {
        Add("A", 20);
        Add("B", 10);
        _combat.StartEncounterCommand.Execute(null);
        _combat.SelectedCombatant = _combat.Combatants[0];
        _combat.RemoveCombatantCommand.Execute(null);
        Assert.Equal("B", Current);
        Assert.Equal(1, _combat.Round);
    }

    [Fact]
    public void Hit_points_stay_between_zero_and_the_maximum()
    {
        var combatant = new Combatant { HitPoints = 10, MaxHitPoints = 12 };
        combatant.Heal(50);
        Assert.Equal(12, combatant.HitPoints);
        combatant.Damage(50);
        Assert.Equal(0, combatant.HitPoints);
        Assert.True(combatant.IsDown);
    }

    [Fact]
    public void Next_turn_on_an_empty_list_does_nothing()
    {
        _combat.NextTurnCommand.Execute(null);
        Assert.Equal(0, _combat.Round);
    }
}
