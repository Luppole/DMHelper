using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMHelper.Core.Models;
using DMHelper.Core.Services;
using Newtonsoft.Json;

namespace DMHelper.Core.ViewModels;

public partial class CombatTrackerViewModel : ObservableObject
{
    private const int MaxUndo = 100;

    private readonly DiceRoller _dice;
    private readonly ICombatStore? _store;

    // The fight as JSON after each change, so that undo can go back to any of them.
    private readonly List<string> _undo = new();
    private string _current;
    private bool _busy;

    public ObservableCollection<Combatant> Combatants { get; } = new();

    public IReadOnlyList<string> CommonConditions => Conditions.Common;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveCombatantCommand))]
    [NotifyCanExecuteChangedFor(nameof(DamageCommand))]
    [NotifyCanExecuteChangedFor(nameof(HealCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddConditionCommand))]
    [NotifyCanExecuteChangedFor(nameof(RollDeathSaveCommand))]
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

    [ObservableProperty]
    private string _condition = Conditions.Common[0];

    /// <summary>How many turns a new condition lasts, or 0 when it has no end.</summary>
    [ObservableProperty]
    private int _conditionTurns;

    /// <summary>The current round, or 0 before the fight starts.</summary>
    [ObservableProperty]
    private int _round;

    [ObservableProperty]
    private string _status = string.Empty;

    private bool HasSelection => SelectedCombatant is not null;

    private bool IsSelectionDying => SelectedCombatant?.IsDying == true;

    private bool CanUndo => _undo.Count > 0;

    public CombatTrackerViewModel(DiceRoller dice, ICombatStore? store = null)
    {
        _dice = dice;
        _store = store;
        _current = Serialize();
        Combatants.CollectionChanged += OnCombatantsChanged;
    }

    /// <summary>Brings back the fight from last time.</summary>
    public void Load()
    {
        try
        {
            if (_store?.Load() is not { Combatants.Count: > 0 } state)
                return;

            Show(state);
            _current = Serialize();
            Status = "This is the fight from last time.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Status = $"Could not open the last fight. {ex.Message}";
        }
    }

    [RelayCommand]
    private void AddCombatant() => Change(() =>
    {
        var name = string.IsNullOrWhiteSpace(NewName) ? $"Combatant {Combatants.Count + 1}" : NewName.Trim();
        SelectedCombatant = Add(name, NewHitPoints, NewInitiativeBonus, NewIsPlayer);
        NewName = string.Empty;
    });

    public void AddMonsters(IEnumerable<MonsterGroup> groups) => Change(() =>
    {
        foreach (var group in groups)
        {
            for (var i = 1; i <= group.Count; i++)
                Add(group.Count == 1 ? group.Name : $"{group.Name} {i}", group.HitPoints, 0, false);
        }
    });

    /// <summary>Adds the characters that are not in the fight yet, and returns how many that were.</summary>
    public int AddParty(IEnumerable<Player> players)
    {
        var added = 0;
        Change(() =>
        {
            foreach (var player in players)
            {
                var name = player.DisplayName;
                if (name.Length == 0 || Combatants.Any(c => c.IsPlayer && c.Name == name))
                    continue;
                Add(name, player.MaxHitPoints, player.InitiativeBonus, true);
                added++;
            }
        });
        return added;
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
    private void RemoveCombatant() => Change(() =>
    {
        var removed = SelectedCombatant!;
        if (removed.IsCurrentTurn && Combatants.Count > 1)
            PassTurn();
        removed.IsCurrentTurn = false;

        Combatants.Remove(removed);
        SelectedCombatant = null;
        if (Combatants.Count == 0)
            Round = 0;
    });

    [RelayCommand]
    private void RollInitiative() => Change(() =>
    {
        foreach (var combatant in Combatants)
            combatant.Initiative = _dice.RollD20() + combatant.InitiativeBonus;
    });

    /// <summary>Sorts everyone by initiative and gives the first one the turn.</summary>
    [RelayCommand]
    private void StartEncounter() => Change(Start);

    private void Start()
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

    /// <summary>Ends the turn, and starts the fight if it has not started.</summary>
    [RelayCommand]
    private void NextTurn() => Change(() =>
    {
        if (Round == 0)
        {
            Start();
            return;
        }

        if (Combatants.LastOrDefault(c => c.IsCurrentTurn) is { } ending)
            ending.Conditions = Conditions.EndTurn(ending.Conditions);
        PassTurn();
    });

    /// <summary>Moves to the next one in order, and skips dead monsters and players.</summary>
    private void PassTurn()
    {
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
            if (next.IsOut)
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
    private void Damage() => Change(() =>
    {
        var target = SelectedCombatant!;
        target.Damage(Amount);
        if (Amount > 0 && target.Conditions.Contains("Concentrating", StringComparison.OrdinalIgnoreCase))
            Status = $"{target.Name} makes a Constitution save with DC {Math.Max(10, Amount / 2)} to keep concentrating.";
    });

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Heal() => Change(() => SelectedCombatant!.Heal(Amount));

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void AddCondition() => Change(() =>
    {
        var target = SelectedCombatant!;
        target.Conditions = Conditions.Add(target.Conditions, Condition ?? string.Empty, ConditionTurns);
    });

    [RelayCommand(CanExecute = nameof(IsSelectionDying))]
    private void RollDeathSave() => Change(() => Status = SelectedCombatant!.SaveAgainstDeath(_dice.RollD20()));

    [RelayCommand]
    private void Clear() => Change(() =>
    {
        Combatants.Clear();
        SelectedCombatant = null;
        Round = 0;
    });

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void Undo()
    {
        var selected = SelectedCombatant is null ? -1 : Combatants.IndexOf(SelectedCombatant);
        _current = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        Show(JsonConvert.DeserializeObject<CombatState>(_current)!);
        SelectedCombatant = Combatants.ElementAtOrDefault(selected);
        Status = string.Empty;
        Save();
        UndoCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Does something that is one step for undo, however much it changes.</summary>
    private void Change(Action action)
    {
        Status = string.Empty;
        _busy = true;
        try
        {
            action();
        }
        finally
        {
            _busy = false;
        }

        Remember();
    }

    private void Remember()
    {
        RollDeathSaveCommand.NotifyCanExecuteChanged();
        var now = Serialize();
        if (now == _current)
            return;

        _undo.Add(_current);
        if (_undo.Count > MaxUndo)
            _undo.RemoveAt(0);
        _current = now;
        UndoCommand.NotifyCanExecuteChanged();
        Save();
    }

    private void Save()
    {
        try
        {
            _store?.Save(State());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Status = $"Could not save the fight. {ex.Message}";
        }
    }

    private CombatState State() => new() { Round = Round, Combatants = Combatants.ToList() };

    private string Serialize() => JsonConvert.SerializeObject(State());

    private void Show(CombatState state)
    {
        _busy = true;
        foreach (var combatant in Combatants)
            combatant.PropertyChanged -= OnCombatantEdited;
        Combatants.Clear();
        foreach (var combatant in state.Combatants)
            Combatants.Add(combatant);
        Round = state.Round;
        _busy = false;
    }

    private void OnCombatantsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action != NotifyCollectionChangedAction.Move)
        {
            foreach (Combatant combatant in e.OldItems ?? Array.Empty<Combatant>())
                combatant.PropertyChanged -= OnCombatantEdited;
            foreach (Combatant combatant in e.NewItems ?? Array.Empty<Combatant>())
                combatant.PropertyChanged += OnCombatantEdited;
        }

        if (!_busy)
            Remember();
    }

    // Somebody typed in the table.
    private void OnCombatantEdited(object? sender, PropertyChangedEventArgs e)
    {
        if (!_busy)
            Remember();
    }
}
