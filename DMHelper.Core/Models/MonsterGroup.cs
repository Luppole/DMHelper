using CommunityToolkit.Mvvm.ComponentModel;

namespace DMHelper.Core.Models;

/// <summary>One or more identical monsters in an encounter.</summary>
public partial class MonsterGroup : ObservableObject
{
    [ObservableProperty]
    private string _name = "Monster";

    /// <summary>Challenge rating as written in a stat block, such as "1/4" or "5".</summary>
    [ObservableProperty]
    private string _challengeRating = "1";

    [ObservableProperty]
    private int _count = 1;

    [ObservableProperty]
    private int _hitPoints = 10;
}
