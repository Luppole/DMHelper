using System.IO;
using System.Windows;
using DMHelper.App.Services;
using DMHelper.Core.Services;
using DMHelper.Core.ViewModels;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DMHelper.App;

public partial class App : Application
{
    private static readonly string DataFolder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DMHelper");

    private ServiceProvider? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(args.Exception.Message, "DM Helper", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        try
        {
            _services = ConfigureServices();
            var viewModel = _services.GetRequiredService<MainWindowViewModel>();
            new MainWindow { DataContext = viewModel }.Show();
            viewModel.Combat.Load();
            viewModel.Campaign.LoadCommand.Execute(null);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"DM Helper could not start. {ex.Message}", "DM Helper", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }

    private static ServiceProvider ConfigureServices()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton(CreateStore(configuration));
        services.AddSingleton<ICombatStore>(new JsonCombatStore(Path.Combine(DataFolder, "combat.json")));
        services.AddSingleton<IConfirmation, MessageBoxConfirmation>();
        services.AddSingleton(_ => new DiceRoller());
        services.AddSingleton(_ => new NameGenerator());
        services.AddSingleton<CampaignViewModel>();
        services.AddSingleton<CombatTrackerViewModel>();
        services.AddSingleton<EncounterViewModel>();
        services.AddSingleton<AssistantViewModel>();
        services.AddSingleton<MainWindowViewModel>();
        return services.BuildServiceProvider();
    }

    private static ICampaignStore CreateStore(IConfiguration configuration)
    {
        if (string.Equals(configuration["Storage"], "Firebase", StringComparison.OrdinalIgnoreCase))
        {
            var url = configuration["Firebase:DatabaseUrl"]
                ?? throw new InvalidOperationException("Set Firebase:DatabaseUrl in appsettings.json.");
            return new FirebaseCampaignStore(url, configuration["Firebase:BasePath"] ?? "dmhelper");
        }

        return new JsonCampaignStore(Path.Combine(DataFolder, "Campaigns"));
    }
}
