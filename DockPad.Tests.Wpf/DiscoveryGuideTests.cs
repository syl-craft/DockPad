using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using DockPad.Models;
using DockPad.Services;
using DockPad.Services.Usage;
using DockPad.Views;

namespace DockPad.Tests;

public class DiscoveryGuideTests
{
    private static void Invoke(QuickAccessWindow window, string name, params object?[] args) =>
        typeof(QuickAccessWindow).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(window, args);

    private static DiscoveryGuide Guide(QuickAccessWindow window) => ((Grid)window.Content).Children.OfType<DiscoveryGuide>().Single();
    private static void Layout(QuickAccessWindow window)
    {
        var root = (FrameworkElement)window.Content;
        for (var i = 0; i < 4; i++)
        {
            root.Measure(new Size(window.Width, double.PositiveInfinity));
            root.Arrange(new Rect(0, 0, window.Width, root.DesiredSize.Height)); root.UpdateLayout();
        }
    }

    [Fact]
    public Task Reperes_DouzeCiblesEtConsignesConfigurees() => WpfTestHost.Run(() =>
    {
        var previous = AppSettingsService.Current;
        var previousTheme = ThemeService.CurrentIsDark;
        var pages = PageConfigService.Load();
        AppSettingsService.Update(s => { s.Discovery = new DiscoveryProgress(); s.HotkeyModifiers = 6; s.HotkeyKey = 0x44; });
        var window = new QuickAccessWindow(new UsageViewModel(new UsageService([]), () => new UsageConfig { Enabled = true, Placement = UsagePlacement.Right }), new FakeSystemLoadMonitor());
        try
        {
            Layout(window);
            var panel = (DiscoveryPanel)window.FindName("DiscoveryPanel");
            Assert.Contains("Ctrl + Shift + D", panel.Explain!("O1"));
            for (var i = 1; i <= 12; i++)
            {
                Invoke(window, "ShowDiscoveryTarget", $"O{i}"); Layout(window);
                var guide = Guide(window);
                Assert.False(guide.TargetBounds.IsEmpty);
                Assert.True(guide.TargetBounds.Width > 10);
                Assert.False(guide.TargetBounds.IntersectsWith(guide.BubbleBounds), $"O{i} : bulle sur la cible");
                Assert.False(string.IsNullOrEmpty(AutomationProperties.GetName(guide.Understood)));
                Assert.False(string.IsNullOrEmpty(AutomationProperties.GetName(guide.MarkDone)));
                Assert.DoesNotContain("_Help", AutomationProperties.GetHelpText(guide));
                if (i == 3) Assert.True(((TileCell)guide.Target.DataContext).IsEmpty);
                if (i == 5) Assert.Same(window.FindName("TileLockButton"), guide.Target);
                if (i == 6) Assert.Equal(DockPad.Controls.FaKind.Plus, Assert.IsType<DockPad.Controls.FaIcon>(((Button)guide.Target).Content).Kind);
                if (i == 8) Assert.Equal("BtnFavorite", guide.Target.Name);
                guide.Understood.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Empty(((Grid)window.Content).Children.OfType<DiscoveryGuide>());
            }
            Invoke(window, "ShowDiscoveryTarget", "O3");
            ThemeService.Apply(!previousTheme); Layout(window);
            Assert.Empty(((Grid)window.Content).Children.OfType<DiscoveryGuide>());
            Invoke(window, "ShowDiscoveryTarget", "O3");
            Guide(window).MarkDone.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Contains("O3", AppSettingsService.Current.Discovery.Completed);
            var add = ((StackPanel)window.FindName("PaginationBar")).Children.OfType<Button>().Last();
            add.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Contains("O6", AppSettingsService.Current.Discovery.Completed);
        }
        finally { window.Close(); ThemeService.Apply(previousTheme); AppSettingsService.Save(previous); PageConfigService.Save(pages); }
    });

    [Fact]
    public Task Repere_ClavierResteDansLaBulle_EchapEtClicExterieurFerment() => WpfTestHost.Run(() =>
    {
        var target = new Button { Width = 60, Height = 30 };
        var closed = 0;
        var root = new Grid { Children = { target } };
        var guide = new DiscoveryGuide(target, "Demo", "Demo", () => closed++, () => { });
        root.Children.Add(guide);
        var host = new Window { Content = root, Width = 800, Height = 500, Left = -10000, Top = -10000, ShowInTaskbar = false };
        try
        {
            host.Show(); host.Activate(); WpfTestHost.Flush();
            Assert.True(guide.Understood.Focus());
            guide.Understood.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            Assert.Same(guide.MarkDone, Keyboard.FocusedElement);
            guide.MarkDone.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            Assert.Same(guide.Understood, Keyboard.FocusedElement);
            guide.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(host)!, 0, Key.Escape) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
            Assert.Equal(1, closed);
            guide.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.PreviewMouseDownEvent });
            Assert.Equal(2, closed);
        }
        finally { host.Close(); }
    });
}
