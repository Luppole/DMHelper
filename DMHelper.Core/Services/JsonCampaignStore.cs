using DMHelper.Core.Models;
using Newtonsoft.Json;

namespace DMHelper.Core.Services;

/// <summary>Keeps each campaign in its own JSON file, so that the app works offline.</summary>
public class JsonCampaignStore : ICampaignStore
{
    private readonly string _folder;

    public JsonCampaignStore(string folder)
    {
        _folder = folder;
    }

    public async Task<IReadOnlyList<Campaign>> GetAllAsync()
    {
        if (!Directory.Exists(_folder))
            return Array.Empty<Campaign>();

        var campaigns = new List<Campaign>();
        foreach (var file in Directory.EnumerateFiles(_folder, "*.json"))
        {
            var json = await File.ReadAllTextAsync(file);
            Campaign? campaign;
            try
            {
                campaign = JsonConvert.DeserializeObject<Campaign>(json);
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException($"The campaign file {file} is not valid JSON.", ex);
            }

            if (campaign is null)
                continue;

            campaign.Id = Path.GetFileNameWithoutExtension(file);
            campaigns.Add(campaign);
        }

        return campaigns.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public async Task SaveAsync(Campaign campaign)
    {
        if (string.IsNullOrEmpty(campaign.Id))
            campaign.Id = Guid.NewGuid().ToString("N");

        Directory.CreateDirectory(_folder);

        // Write to a second file first, so that a crash cannot leave a half-written campaign.
        var path = PathFor(campaign.Id);
        var temporary = path + ".tmp";
        await File.WriteAllTextAsync(temporary, JsonConvert.SerializeObject(campaign, Formatting.Indented));
        File.Move(temporary, path, overwrite: true);
    }

    public Task DeleteAsync(string id)
    {
        File.Delete(PathFor(id));
        return Task.CompletedTask;
    }

    private string PathFor(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || id != Path.GetFileName(id))
            throw new ArgumentException("The campaign id is not a valid file name.", nameof(id));

        return Path.Combine(_folder, id + ".json");
    }
}
