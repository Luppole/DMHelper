using CommunityToolkit.Mvvm.ComponentModel;

namespace DMHelper.Core.Models;

public partial class Combatant : ObservableObject
{
    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private int _initiative;

    [ObservableProperty]
    private int _initiativeBonus;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDown))]
    private int _hitPoints;

    [ObservableProperty]
    private int _maxHitPoints;

    [ObservableProperty]
    private string _conditions = string.Empty;

    [ObservableProperty]
    private bool _isPlayer;

    [ObservableProperty]
    private bool _isCurrentTurn;

    public bool IsDown => HitPoints <= 0;

    public void Damage(int amount) => HitPoints = Math.Max(0, HitPoints - Math.Max(0, amount));

    public void Heal(int amount) => HitPoints = Math.Min(MaxHitPoints, HitPoints + Math.Max(0, amount));
}
