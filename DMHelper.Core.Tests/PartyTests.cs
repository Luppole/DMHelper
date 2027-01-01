using DMHelper.Core.Models;
using DMHelper.Core.Services;
using DMHelper.Core.ViewModels;

namespace DMHelper.Core.Tests;

public class PartyTests
{
    private sealed class NoStore : ICampaignStore, IConfirmation
    {
        public Task<IReadOnlyList<Campaign>> GetAllAsync() => Task.FromResult<IReadOnlyList<Campaign>>(Array.Empty<Campaign>());
        public Task SaveAsync(Campaign campaign) => Task.CompletedTask;
        public Task DeleteAsync(string id) => Task.CompletedTask;
        public bool Ask(string title, string question) => true;
    }

    private readonly MainWindowViewModel _main;

    public PartyTests()
    {
        var dice = new DiceRoller(new Random(1));
        var combat = new CombatTrackerViewModel(dice);
        _main = new MainWindowViewModel(
            new CampaignViewModel(new NoStore(), new NoStore()), combat, new EncounterViewModel(combat),
            new AssistantViewModel(dice, new NameGenerator()));
    }

    [Fact]
    public void The_party_goes_to_the_tracker_and_the_encounter_builder_once()
    {
        var campaign = new Campaign { Name = "Tides" };
        campaign.Players.Add(new Player { Name = "Ann", CharacterName = "Mira", Level = 4, MaxHitPoints = 31, InitiativeBonus = 3 });
        campaign.Players.Add(new Player { Name = "Bo", Level = 5 });
        campaign.Players.Add(new Player());
        _main.Campaign.SelectedCampaign = campaign;

        _main.SendPartyToCombatCommand.Execute(null);
        Assert.Same(_main.Combat, _main.CurrentView);
        Assert.Equal(new[] { ("Mira", 31, 3, true), ("Bo", 10, 0, true) },
            _main.Combat.Combatants.Select(c => (c.Name, c.MaxHitPoints, c.InitiativeBonus, c.IsPlayer)));
        Assert.Equal((2, 4), (_main.Encounter.PartySize, _main.Encounter.PartyLevel));

        _main.SendPartyToCombatCommand.Execute(null);
        Assert.Equal(2, _main.Combat.Combatants.Count);
        Assert.Contains("already", _main.Combat.Status);
    }

    [Fact]
    public void Without_players_it_says_what_to_do()
    {
        _main.SendPartyToCombatCommand.Execute(null);
        Assert.Contains("Add players", _main.Campaign.Status);
        Assert.Same(_main.Campaign, _main.CurrentView);
    }
}
