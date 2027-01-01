using CommunityToolkit.Mvvm.ComponentModel;
using Newtonsoft.Json;

namespace DMHelper.Core.Models;

public partial class Combatant : ObservableObject
{
    private const int DeathSaves = 3;

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private int _initiative;

    [ObservableProperty]
    private int _initiativeBonus;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDown), nameof(IsOut), nameof(State))]
    private int _hitPoints;

    [ObservableProperty]
    private int _maxHitPoints;

    [ObservableProperty]
    private string _conditions = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOut), nameof(State))]
    private bool _isPlayer;

    [ObservableProperty]
    private bool _isCurrentTurn;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(State))]
    private int _deathSuccesses;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOut), nameof(State))]
    private int _deathFailures;

    [JsonIgnore]
    public bool IsDown => HitPoints <= 0;

    /// <summary>A monster with no hit points or a dead player, who gets no more turns.</summary>
    [JsonIgnore]
    public bool IsOut => IsDown && (!IsPlayer || DeathFailures >= DeathSaves);

    /// <summary>A downed player who is neither stable nor dead.</summary>
    [JsonIgnore]
    public bool IsDying => IsDown && IsPlayer && DeathFailures < DeathSaves && DeathSuccesses < DeathSaves;

    [JsonIgnore]
    public string State
    {
        get
        {
            if (!IsDown) return string.Empty;
            if (!IsPlayer) return "Down";
            if (DeathFailures >= DeathSaves) return "Dead";
            if (DeathSuccesses >= DeathSaves) return "Stable";
            return $"Dying: {DeathSuccesses} saved, {DeathFailures} failed";
        }
    }

    public void Damage(int amount)
    {
        amount = Math.Max(0, amount);
        if (amount == 0)
            return;

        if (IsDown)
        {
            // Somebody who was stable is dying again.
            if (DeathSuccesses >= DeathSaves)
                DeathSuccesses = 0;
            DeathFailures = amount >= MaxHitPoints ? DeathSaves : Math.Min(DeathSaves, DeathFailures + 1);
            return;
        }

        var left = HitPoints - amount;
        HitPoints = Math.Max(0, left);
        // Damage that goes this far past zero kills at once.
        if (-left >= MaxHitPoints)
            DeathFailures = DeathSaves;
    }

    public void Heal(int amount)
    {
        if (amount <= 0)
            return;

        HitPoints = Math.Min(MaxHitPoints, HitPoints + amount);
        ClearDeathSaves();
    }

    /// <summary>Counts a death saving throw, and says what happened.</summary>
    public string SaveAgainstDeath(int roll)
    {
        if (!IsDying)
            throw new InvalidOperationException("Only a dying player makes death saving throws.");

        if (roll == 20)
        {
            HitPoints = 1;
            ClearDeathSaves();
            return $"{Name} rolled 20 and is back with 1 hit point.";
        }

        if (roll >= 10)
            DeathSuccesses++;
        else
            DeathFailures = Math.Min(DeathSaves, DeathFailures + (roll == 1 ? 2 : 1));

        if (DeathFailures >= DeathSaves)
            return $"{Name} rolled {roll} and died.";
        if (DeathSuccesses >= DeathSaves)
            return $"{Name} rolled {roll} and is stable.";
        return $"{Name} rolled {roll}: {DeathSuccesses} saved, {DeathFailures} failed.";
    }

    private void ClearDeathSaves()
    {
        DeathSuccesses = 0;
        DeathFailures = 0;
    }
}
