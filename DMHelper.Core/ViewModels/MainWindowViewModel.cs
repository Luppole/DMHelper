using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DMHelper.Core.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    public CampaignViewModel Campaign { get; }
    public CombatTrackerViewModel Combat { get; }
    public EncounterViewModel Encounter { get; }
    public AssistantViewModel Assistant { get; }

    [ObservableProperty]
    private ObservableObject _currentView;

    public MainWindowViewModel(
        CampaignViewModel campaign,
        CombatTrackerViewModel combat,
        EncounterViewModel encounter,
        AssistantViewModel assistant)
    {
        Campaign = campaign;
        Combat = combat;
        Encounter = encounter;
        Assistant = assistant;
        _currentView = campaign;
    }

    [RelayCommand]
    private void NavigateTo(ObservableObject view) => CurrentView = view;

    /// <summary>Puts the characters of the open campaign in the combat tracker, and sets the party in the encounter builder.</summary>
    [RelayCommand]
    private void SendPartyToCombat()
    {
        var party = Campaign.SelectedCampaign?.Players.Where(p => p.DisplayName.Length > 0).ToList();
        if (party is not { Count: > 0 })
        {
            Campaign.Status = "Add players to the campaign first.";
            return;
        }

        var added = Combat.AddParty(party);
        Combat.Status = added == 0 ? "The whole party is already here." : $"Added {added} from {Campaign.SelectedCampaign!.Name}.";
        Encounter.PartySize = party.Count;
        Encounter.PartyLevel = Math.Clamp((int)Math.Round(party.Average(p => p.Level)), 1, 20);
        CurrentView = Combat;
    }
}
