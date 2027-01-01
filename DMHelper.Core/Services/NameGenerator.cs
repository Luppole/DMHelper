namespace DMHelper.Core.Services;

public enum NameKind { Character, Place, Tavern }

public class NameGenerator
{
    private static readonly string[] FirstStart = { "Al", "Bran", "Cor", "Dae", "El", "Fen", "Gar", "Hal", "Is", "Kel", "Lor", "Mir", "Ner", "Or", "Per", "Ros", "Syl", "Thal", "Vor", "Wyn" };
    private static readonly string[] FirstEnd = { "a", "ain", "dor", "en", "eth", "ia", "ic", "in", "ira", "is", "mar", "na", "or", "ric", "ta", "wen", "wyn" };
    private static readonly string[] LastStart = { "Ash", "Black", "Bright", "Dusk", "Ember", "Frost", "Iron", "Moon", "Oak", "Raven", "Stone", "Storm", "Thorn", "Wolf" };
    private static readonly string[] LastEnd = { "bane", "brook", "field", "hand", "heart", "mantle", "shield", "song", "vale", "walker", "ward" };
    private static readonly string[] PlaceEnd = { "bridge", "bury", "fall", "ford", "gate", "haven", "hollow", "keep", "moor", "port", "reach", "watch" };
    private static readonly string[] TavernAdjective = { "Broken", "Crooked", "Dancing", "Drunken", "Gilded", "Hungry", "Laughing", "Prancing", "Rusty", "Silver", "Sleeping", "Wandering" };
    private static readonly string[] TavernNoun = { "Anchor", "Badger", "Cauldron", "Dragon", "Flagon", "Goblin", "Griffin", "Lantern", "Mimic", "Owlbear", "Stag", "Wizard" };

    private readonly Random _random;

    public NameGenerator(Random? random = null)
    {
        _random = random ?? Random.Shared;
    }

    public string Generate(NameKind kind) => kind switch
    {
        NameKind.Character => $"{Pick(FirstStart)}{Pick(FirstEnd)} {Pick(LastStart)}{Pick(LastEnd)}",
        NameKind.Place => Pick(LastStart) + Pick(PlaceEnd),
        NameKind.Tavern => $"The {Pick(TavernAdjective)} {Pick(TavernNoun)}",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private string Pick(string[] options) => options[_random.Next(options.Length)];
}
