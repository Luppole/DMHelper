using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Newtonsoft.Json;

namespace DMHelper.Core.Models;

public partial class Campaign : ObservableObject
{
    [JsonProperty("id")]
    public string Id { get; set; } = string.Empty;

    [ObservableProperty]
    [property: JsonProperty("name")]
    private string _name = string.Empty;

    [ObservableProperty]
    [property: JsonProperty("description")]
    private string _description = string.Empty;

    [JsonProperty("sessions")]
    public ObservableCollection<Session> Sessions { get; set; } = new();

    [JsonProperty("npcs")]
    public ObservableCollection<Npc> Npcs { get; set; } = new();

    [JsonProperty("locations")]
    public ObservableCollection<Location> Locations { get; set; } = new();

    [JsonProperty("players")]
    public ObservableCollection<Player> Players { get; set; } = new();
}

public class Session
{
    [JsonProperty("sessionNumber")]
    public int SessionNumber { get; set; }

    [JsonProperty("title")]
    public string Title { get; set; } = string.Empty;

    [JsonProperty("sessionDate")]
    public DateTime SessionDate { get; set; } = DateTime.Today;

    [JsonProperty("notes")]
    public string Notes { get; set; } = string.Empty;
}

public class Npc
{
    [JsonProperty("name")]
    public string Name { get; set; } = string.Empty;

    [JsonProperty("race")]
    public string Race { get; set; } = string.Empty;

    [JsonProperty("class")]
    public string Class { get; set; } = string.Empty;

    [JsonProperty("level")]
    public int Level { get; set; } = 1;

    [JsonProperty("personality")]
    public string Personality { get; set; } = string.Empty;

    [JsonProperty("background")]
    public string Background { get; set; } = string.Empty;
}

public class Location
{
    [JsonProperty("name")]
    public string Name { get; set; } = string.Empty;

    [JsonProperty("type")]
    public string Type { get; set; } = string.Empty;

    [JsonProperty("description")]
    public string Description { get; set; } = string.Empty;
}

public class Player
{
    [JsonProperty("name")]
    public string Name { get; set; } = string.Empty;

    [JsonProperty("characterName")]
    public string CharacterName { get; set; } = string.Empty;

    [JsonProperty("race")]
    public string Race { get; set; } = string.Empty;

    [JsonProperty("class")]
    public string Class { get; set; } = string.Empty;

    [JsonProperty("level")]
    public int Level { get; set; } = 1;

    [JsonProperty("maxHitPoints")]
    public int MaxHitPoints { get; set; } = 10;

    [JsonProperty("initiativeBonus")]
    public int InitiativeBonus { get; set; }

    /// <summary>The name of the character, or of the player when the character has none yet.</summary>
    [JsonIgnore]
    public string DisplayName => (string.IsNullOrWhiteSpace(CharacterName) ? Name : CharacterName).Trim();
}
