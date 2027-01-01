using DMHelper.Core.Models;
using DMHelper.Core.Services;
using DMHelper.Core.ViewModels;

namespace DMHelper.Core.Tests;

public sealed class CampaignTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dmhelper-" + Guid.NewGuid().ToString("N"));
    private readonly JsonCampaignStore _store;

    public CampaignTests() => _store = new JsonCampaignStore(_folder);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private sealed class Answer(bool yes) : IConfirmation
    {
        public bool Ask(string title, string question) => yes;
    }

    private async Task<CampaignViewModel> CreateAsync(string name, bool confirm = true)
    {
        var viewModel = new CampaignViewModel(_store, new Answer(confirm)) { NewCampaignName = name };
        await viewModel.CreateCampaignCommand.ExecuteAsync(null);
        return viewModel;
    }

    [Fact]
    public async Task Saves_and_loads_everything_in_a_campaign()
    {
        var campaign = new Campaign { Name = "Lost Mine", Description = "Phandalin" };
        campaign.Npcs.Add(new Npc { Name = "Sildar", Level = 5 });
        campaign.Sessions.Add(new Session { SessionNumber = 1, Title = "Ambush" });
        await _store.SaveAsync(campaign);

        var loaded = Assert.Single(await _store.GetAllAsync());
        Assert.Equal(campaign.Id, loaded.Id);
        Assert.Equal("Lost Mine", loaded.Name);
        Assert.Equal("Sildar", Assert.Single(loaded.Npcs).Name);
        Assert.Equal("Ambush", Assert.Single(loaded.Sessions).Title);
    }

    [Fact]
    public async Task Edits_keep_the_same_file()
    {
        var viewModel = await CreateAsync("First");
        viewModel.SelectedCampaign!.Name = "Second";
        await viewModel.SaveCampaignCommand.ExecuteAsync(null);
        Assert.Equal("Second", Assert.Single(await _store.GetAllAsync()).Name);
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    public async Task Deletes_only_after_a_yes(bool confirm, int left)
    {
        var viewModel = await CreateAsync("Doomed", confirm);
        await viewModel.DeleteCampaignCommand.ExecuteAsync(null);
        Assert.Equal(left, (await _store.GetAllAsync()).Count);
        Assert.Equal(left, viewModel.Campaigns.Count);
    }

    [Fact]
    public async Task Shows_a_message_when_a_file_is_damaged()
    {
        Directory.CreateDirectory(_folder);
        await File.WriteAllTextAsync(Path.Combine(_folder, "bad.json"), "{ nope");
        var viewModel = new CampaignViewModel(_store, new Answer(true));
        await viewModel.LoadCommand.ExecuteAsync(null);
        Assert.StartsWith("Could not load your campaigns.", viewModel.Status);
    }

    [Theory]
    [InlineData("../escape")]
    [InlineData("")]
    public async Task Rejects_ids_that_are_not_file_names(string id) =>
        await Assert.ThrowsAsync<ArgumentException>(() => _store.DeleteAsync(id));
}
