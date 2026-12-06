using Microsoft.Maui.Graphics;
using Microsoft.Maui.Storage;
using MauiApplication = Microsoft.Maui.Controls.Application;

namespace HabitManager.App.Services;

public static class AppearanceSettings
{
    private const string ThemeKey = "AppTheme";
    private const string AccentKey = "AppAccent";

    public static string[] AccentNames =>
        ["White", "Black", "Purple", "Emerald", "Amber"];

    public static string CurrentAccent
    {
        get
        {
            var accent = Preferences.Default.Get(
                AccentKey, "Purple");

            return AccentNames.Contains(accent)
                ? accent
                : "Purple";
        }
    }

    public static void Initialize(MauiApplication application)
    {
        var savedTheme = Preferences.Default.Get(
            ThemeKey, "Light");

        application.UserAppTheme = savedTheme == "Dark"
            ? AppTheme.Dark
            : AppTheme.Light;

        ApplyPalette(application);
    }

    public static void ToggleTheme(MauiApplication application)
    {
        application.UserAppTheme =
            application.RequestedTheme == AppTheme.Dark
                ? AppTheme.Light
                : AppTheme.Dark;

        Preferences.Default.Set(
            ThemeKey,
            application.UserAppTheme.ToString());

        ApplyPalette(application);
    }

    public static void SetAccent(
        MauiApplication application,
        string accent)
    {
        if (!AccentNames.Contains(accent))
        {
            return;
        }

        Preferences.Default.Set(AccentKey, accent);

        ApplyPalette(application);
    }

    private static void ApplyPalette(
        MauiApplication application)
    {
        bool dark = application.UserAppTheme == AppTheme.Dark;

        var resources = application.Resources;

        void SetColor(string key, string hex)
        {
            resources[key] = Color.FromArgb(hex);
        }

        // Neutral theme colors

        SetColor("AppBackground",
            dark ? "#000000" : "#FFFFFF");

        SetColor("AppSurface",
            dark ? "#181818" : "#F7F7F7");
        
        SetColor("AppSurfaceHover",
            dark ? "#242424" : "#EEEEEE");

        SetColor("AppText",
            dark ? "#FFFFFF" : "#171717");

        SetColor("AppMuted",
            dark ? "#B5B5B5" : "#666666");

        SetColor("AppBorder",
            dark ? "#383838" : "#DDDDDD");

        SetColor("AppSuccess",
            dark ? "#4ADE80" : "#15803D");

        SetColor("AppDanger",
            dark ? "#F87171" : "#DC2626");
        
        SetColor("AppWarning",
            dark ? "#FBBF24" : "#D97706");
        
        SetColor("AppInfo",
            dark ? "#60A5FA" : "#2563EB");

        resources["AppBorderBrush"] =
            new SolidColorBrush(
                Color.FromArgb(
                    dark ? "#383838" : "#DDDDDD"));
        
        resources["AppMutedBrush"] = new SolidColorBrush(
            Color.FromArgb(dark ? "#B5B5B5" : "#666666"));

        // Accent colors

        AccentPalette GetPalette(string accent) =>
            (accent, dark) switch
        {
            ("White", false) => new AccentPalette(
                "#FFFFFF", "#000000", "#333333",
                "#DDDDDD", "#EEEEEE", "#DDDDDD"),

            ("White", true) => new AccentPalette(
                "#FFFFFF", "#000000", "#FFFFFF",
                "#FFFFFF", "#EEEEEE", "#DDDDDD"),

            ("Black", false) => new AccentPalette(
                "#000000", "#FFFFFF", "#171717",
                "#000000", "#242424", "#383838"),

            ("Black", true) => new AccentPalette(
                "#000000", "#FFFFFF", "#DDDDDD",
                "#383838", "#242424", "#383838"),

            ("Emerald", false) => new AccentPalette(
                "#006B46", "#FFFFFF", "#006B46",
                "#006B46", "#005C3C", "#004D32"),

            ("Emerald", true) => new AccentPalette(
                "#007D55", "#FFFFFF", "#6EE7B7",
                "#007D55", "#006B49", "#005C3E"),

            ("Amber", false) => new AccentPalette(
                "#F59E0B", "#000000", "#92400E",
                "#F59E0B", "#E59008", "#D97706"),

            ("Amber", true) => new AccentPalette(
                "#FBBF24", "#000000", "#FBBF24",
                "#FBBF24", "#F0B419", "#E5A810"),

            (_, true) => new AccentPalette(
                "#AB99EA", "#000000", "#AB99EA",
                "#AB99EA", "#9581D1", "#806BBE"),

            _ => new AccentPalette(
                "#5125D0", "#FFFFFF", "#5125D0",
                "#5125D0", "#4323B0", "#351B8C")
        };
        
        var palette = GetPalette(CurrentAccent);

        foreach (var accent in AccentNames)
        {
            var swatch = GetPalette(accent);

            SetColor(
                $"AppSwatch{accent}",
                swatch.Background);

            SetColor(
                $"AppSwatch{accent}Text",
                swatch.Text);
        }

        SetColor("AppAccent", palette.Background);
        SetColor("AppAccentText", palette.Text);
        SetColor("AppAccentForeground", palette.Foreground);
        SetColor("AppAccentBorder", palette.Border);
        SetColor("AppAccentHover", palette.Hover);
        SetColor("AppAccentPressed", palette.Pressed);
        
        resources["AppAccentForegroundBrush"] =
            new SolidColorBrush(Color.FromArgb(palette.Foreground));
        
        resources["AppAccentTextBrush"] =
            new SolidColorBrush(Color.FromArgb(palette.Text));

        resources["AppAccentBorderBrush"] =
            new SolidColorBrush(Color.FromArgb(palette.Border));
    }

    private sealed record AccentPalette(
        string Background,
        string Text,
        string Foreground,
        string Border,
        string Hover,
        string Pressed);
}