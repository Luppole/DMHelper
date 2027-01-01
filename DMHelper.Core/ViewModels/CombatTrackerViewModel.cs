using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMHelper.Core.Models;
using DMHelper.Core.Services;

namespace DMHelper.Core.ViewModels;

public partial class CombatTrackerViewModel : ObservableObject
{
    private readonly DiceRoller _dice;

    public ObservableCollection<Combatant> Combatants { get; } = new();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveCombatantCommand))]
    [NotifyCanExecuteChangedFor(nameof(DamageCommand))]
    [NotifyCanExecuteChangedFor(nameof(HealCommand))]
    private Combatant? _selectedCombatant;

    [ObservableProperty]
    private string _newName = string.Empty;

    [ObservableProperty]
    private int _newHitPoints = 10;

    [ObservableProperty]
    private int _newInitiativeBonus;

    [ObservableProperty]
    private bool _newIsPlayer;

    [ObservableProperty]
    private int _amount = 5;

    /// <summary>The current round, or 0 before the fight starts.</summary>
    [ObservableProperty]
    private int _round;

    private bool HasSelection => SelectedCombatant is not null;

    public CombatTrackerViewModel(DiceRoller dice)
    {
        _dice = dice;
    }

    [RelayCommand]
    private void AddCombatant()
    {
        var name = string.IsNullOrWhiteSpace(NewName) ? $"Combatant {Combatants.Count + 1}" : NewName.Trim();
        SelectedCombatant = Add(name, NewHitPoints, NewInitiativeBonus, NewIsPlayer);
        NewName = string.Empty;
    }

    public void AddMonsters(IEnumerable<MonsterGroup> groups)
    {
        foreach (var group in groups)
        {
            for (var i = 1; i <= group.Count; i++)
                Add(group.Count == 1 ? group.Name : $"{group.Name} {i}", group.HitPoints, 0, false);
        }
    }

    private Combatant Add(string name, int hitPoints, int bonus, bool isPlayer)
    {
        hitPoints = Math.Max(1, hitPoints);
        var combatant = new Combatant
        {
            Name = name,
            HitPoints = hitPoints,
            MaxHitPoints = hitPoints,
            InitiativeBonus = bonus,
            IsPlayer = isPlayer
        };
        Combatants.Add(combatant);
        return combatant;
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void RemoveCombatant()
    {
        var removed = SelectedCombatant!;
        if (removed.IsCurrentTurn && Combatants.Count > 1)
            NextTurn();
        removed.IsCurrentTurn = false;

        Combatants.Remove(removed);
        SelectedCombatant = null;
        if (Combatants.Count == 0)
            Round = 0;
    }

    [RelayCommand]
    private void RollInitiative()
    {
        foreach (var combatant in Combatants)
            combatant.Initiative = _dice.RollD20() + combatant.InitiativeBonus;
    }

    /// <summary>Sorts everyone by initiative and gives the first one the turn.</summary>
    [RelayCommand]
    private void StartEncounter()
    {
        var order = Combatants
            .OrderByDescending(c => c.Initiative)
            .ThenByDescending(c => c.InitiativeBonus)
            .ToList();

        for (var i = 0; i < order.Count; i++)
        {
            Combatants.Move(Combatants.IndexOf(order[i]), i);
            order[i].IsCurrentTurn = i == 0;
        }

        Round = order.Count == 0 ? 0 : 1;
    }

    /// <summary>Moves to the next one in order, and skips monsters with no hit points left.</summary>
    [RelayCommand]
    private void NextTurn()
    {
        if (Combatants.Count == 0)
            return;

        if (Round == 0)
        {
            StartEncounter();
            return;
        }

        var current = -1;
        for (var i = 0; i < Combatants.Count; i++)
        {
            if (Combatants[i].IsCurrentTurn)
                current = i;
        }

        for (var step = 1; step <= Combatants.Count; step++)
        {
            var index = current + step;
            var next = Combatants[index % Combatants.Count];
            if (next.IsDown && !next.IsPlayer)
                continue;

            if (current >= 0)
                Combatants[current].IsCurrentTurn = false;
            next.IsCurrentTurn = true;
            if (index >= Combatants.Count)
                Round++;
            return;
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Damage() => SelectedCombatant!.Damage(Amount);

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Heal() => SelectedCombatant!.Heal(Amount);

    [RelayCommand]
    private void Clear()
    {
        Combatants.Clear();
        SelectedCombatant = null;
        Round = 0;
    }
}
