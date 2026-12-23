using System.Windows;
using System.Windows.Controls;
using DockPad.Models;
using DockPad.Services;

namespace DockPad.Tests;

public class DiscoveryPanelTests
{
    [Fact]
    public Task Panneau_ProgressionRepliEtMasquage() => WpfTestHost.Run(() =>
    {
        var previous = AppSettingsService.Current.Discovery;
        AppSettingsService.Update(s => s.Discovery = new DiscoveryProgress());
        var window = new QuickAccessWindow(new DockPad.Services.Usage.UsageViewModel(), new FakeSystemLoadMonitor());
        try
        {
            var panel = (DockPad.Views.DiscoveryPanel)window.FindName("DiscoveryPanel");
            Assert.Equal(Visibility.Visible, panel.Visibility);
            Assert.Equal(1040, window.Width);
            DiscoveryService.Complete("O2");
            Assert.Contains("O2", AppSettingsService.Current.Discovery.Completed);
            Assert.Equal(1, ((ProgressBar)panel.FindName("Progress")).Value);
            var steps = (StackPanel)panel.FindName("Steps");
            var toggle = (System.Windows.Controls.Primitives.ToggleButton)((DockPanel)((Border)steps.Children[0]).Child).Children.OfType<System.Windows.Controls.Primitives.ToggleButton>().Single();
            toggle.IsChecked = true;
            toggle.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            Assert.Contains("O1", AppSettingsService.Current.Discovery.Completed);
            DiscoveryService.SetCompleted("O1", false);
            Assert.DoesNotContain("O1", AppSettingsService.Current.Discovery.Completed);
            Assert.Equal(1, ((ProgressBar)panel.FindName("Progress")).Value);
            DiscoveryService.SetDisplay(true);
            Assert.Equal(Visibility.Collapsed, panel.Visibility);
            Assert.Equal(850, window.Width);
            Assert.Equal(Visibility.Visible, ((Button)window.FindName("DiscoveryPill")).Visibility);
            DiscoveryService.SetDisplay(true, true);
            Assert.Equal(Visibility.Collapsed, ((Button)window.FindName("DiscoveryPill")).Visibility);
            AppSettingsService.Invalidate();
            Assert.True(AppSettingsService.Current.Discovery.Dismissed);
            Assert.Contains("O2", AppSettingsService.Current.Discovery.Completed);
            DiscoveryService.SetDisplay(false);
            Assert.Equal(Visibility.Visible, panel.Visibility);
        }
        finally { window.Close(); AppSettingsService.Update(s => s.Discovery = previous); }
    });
}
