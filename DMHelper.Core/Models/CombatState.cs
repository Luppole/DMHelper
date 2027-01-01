using Newtonsoft.Json;

namespace DMHelper.Core.Models;

/// <summary>A whole fight, as it is saved and as undo brings it back.</summary>
public class CombatState
{
    [JsonProperty("round")]
    public int Round { get; set; }

    [JsonProperty("combatants")]
    public List<Combatant> Combatants { get; set; } = new();
}
