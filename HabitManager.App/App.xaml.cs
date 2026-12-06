using Microsoft.Extensions.DependencyInjection;
using HabitManager.App.Services;

namespace HabitManager.App;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();

        AppearanceSettings.Initialize(this);
    }

    public static Page NewSignedOutRoot() => new LoginPage();
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new LoginPage());
        HabitService.AttachWindow(window);
        return window;
    }

    private static readonly HttpClient ApiHttpClient = new()
    {
        BaseAddress = new Uri("https://localhost:7248/"),
        Timeout = TimeSpan.FromSeconds(15)
    };

    public static HabitApiClient ApiClient { get; } = new(ApiHttpClient);

    public static HabitService HabitService { get; } = new(ApiClient);
}