using Microsoft.Extensions.DependencyInjection;
using HabitManager.App.Services;

namespace HabitManager.App;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();

        string savedTheme = Preferences.Default.Get(
            "AppTheme",
            "System");

        UserAppTheme = savedTheme switch
        {
            "Dark" => AppTheme.Dark,
            "Light" => AppTheme.Light,
            _ => AppTheme.Unspecified
        };
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new LoginPage());
    }

    private static readonly HttpClient ApiHttpClient = new()
    {
        BaseAddress = new Uri("https://localhost:7248/"),
        Timeout = TimeSpan.FromSeconds(15)
    };

    public static HabitApiClient ApiClient { get; } = new(ApiHttpClient);

    public static HabitService HabitService { get; } = new(ApiClient);
}