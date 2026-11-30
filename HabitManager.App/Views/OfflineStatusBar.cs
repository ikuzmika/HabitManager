using HabitManager.App.Services;
using Microsoft.Maui.Controls;

namespace HabitManager.App.Views;

public static class OfflineStatusBar
{
    // Call once, after InitializeComponent and after assigning BindingContext.
    public static void Attach(ContentPage page, HabitService service, Action refresh)
    {
        var original = page.Content ?? throw new InvalidOperationException("The page has no content.");
        page.Content = null;
        var info = new Label { FontSize = 13, VerticalOptions = LayoutOptions.Center };
        var resolve = new Button { Text = "Use server version", IsVisible = false };
        var login = new Button { Text = "Switch account" };
        var bar = new VerticalStackLayout { Padding = 6, Children = { info, resolve, login } };
        var grid = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) } };
        grid.Add(bar);
        grid.Add(original, 0, 1);
        page.Content = grid;
        void Render()
        {
            info.Text = service.StatusText;
            resolve.IsVisible = service.BlockedHabitId.HasValue;
            login.Text = service.RequiresSignIn ? "Sign in again" : "Switch account";
            refresh();
        }
        resolve.Clicked += async (_, _) =>
        {
            if (service.BlockedHabitId is not Guid id) return;
            var name = service.Habits.FirstOrDefault(h => h.Id == id)?.Name ?? id.ToString();
            if (!await page.DisplayAlertAsync("Use server version?",
                $"Discard unsent changes for '{name}' on this device?", "Discard", "Cancel")) return;
            try { await service.UseServerVersionAsync(id); }
            catch (Exception ex) { await page.DisplayAlertAsync("Synchronization", ex.Message, "OK"); }
        };
        login.Clicked += async (_, _) =>
        {
            if (!await page.DisplayAlertAsync("Leave this account?",
                "Pending changes stay on this device for this account.", "Continue", "Cancel")) return;
            if (page.Window is not { } window) return;
            App.ApiClient.ForgetOfflineSession();
            service.ClearSessionView();
            window.Page = App.NewSignedOutRoot();
        };
        page.Appearing += (_, _) => { service.Changed -= Render; service.Changed += Render; Render(); };
        page.Disappearing += (_, _) => service.Changed -= Render;
    }
}
