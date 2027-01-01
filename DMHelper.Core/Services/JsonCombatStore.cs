using DMHelper.Core.Models;
using Newtonsoft.Json;

namespace DMHelper.Core.Services;

/// <summary>Keeps the current fight in one JSON file.</summary>
public class JsonCombatStore : ICombatStore
{
    private readonly string _path;

    public JsonCombatStore(string path)
    {
        _path = path;
    }

    public CombatState? Load()
    {
        if (!File.Exists(_path))
            return null;

        try
        {
            return JsonConvert.DeserializeObject<CombatState>(File.ReadAllText(_path));
        }
        catch (JsonException ex)
        {
            // The next save would replace the file, so keep what is in it.
            var copy = _path + ".broken";
            File.Move(_path, copy, overwrite: true);
            throw new InvalidDataException($"The file is not valid JSON. It is now called {Path.GetFileName(copy)}.", ex);
        }
    }

    public void Save(CombatState state)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);

        // Write to a second file first, so that a crash cannot leave half a fight.
        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonConvert.SerializeObject(state, Formatting.Indented));
        File.Move(temporary, _path, overwrite: true);
    }
}
