using HabitManager.App.Services;

namespace HabitManager.App.Controls;

public class ThemeToolbarItem : ToolbarItem
{
    public ThemeToolbarItem()
    {
        Order = ToolbarItemOrder.Primary;
        Priority = 0;

        this.SetAppTheme<ImageSource>(
            IconImageSourceProperty,
            ImageSource.FromFile("bulb_on.png"),
            ImageSource.FromFile("bulb_off.png"));

        Clicked += OnThemeClicked;
    }

    private void OnThemeClicked(object? sender, EventArgs e)
    {
        var application =
            Microsoft.Maui.Controls.Application.Current;

        if (application is null)
        {
            return;
        }

        AppearanceSettings.ToggleTheme(application);
    }
}