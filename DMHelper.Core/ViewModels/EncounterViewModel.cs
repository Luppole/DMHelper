using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMHelper.Core.Models;
using DMHelper.Core.Services;

namespace DMHelper.Core.ViewModels;

public partial class EncounterViewModel : ObservableObject
{
    private readonly CombatTrackerViewModel _combat;

    public ObservableCollection<MonsterGroup> Monsters { get; } = new();

    [ObservableProperty]
    private int _partySize = 4;

    [ObservableProperty]
    private int _partyLevel = 1;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveMonsterCommand))]
    private MonsterGroup? _selectedMonster;

    [ObservableProperty]
    private string _difficulty = string.Empty;

    [ObservableProperty]
    private string _details = string.Empty;

    private bool HasSelection => SelectedMonster is not null;

    private bool HasMonsters => Monsters.Count > 0;

    public EncounterViewModel(CombatTrackerViewModel combat)
    {
        _combat = combat;
        Monsters.CollectionChanged += OnMonstersChanged;
        Rate();
    }

    partial void OnPartySizeChanged(int value) => Rate();

    partial void OnPartyLevelChanged(int value) => Rate();

    [RelayCommand]
    private void AddMonster()
    {
        var group = new MonsterGroup();
        Monsters.Add(group);
        SelectedMonster = group;
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void RemoveMonster() => Monsters.Remove(SelectedMonster!);

    [RelayCommand(CanExecute = nameof(HasMonsters))]
    private void SendToCombat() => _combat.AddMonsters(Monsters);

    private void OnMonstersChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (MonsterGroup group in e.OldItems ?? Array.Empty<MonsterGroup>())
            group.PropertyChanged -= OnMonsterEdited;
        foreach (MonsterGroup group in e.NewItems ?? Array.Empty<MonsterGroup>())
            group.PropertyChanged += OnMonsterEdited;

        SendToCombatCommand.NotifyCanExecuteChanged();
        Rate();
    }

    private void OnMonsterEdited(object? sender, EventArgs e) => Rate();

    private void Rate()
    {
        try
        {
            var rating = EncounterCalculator.Rate(PartySize, PartyLevel, Monsters);
            Difficulty = Monsters.Count == 0 ? "Add a monster" : rating.Difficulty.ToString();
            Details = $"{rating.BaseXp:N0} XP × {rating.Multiplier} = {rating.AdjustedXp:N0} adjusted XP";
        }
        catch (ArgumentOutOfRangeException)
        {
            Difficulty = "Check the party";
            Details = "A party has at least 1 character, from level 1 to 20.";
        }
        catch (FormatException ex)
        {
            Difficulty = "Check the monsters";
            Details = ex.Message;
        }
    }
}
