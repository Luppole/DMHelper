using DMHelper.Core.Models;

namespace DMHelper.Core.Tests;

public class DeathSaveTests
{
    private readonly Combatant _hero = new() { Name = "Mira", IsPlayer = true, HitPoints = 5, MaxHitPoints = 20 };

    private void Save(params int[] rolls)
    {
        foreach (var roll in rolls)
            _hero.SaveAgainstDeath(roll);
    }

    [Fact]
    public void Three_successes_make_a_character_stable()
    {
        _hero.Damage(5);
        Save(10, 9, 15);
        Assert.Equal("Dying: 2 saved, 1 failed", _hero.State);
        Assert.Equal("Mira rolled 19 and is stable.", _hero.SaveAgainstDeath(19));
        Assert.False(_hero.IsDying);
        Assert.False(_hero.IsOut);
    }

    [Fact]
    public void A_one_counts_twice()
    {
        _hero.Damage(5);
        Save(2);
        Assert.Equal("Mira rolled 1 and died.", _hero.SaveAgainstDeath(1));
        Assert.True(_hero.IsOut);
        Assert.Throws<InvalidOperationException>(() => _hero.SaveAgainstDeath(20));
    }

    [Fact]
    public void A_twenty_or_healing_ends_it()
    {
        _hero.Damage(5);
        Save(3, 20);
        Assert.Equal((1, 0, ""), (_hero.HitPoints, _hero.DeathFailures, _hero.State));

        _hero.Damage(1);
        Save(3);
        _hero.Heal(4);
        Assert.Equal((4, 0), (_hero.HitPoints, _hero.DeathFailures));
    }

    [Fact]
    public void Damage_while_down_is_a_failure_and_wakes_up_the_danger()
    {
        _hero.Damage(5);
        Save(10, 10, 10);
        _hero.Damage(0);
        Assert.Equal("Stable", _hero.State);
        _hero.Damage(3);
        Assert.Equal("Dying: 0 saved, 1 failed", _hero.State);
    }

    [Theory]
    [InlineData(24, "Dying: 0 saved, 0 failed")]
    [InlineData(25, "Dead")]
    public void Enough_damage_past_zero_kills_at_once(int amount, string state)
    {
        _hero.Damage(amount);
        Assert.Equal(state, _hero.State);
    }

    [Fact]
    public void Monsters_make_no_death_saves()
    {
        var goblin = new Combatant { HitPoints = 7, MaxHitPoints = 7 };
        goblin.Damage(7);
        Assert.Equal("Down", goblin.State);
        Assert.True(goblin.IsOut);
        Assert.Throws<InvalidOperationException>(() => goblin.SaveAgainstDeath(10));
    }
}
