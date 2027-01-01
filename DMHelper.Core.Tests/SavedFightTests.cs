using DMHelper.Core.Models;
using DMHelper.Core.Services;
using DMHelper.Core.ViewModels;

namespace DMHelper.Core.Tests;

public sealed class SavedFightTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

    private string File_ => Path.Combine(_folder, "combat.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private CombatTrackerViewModel Open()
    {
        var combat = new CombatTrackerViewModel(new DiceRoller(new Random(1)), new JsonCombatStore(File_));
        combat.Load();
        return combat;
    }

    private static void Add(CombatTrackerViewModel combat, string name, bool isPlayer = false)
    {
        combat.NewName = name;
        combat.NewIsPlayer = isPlayer;
        combat.AddCombatantCommand.Execute(null);
    }

    [Fact]
    public void A_fight_goes_on_after_a_restart()
    {
        var before = Open();
        Add(before, "Mira", isPlayer: true);
        Add(before, "Ogre");
        before.StartEncounterCommand.Execute(null);
        before.NextTurnCommand.Execute(null);
        before.Combatants[0].Conditions = "Prone";

        var after = Open();
        Assert.Equal(new[] { "Mira", "Ogre" }, after.Combatants.Select(c => c.Name));
        Assert.Equal("Prone", after.Combatants[0].Conditions);
        Assert.True(after.Combatants[1].IsCurrentTurn);
        Assert.Equal(1, after.Round);
        Assert.False(after.UndoCommand.CanExecute(null));
    }

    [Fact]
    public void A_broken_file_is_kept()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(File_, "{ nope");
        var combat = Open();
        Assert.Contains("combat.json.broken", combat.Status);
        Add(combat, "Mira");
        Assert.Equal("{ nope", File.ReadAllText(File_ + ".broken"));
        Assert.Single(Open().Combatants);
    }

    [Fact]
    public void Undo_takes_back_one_step_at_a_time()
    {
        var combat = Open();
        combat.AddMonsters(new[] { new MonsterGroup { Name = "Goblin", Count = 3, HitPoints = 7 } });
        combat.StartEncounterCommand.Execute(null);
        combat.SelectedCombatant = combat.Combatants[1];
        combat.Amount = 4;
        combat.DamageCommand.Execute(null);
        combat.Combatants[1].Name = "Boss";
        combat.ClearCommand.Execute(null);

        combat.UndoCommand.Execute(null);
        Assert.Equal(new[] { "Goblin 1", "Boss", "Goblin 3" }, combat.Combatants.Select(c => c.Name));
        Assert.Equal(1, combat.Round);

        combat.UndoCommand.Execute(null);
        Assert.Equal(("Goblin 2", 3), (combat.Combatants[1].Name, combat.Combatants[1].HitPoints));
        combat.UndoCommand.Execute(null);
        Assert.Equal(7, combat.Combatants[1].HitPoints);
        Assert.Equal(7, Open().Combatants[1].HitPoints);
        combat.UndoCommand.Execute(null);
        combat.UndoCommand.Execute(null);
        Assert.Empty(combat.Combatants);
        Assert.False(combat.UndoCommand.CanExecute(null));
    }

    [Fact]
    public void A_command_that_changes_nothing_is_no_step()
    {
        var combat = Open();
        combat.ClearCommand.Execute(null);
        combat.NextTurnCommand.Execute(null);
        Assert.False(combat.UndoCommand.CanExecute(null));
    }

    [Fact]
    public void A_condition_lasts_for_the_turns_of_its_owner()
    {
        var combat = Open();
        Add(combat, "Mira", isPlayer: true);
        Add(combat, "Ogre");
        combat.StartEncounterCommand.Execute(null);
        combat.Condition = "Poisoned";
        combat.ConditionTurns = 1;
        combat.AddConditionCommand.Execute(null);

        combat.NextTurnCommand.Execute(null);
        Assert.Equal("Poisoned (1)", combat.Combatants[1].Conditions);
        combat.NextTurnCommand.Execute(null);
        Assert.Equal("", combat.Combatants[1].Conditions);
    }

    [Theory]
    [InlineData(8, 10)]
    [InlineData(30, 15)]
    public void Damage_reminds_of_concentration(int amount, int dc)
    {
        var combat = Open();
        Add(combat, "Mira", isPlayer: true);
        combat.SelectedCombatant!.Conditions = "Concentrating";
        combat.Amount = amount;
        combat.DamageCommand.Execute(null);
        Assert.Contains($"DC {dc} ", combat.Status);
    }

    [Fact]
    public void Only_a_dying_player_can_roll_a_death_save()
    {
        var combat = Open();
        Add(combat, "Mira", isPlayer: true);
        Assert.False(combat.RollDeathSaveCommand.CanExecute(null));
        combat.Amount = 10;
        combat.DamageCommand.Execute(null);
        Assert.True(combat.RollDeathSaveCommand.CanExecute(null));
        combat.RollDeathSaveCommand.Execute(null);
        Assert.StartsWith("Mira rolled", combat.Status);
    }
}
