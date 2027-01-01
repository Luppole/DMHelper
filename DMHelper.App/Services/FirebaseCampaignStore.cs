using DMHelper.Core.Models;
using DMHelper.Core.Services;
using Firebase.Database;
using Firebase.Database.Query;
using Newtonsoft.Json.Linq;

namespace DMHelper.App.Services;

/// <summary>Keeps campaigns in a Firebase Realtime Database.</summary>
public class FirebaseCampaignStore : ICampaignStore
{
    private readonly FirebaseClient _client;
    private readonly string _basePath;

    public FirebaseCampaignStore(string databaseUrl, string basePath)
    {
        _client = new FirebaseClient(databaseUrl);
        _basePath = basePath;
    }

    private ChildQuery Campaigns => _client.Child(_basePath).Child("campaigns");

    public async Task<IReadOnlyList<Campaign>> GetAllAsync()
    {
        // Older versions stored a true/false marker beside the campaigns, so keep only the objects.
        var items = await Campaigns.OnceAsync<object>();
        var campaigns = new List<Campaign>();
        foreach (var item in items)
        {
            if (item.Object is not JObject json || json.ToObject<Campaign>() is not { } campaign)
                continue;
            campaign.Id = item.Key;
            campaigns.Add(campaign);
        }

        return campaigns;
    }

    public async Task SaveAsync(Campaign campaign)
    {
        if (string.IsNullOrEmpty(campaign.Id))
            campaign.Id = (await Campaigns.PostAsync(campaign)).Key;
        else
            await Campaigns.Child(campaign.Id).PutAsync(campaign);
    }

    public Task DeleteAsync(string id)
    {
        // Without an id this would address the whole collection.
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return Campaigns.Child(id).DeleteAsync();
    }
}
