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
}
