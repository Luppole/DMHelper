using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMHelper.Core.Models;
using DMHelper.Core.Services;

namespace DMHelper.Core.ViewModels;

public partial class CampaignViewModel : ObservableObject
{
    private readonly ICampaignStore _store;
    private readonly IConfirmation _confirmation;

    public ObservableCollection<Campaign> Campaigns { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyCanExecuteChangedFor(nameof(SaveCampaignCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCampaignCommand))]
    private Campaign? _selectedCampaign;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CreateCampaignCommand))]
    private string _newCampaignName = string.Empty;

    [ObservableProperty]
    private string _newCampaignDescription = string.Empty;

    [ObservableProperty]
    private string _status = string.Empty;

    public bool HasSelection => SelectedCampaign is not null;

    private bool CanCreate => !string.IsNullOrWhiteSpace(NewCampaignName);

    public CampaignViewModel(ICampaignStore store, IConfirmation confirmation)
    {
        _store = store;
        _confirmation = confirmation;
    }

    [RelayCommand]
    private Task LoadAsync() => TryAsync("load your campaigns", async () =>
    {
        var campaigns = await _store.GetAllAsync();
        Campaigns.Clear();
        foreach (var campaign in campaigns)
            Campaigns.Add(campaign);
        SelectedCampaign = Campaigns.FirstOrDefault();
        Status = string.Empty;
    });

    [RelayCommand(CanExecute = nameof(CanCreate))]
    private Task CreateCampaignAsync() => TryAsync("create the campaign", async () =>
    {
        var campaign = new Campaign
        {
            Name = NewCampaignName.Trim(),
            Description = NewCampaignDescription.Trim()
        };

        await _store.SaveAsync(campaign);
        Campaigns.Add(campaign);
        SelectedCampaign = campaign;
        NewCampaignName = string.Empty;
        NewCampaignDescription = string.Empty;
        Status = $"Created {campaign.Name}.";
    });

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private Task SaveCampaignAsync() => TryAsync("save the campaign", async () =>
    {
        var campaign = SelectedCampaign!;
        await _store.SaveAsync(campaign);
        Status = $"Saved {campaign.Name}.";
    });

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task DeleteCampaignAsync()
    {
        var campaign = SelectedCampaign!;
        if (!_confirmation.Ask("Delete campaign", $"Delete {campaign.Name} and everything in it?"))
            return;

        await TryAsync("delete the campaign", async () =>
        {
            await _store.DeleteAsync(campaign.Id);
            Campaigns.Remove(campaign);
            SelectedCampaign = Campaigns.FirstOrDefault();
            Status = $"Deleted {campaign.Name}.";
        });
    }

    private async Task TryAsync(string action, Func<Task> work)
    {
        try
        {
            await work();
        }
        catch (Exception ex)
        {
            Status = $"Could not {action}. {ex.Message}";
        }
    }
}
