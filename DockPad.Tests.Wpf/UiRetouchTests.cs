using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DockPad.Controls;
using DockPad.Models;
using DockPad.Services;
using DockPad.Services.Localization;
using DockPad.Services.Usage;

namespace DockPad.Tests;

public class UiRetouchTests
{
    [Theory]
    [InlineData(UsagePlacement.Right, 1)]
    [InlineData(UsagePlacement.Right, 1.25)]
    [InlineData(UsagePlacement.Bottom, 1)]
    [InlineData(UsagePlacement.Bottom, 1.25)]
    public Task Pastille_DansLePiedEtAlignee_SansRecouvrirLesPages(UsagePlacement placement, double scale)
        => WpfTestHost.Run(() =>
    {
        Loc.SetCulture(Loc.Parse("fr"));
        var old = AppSettingsService.Current.Discovery;
        var oldConfig = UsageConfigService.Load();
        var config = new UsageConfig { Enabled = true, Placement = placement };
        UsageConfigService.Save(config);
        AppSettingsService.Update(s => s.Discovery = new DiscoveryProgress { Collapsed = true });
        var model = new UsageViewModel(new UsageService([]), () => config);
        var window = new QuickAccessWindow(model, new FakeSystemLoadMonitor())
            { Left = -10000, Top = -10000, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual };
        window.SourceInitialized += (_, _) => VisualTreeHelper.SetRootDpi(window, new DpiScale(scale, scale));
        try
        {
            window.Show();
            window.UpdateLayout(); WpfTestHost.Flush(); window.UpdateLayout();
            var footer = (FrameworkElement)window.FindName("MainFooter");
            var pill = (FrameworkElement)window.FindName("DiscoveryPill");
            var hotkey = (FrameworkElement)window.FindName("HotkeyBadge");
            var pages = (StackPanel)window.FindName("PaginationBar");
            var grid = (FrameworkElement)window.FindName("ShortcutsGrid");
            var tileCenter = grid.TranslatePoint(new Point(grid.ActualWidth / 2, 0), footer).X;
            var paginationLayout = (FrameworkElement)window.FindName("PaginationLayout");
            var pageCenter = paginationLayout.TranslatePoint(new Point(paginationLayout.ActualWidth / 2, 0), footer).X;
            Assert.InRange(Math.Abs(tileCenter - pageCenter), 0, 1);
            // Une pagination longue doit défiler dans son espace réservé.
            for (int i = 0; i < 12; i++) pages.Children.Add(new Button { Content = i, Width = 32 });
            window.UpdateLayout();
            Rect Bounds(FrameworkElement element) => new(element.TranslatePoint(new Point(), footer), element.RenderSize);
            var p = Bounds(pill); var h = Bounds(hotkey); var pagination = Bounds(paginationLayout);
            Assert.Equal(Visibility.Visible, pill.Visibility);
            Assert.True(new Rect(footer.RenderSize).Contains(p), $"{p} dépasse {footer.RenderSize}");
            // WPF arrondit les deux hauteurs séparément ; au plus un pixel physique d'écart.
            Assert.InRange(Math.Abs(h.Top + h.Height / 2 - p.Top - p.Height / 2), 0, 1 / scale);
            Assert.True(p.Right <= h.Left);
            Assert.True(pagination.Right <= p.Left, $"{pagination} recouvre {p}");
        }
        finally
        {
            window.Hide();
            typeof(QuickAccessWindow).GetMethod("UnregisterHotkey", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(window, null);
            window.DetachFromStatics();
            typeof(App).GetProperty(nameof(App.IsExiting))!.SetValue(null, true);
            try { window.Close(); }
            finally { typeof(App).GetProperty(nameof(App.IsExiting))!.SetValue(null, false); }
            model.Stop();
            UsageConfigService.Save(oldConfig);
            AppSettingsService.Update(s => s.Discovery = old);
        }
    });

    [Theory]
    [InlineData(AppDialogType.Confirm, FaKind.Info, "PrimaryButton")]
    [InlineData(AppDialogType.DestructiveConfirm, FaKind.Warning, "DangerButton")]
    public Task Confirmation_ReserveLeDangerAuxActionsDestructives(AppDialogType type, FaKind icon, string style)
        => WpfTestHost.Run(() =>
    {
        var dialog = (Window)Activator.CreateInstance(typeof(AppDialog), BindingFlags.Instance | BindingFlags.NonPublic,
            null, ["Quitter DockPad", "Quitter DockPad ?", type, true], null)!;
        try
        {
            Assert.Equal(icon, ((FaIcon)dialog.FindName("IconText")).Kind);
            Assert.Same(dialog.FindResource(style), ((Button)dialog.FindName("BtnPrimary")).Style);
        }
        finally { dialog.Close(); }
    });

    [Fact]
    public Task ChangementDeTheme_ConserveLeTexteSurAccentEtLesExpandersLisibles() => WpfTestHost.Run(() =>
    {
        var picker = new BrowserPickerWindow("https://example.org", new BrowsersConfig { AutoOpenSeconds = 0 });
        var tile = new NewTileDialog(readClipboard: false, allowNetworkPreview: false);
        try
        {
            foreach (var dark in new[] { false, true, false })
            {
                ThemeService.Apply(dark);
                WpfTestHost.Flush();
                Assert.Equal(((SolidColorBrush)picker.FindResource("Brush.OnAccent")).Color,
                    ((SolidColorBrush)((TextBox)picker.FindName("TxtUrl")).Foreground).Color);
                var expander = new Expander();
                ((Panel)((ScrollViewer)((DockPanel)tile.Content).Children[1]).Content).Children.Add(expander);
                expander.ApplyTemplate();
                Assert.Equal(((SolidColorBrush)tile.FindResource("Brush.Text")).Color, ((SolidColorBrush)expander.Foreground).Color);
            }
        }
        finally { picker.Close(); tile.Close(); ThemeService.Apply(false); }
    });
}
