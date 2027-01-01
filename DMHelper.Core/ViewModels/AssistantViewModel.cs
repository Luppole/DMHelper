using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMHelper.Core.Services;

namespace DMHelper.Core.ViewModels;

public partial class AssistantViewModel : ObservableObject
{
    private const int MaxHistory = 50;

    private readonly DiceRoller _dice;
    private readonly NameGenerator _names;

    public ObservableCollection<string> Rolls { get; } = new();

    public ObservableCollection<string> Names { get; } = new();

    [ObservableProperty]
    private string _expression = "1d20";

    [ObservableProperty]
    private string _error = string.Empty;

    public AssistantViewModel(DiceRoller dice, NameGenerator names)
    {
        _dice = dice;
        _names = names;
    }

    [RelayCommand]
    private void Roll(string? expression)
    {
        try
        {
            Remember(Rolls, _dice.Roll(expression ?? Expression).ToString());
            Error = string.Empty;
        }
        catch (FormatException ex)
        {
            Error = ex.Message;
        }
    }

    [RelayCommand]
    private void GenerateName(NameKind kind) => Remember(Names, _names.Generate(kind));

    private static void Remember(ObservableCollection<string> history, string entry)
    {
        history.Insert(0, entry);
        if (history.Count > MaxHistory)
            history.RemoveAt(MaxHistory);
    }
}
