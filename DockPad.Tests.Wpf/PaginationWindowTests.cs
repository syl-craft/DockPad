using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using DockPad.Models;
using DockPad.Services;
using DockPad.Services.Localization;
using DockPad.Services.Usage;

namespace DockPad.Tests;

public class PaginationWindowTests
{
    public static IEnumerable<object[]> Cases()
    {
        foreach (var pages in new[] { 3, 9, 15 })
        foreach (var pill in new[] { false, true })
        foreach (var placement in new[] { UsagePlacement.Right, UsagePlacement.Bottom })
        foreach (var scale in new[] { 1d, 1.25 })
            yield return [pages, pill, placement, scale];
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public Task Pagination_ExploiteLePied_SansBarreEtAjoutToujoursVisible(int count, bool pill, UsagePlacement placement, double scale)
        => WpfTestHost.Run(() =>
    {
        Loc.SetCulture(Loc.Parse("fr"));
        var oldDiscovery = AppSettingsService.Current.Discovery;
        var oldPages = PageConfigService.Load();
        var oldTiles = ShortcutService.Load();
        var oldConfig = UsageConfigService.Load();
        var icon = IconStoreService.StoreDefaultFolderIcon();
        PageConfigService.Save(Enumerable.Range(0, count).Select(i => new PageConfig { Index = i, IconProfilePath = icon }).ToList());
        ShortcutService.Save([]);
        AppSettingsService.Update(s => s.Discovery = new DiscoveryProgress { Collapsed = true, Dismissed = !pill });
        var config = new UsageConfig { Enabled = true, Placement = placement };
        UsageConfigService.Save(config);
        var model = new UsageViewModel(new UsageService([]), () => config);
        var window = new QuickAccessWindow(model, new FakeSystemLoadMonitor())
            { Left = -10000, Top = -10000, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual };
        window.SourceInitialized += (_, _) => VisualTreeHelper.SetRootDpi(window, new DpiScale(scale, scale));
        void Settle() { window.UpdateLayout(); WpfTestHost.Flush(); window.UpdateLayout(); }
        try
        {
            window.Show(); Settle();
            var footer = (FrameworkElement)window.FindName("FooterLayout");
            var layout = (FrameworkElement)window.FindName("PaginationLayout");
            var scroll = (ScrollViewer)window.FindName("PaginationHost");
            var pages = (StackPanel)window.FindName("PaginationBar");
            var add = (Button)window.FindName("AddPageButton");
            var version = (FrameworkElement)window.FindName("TxtVersion");
            var hotkey = (FrameworkElement)window.FindName("HotkeyBadge");
            var badge = (FrameworkElement)window.FindName("DiscoveryPill");
            Rect Bounds(FrameworkElement element) => new(element.TranslatePoint(new Point(), footer), element.RenderSize);
            // Les transformations WPF peuvent produire 484,00000000000006 pour une limite à 484.
            bool FullyVisible(FrameworkElement element)
            {
                var viewport = Bounds(scroll); viewport.Inflate(.001, .001);
                return viewport.Contains(Bounds(element));
            }
            var available = (pill ? Bounds(badge).Left : Bounds(hotkey).Left) - Bounds(version).Right;
            Assert.Equal(scale, VisualTreeHelper.GetDpi((FrameworkElement)window.Content).DpiScaleX);
            Assert.Equal(count, pages.Children.Count);
            Assert.All(pages.Children.OfType<Button>(), b => Assert.IsType<Image>(b.Content));
            Assert.Equal(pill ? Visibility.Visible : Visibility.Collapsed, badge.Visibility);
            Assert.Equal(Visibility.Collapsed, scroll.ComputedHorizontalScrollBarVisibility);
            Assert.Equal(Visibility.Collapsed, scroll.ComputedVerticalScrollBarVisibility);
            Assert.All(Descendants(scroll).OfType<ScrollBar>(), b => Assert.False(b.IsVisible));
            Assert.True(Bounds(layout).Left >= Bounds(version).Right);
            Assert.True(Bounds(layout).Right <= (pill ? Bounds(badge).Left : Bounds(hotkey).Left));
            Assert.True(Bounds(layout).Contains(Bounds(add)), $"Ajout rogné : {Bounds(add)} dans {Bounds(layout)}");
            Assert.Equal(30, add.ActualWidth);
            Assert.Equal(30, add.ActualHeight);
            if (count * 36 + 36 <= available - 16)
            {
                Assert.InRange(scroll.ScrollableWidth, 0, 1 / scale);
                Assert.All(pages.Children.OfType<Button>(), b =>
                    Assert.True(FullyVisible(b), $"Page rognée : {Bounds(b)} dans {Bounds(scroll)}"));
            }
            else
            {
                Assert.True(scroll.ScrollableWidth > 0);
                scroll.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, -120)
                    { RoutedEvent = Mouse.PreviewMouseWheelEvent });
                Settle();
                Assert.True(scroll.HorizontalOffset > 0);
                var last = pages.Children.OfType<Button>().Last();
                Assert.True(last.Focus()); Settle();
                Assert.True(FullyVisible(last), $"Dernière page : {Bounds(last)} dans {Bounds(scroll)}, offset={scroll.HorizontalOffset}, max={scroll.ScrollableWidth}");
            }
            // Une sélection par les flèches reconstruit les boutons : la page choisie se remet dans le viewport.
            window.ShortcutPage.Set(count - 1, PageChangeOrigin.DockPad); Settle();
            Assert.True(FullyVisible(pages.Children.OfType<Button>().Last()));
            // Le masquage définitif rend immédiatement la largeur de la pastille.
            if (pill)
            {
                var before = scroll.ViewportWidth;
                DiscoveryService.SetDisplay(true, true); Settle();
                Assert.True(scroll.ViewportWidth >= before);
                Assert.InRange(scroll.ScrollableWidth, 0, 1 / scale);
            }
            add.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Equal(count + 1, pages.Children.Count);
            Assert.Equal(count, window.ShortcutPage.Page);
            Assert.True(FullyVisible(pages.Children.OfType<Button>().Last()));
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
            PageConfigService.Save(oldPages); ShortcutService.Save(oldTiles);
            UsageConfigService.Save(oldConfig);
            AppSettingsService.Update(s => s.Discovery = oldDiscovery);
        }
    });

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var deeper in Descendants(child)) yield return deeper;
        }
    }
}
