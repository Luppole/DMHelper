using DMHelper.Core.Models;

namespace DMHelper.Core.Services;

public interface ICombatStore
{
    /// <summary>The fight from last time, or null when there is none.</summary>
    CombatState? Load();

    void Save(CombatState state);
}
