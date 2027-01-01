using DMHelper.Core.Models;

namespace DMHelper.Core.Services;

public interface ICampaignStore
{
    Task<IReadOnlyList<Campaign>> GetAllAsync();

    /// <summary>Saves a campaign, and gives it an id if it does not have one yet.</summary>
    Task SaveAsync(Campaign campaign);

    Task DeleteAsync(string id);
}
