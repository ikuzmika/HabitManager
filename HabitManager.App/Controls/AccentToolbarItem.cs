using HabitManager.App.Services;

namespace HabitManager.App.Controls;

public class AccentToolbarItem : ToolbarItem
{
    public AccentToolbarItem()
    {
        Text = "Accent color";

        Order = ToolbarItemOrder.Secondary;
        Priority = 1;

        Clicked += OnAccentClicked;
    }

    private async void OnAccentClicked(
        object? sender,
        EventArgs e)
    {
        var application =
            Microsoft.Maui.Controls.Application.Current;

        if (application is null)
        {
            return;
        }

        var rootPage = application.Windows
            .FirstOrDefault()?.Page;

        var page = rootPage is Shell shell
            ? shell.CurrentPage ?? rootPage
            : rootPage;

        if (page is null)
        {
            return;
        }

        string? selectedAccent =
            await page.DisplayActionSheetAsync(
                "Accent color",
                "Cancel",
                null,
                AppearanceSettings.AccentNames);

        if (selectedAccent is null)
        {
            return;
        }

        AppearanceSettings.SetAccent(
            application,
            selectedAccent);
    }
}