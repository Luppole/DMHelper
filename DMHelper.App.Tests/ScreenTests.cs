using System.IO;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using DMHelper.Core.Models;
using DMHelper.Core.Services;
using DMHelper.Core.ViewModels;

namespace DMHelper.App.Tests;

public class ScreenTests
{
    private sealed class SampleStore : ICampaignStore
    {
        public Task<IReadOnlyList<Campaign>> GetAllAsync()
        {
            var campaign = new Campaign { Name = "The Sunken Crown", Description = "A drowned kingdom is rising, and someone wants its throne." };
            campaign.Sessions.Add(new Session { SessionNumber = 1, Title = "Low tide", Notes = "The party finds the first stair." });
            campaign.Sessions.Add(new Session { SessionNumber = 2, Title = "The bell tower", Notes = "Who rang it?" });
            var second = new Campaign { Name = "Ashes of Oakfall" };
            return Task.FromResult<IReadOnlyList<Campaign>>(new[] { campaign, second });
        }

        public Task SaveAsync(Campaign campaign) => Task.CompletedTask;

        public Task DeleteAsync(string id) => Task.CompletedTask;
    }

    private sealed class AlwaysYes : IConfirmation
    {
        public bool Ask(string title, string question) => true;
    }

    /// <summary>Opens every screen, and saves a picture of each one when SCREENSHOT_DIR is set.</summary>
    [Fact]
    public void Every_screen_opens() => OnUiThread(() =>
    {
        var app = new App();
        app.InitializeComponent();

        var dice = new DiceRoller(new Random(7));
        var combat = new CombatTrackerViewModel(dice);
        var encounter = new EncounterViewModel(combat);
        var assistant = new AssistantViewModel(dice, new NameGenerator(new Random(7)));
        var campaigns = new CampaignViewModel(new SampleStore(), new AlwaysYes());
        var main = new MainWindowViewModel(campaigns, combat, encounter, assistant);

        campaigns.LoadCommand.Execute(null);
        encounter.PartyLevel = 3;
        encounter.Monsters.Add(new MonsterGroup { Name = "Goblin", ChallengeRating = "1/4", Count = 3, HitPoints = 7 });
        encounter.Monsters.Add(new MonsterGroup { Name = "Ogre", ChallengeRating = "2", HitPoints = 59 });
        encounter.SendToCombatCommand.Execute(null);
        foreach (var hero in new[] { "Mira", "Tobin" })
        {
            combat.NewName = hero;
            combat.NewHitPoints = 24;
            combat.NewIsPlayer = true;
            combat.AddCombatantCommand.Execute(null);
        }
        combat.RollInitiativeCommand.Execute(null);
        combat.StartEncounterCommand.Execute(null);
        foreach (var roll in new[] { "1d20+5", "2d6+3", "8d6" })
            assistant.RollCommand.Execute(roll);
        foreach (var kind in Enum.GetValues<NameKind>())
            assistant.GenerateNameCommand.Execute(kind);

        var window = new MainWindow { DataContext = main };
        window.Show();

        Check(window, main, campaigns, "campaigns");
        // A tab header that shows its content instead of its title would be a grid.
        Assert.Null(FindDescendant<System.Windows.Controls.Primitives.TabPanel, System.Windows.Controls.DataGrid>(window));
        Check(window, main, combat, "combat");
        Check(window, main, encounter, "encounter");
        Check(window, main, assistant, "dice-and-names");

        window.Close();
    });

    private static void Check(Window window, MainWindowViewModel main, ObservableObject screen, string name)
    {
        main.NavigateToCommand.Execute(screen);
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

        var content = (FrameworkElement)window.Content;
        Assert.True(content.ActualWidth > 0);
        Assert.NotNull(FindView(content, screen));

        if (Environment.GetEnvironmentVariable("SCREENSHOT_DIR") is not { Length: > 0 } folder)
            return;

        var image = new RenderTargetBitmap((int)content.ActualWidth * 2, (int)content.ActualHeight * 2, 192, 192, PixelFormats.Pbgra32);
        image.Render(content);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        Directory.CreateDirectory(folder);
        using var file = File.Create(Path.Combine(folder, name + ".png"));
        encoder.Save(file);
    }

    private static DependencyObject? FindView(DependencyObject parent, object viewModel)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is System.Windows.Controls.UserControl view && ReferenceEquals(view.DataContext, viewModel))
                return view;
            if (FindView(child, viewModel) is { } found)
                return found;
        }

        return null;
    }

    private static TChild? FindDescendant<TParent, TChild>(DependencyObject root, bool inside = false)
        where TParent : DependencyObject
        where TChild : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (inside && child is TChild match)
                return match;
            if (FindDescendant<TParent, TChild>(child, inside || child is TParent) is { } found)
                return found;
        }

        return null;
    }

    private static void OnUiThread(Action action)
    {
        ExceptionDispatchInfo? error = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { error = ExceptionDispatchInfo.Capture(ex); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        error?.Throw();
    }
}
