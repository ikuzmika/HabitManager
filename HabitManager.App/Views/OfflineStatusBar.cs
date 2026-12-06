using HabitManager.App.Services;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;

namespace HabitManager.App.Views;

public static class OfflineStatusBar
{
    public static void Attach(
        ContentPage page,
        HabitService service,
        Action? refresh = null)
    {
        var original = page.Content
            ?? throw new InvalidOperationException(
                "The page has no content.");

        page.Content = null;

        // Status indicator

        var dot = new Border
        {
            WidthRequest = 8,
            HeightRequest = 8,
            StrokeThickness = 0,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(4)
            }
        };

        // Main status text

        var info = new Label
        {
            FontSize = 12,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalOptions = LayoutOptions.Center,
            LineBreakMode = LineBreakMode.WordWrap
        };

        info.SetDynamicResource(
            Label.TextColorProperty,
            "AppMuted");

        // Additional information

        var hint = new Label
        {
            FontSize = 11,
            HorizontalTextAlignment = TextAlignment.Center,
            HorizontalOptions = LayoutOptions.Center,
            LineBreakMode = LineBreakMode.WordWrap,
            IsVisible = false
        };

        hint.SetDynamicResource(
            Label.TextColorProperty,
            "AppMuted");

        // Status row

        var statusRow = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 8,
            HorizontalOptions = LayoutOptions.Center
        };

        statusRow.Add(dot, 0, 0);
        statusRow.Add(info, 1, 0);

        // Status content

        var statusContent = new VerticalStackLayout
        {
            Padding = new Thickness(16, 12),
            Spacing = 4,
            Children =
            {
                statusRow,
                hint
            }
        };

        // Separator

        var separator = new BoxView
        {
            HeightRequest = 1
        };

        separator.SetDynamicResource(
            BoxView.ColorProperty,
            "AppBorder");

        separator.SetDynamicResource(
            VisualElement.BackgroundColorProperty,
            "AppBorder");

        // Complete status bar

        var bar = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto)
            }
        };

        bar.SetDynamicResource(
            VisualElement.BackgroundColorProperty,
            "AppBackground");

        bar.Add(separator, 0, 0);
        bar.Add(statusContent, 0, 1);

        // Prevent long messages from overflowing

        bar.SizeChanged += (_, _) =>
        {
            if (bar.Width <= 48)
            {
                return;
            }

            info.MaximumWidthRequest = bar.Width - 48;
            hint.MaximumWidthRequest = bar.Width - 32;
        };

        // Page layout

        var root = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto)
            }
        };

        root.Add(original, 0, 0);
        root.Add(bar, 0, 1);

        page.Content = root;

        // Render synchronization status

        void RenderStatus()
        {
            string status = service.StatusText;

            string message = status;
            string additional = string.Empty;
            string colorResource = "AppMuted";

            if (service.RequiresSignIn)
            {
                message = "Sign in again to synchronize.";
                additional = "Local changes are saved.";
                colorResource = "AppDanger";
            }
            else if (service.BlockedHabitId.HasValue)
            {
                additional = "Tap to review recovery options.";
                colorResource = "AppDanger";
            }
            else if (status.StartsWith(
                         "Server unavailable",
                         StringComparison.OrdinalIgnoreCase))
            {
                additional = "Local changes are saved.";
                colorResource = "AppWarning";
            }
            else if (service.IsSynchronizing)
            {
                message = "Synchronizing...";
                colorResource = "AppInfo";
            }
            else if (status.StartsWith(
                         "Up to date",
                         StringComparison.OrdinalIgnoreCase) ||
                     status == "Server version restored.")
            {
                colorResource = "AppSuccess";
            }
            else if (status.StartsWith(
                         "Saved on this device",
                         StringComparison.OrdinalIgnoreCase))
            {
                colorResource = "AppInfo";
            }
            else if (status.StartsWith(
                         "Synchronization failed",
                         StringComparison.OrdinalIgnoreCase))
            {
                colorResource = "AppDanger";
            }
            else if (string.IsNullOrWhiteSpace(status))
            {
                message = "Checking connection...";
            }

            info.Text = message;

            hint.Text = additional;
            hint.IsVisible =
                !string.IsNullOrWhiteSpace(additional);

            dot.SetDynamicResource(
                VisualElement.BackgroundColorProperty,
                colorResource);
        }

        // Refresh data only when the service changes

        void Render()
        {
            RenderStatus();
            refresh?.Invoke();
        }

        // Existing synchronization recovery

        bool isResolving = false;

        var recoveryTap = new TapGestureRecognizer();

        recoveryTap.Tapped += async (_, _) =>
        {
            if (isResolving ||
                service.BlockedHabitId is not Guid id)
            {
                return;
            }

            isResolving = true;

            try
            {
                var name = service.Habits
                    .FirstOrDefault(h => h.Id == id)?.Name
                    ?? id.ToString();

                bool confirmed = await page.DisplayAlertAsync(
                    "Use server version?",
                    $"Discard unsent changes for '{name}' on this device?",
                    "Discard",
                    "Cancel");

                if (!confirmed)
                {
                    return;
                }

                await service.UseServerVersionAsync(id);
            }
            catch (Exception exception)
            {
                await page.DisplayAlertAsync(
                    "Synchronization",
                    exception.Message,
                    "OK");
            }
            finally
            {
                isResolving = false;
            }
        };

        statusContent.GestureRecognizers.Add(recoveryTap);

        // Page lifecycle

        page.Appearing += (_, _) =>
        {
            service.Changed -= Render;
            service.Changed += Render;

            service.SyncActivityChanged -= RenderStatus;
            service.SyncActivityChanged += RenderStatus;

            Render();
        };

        page.Disappearing += (_, _) =>
        {
            service.Changed -= Render;
            service.SyncActivityChanged -= RenderStatus;
        };

        RenderStatus();
    }
}