using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using DockPad.Models;
using DockPad.Services;
using DockPad.Services.Usage;
using DockPad.Views;

namespace DockPad.Tests;

public class EmptyTileLayoutTests
{
    [Theory]
    [InlineData(1, false, 0)]
    [InlineData(1.25, false, 0)]
    [InlineData(1.25, true, 0)]
    [InlineData(1.25, false, 850)]
    public Task CasesFixes_NeSontPasRogneesParLeurConteneur(double scale, bool discovery, double constrainedWidth) => WpfTestHost.Run(() =>
    {
        var old = AppSettingsService.Current.Discovery;
        var entries = ShortcutService.Load();
        AppSettingsService.Update(s => s.Discovery = new DiscoveryProgress { Collapsed = !discovery });
        ShortcutService.Save([new() { Row = 0, Col = 2, Name = "Dev / Test", Layout = TileLayout.Quad,
            Children = [new() { Name = "Code", Command = "code" }, null, null, null] }]);
        var config = new UsageConfig { Enabled = true, Placement = UsagePlacement.Right };
        var window = new QuickAccessWindow(new UsageViewModel(new UsageService([]), () => config), new FakeSystemLoadMonitor());
        try
        {
            var root = (FrameworkElement)window.Content;
            VisualTreeHelper.SetRootDpi(root, new DpiScale(scale, scale));
            for (var pass = 0; pass < 4; pass++)
            {
                var width = constrainedWidth > 0 ? constrainedWidth : window.Width;
                root.Measure(new Size(width, double.PositiveInfinity));
                root.Arrange(new Rect(0, 0, width, root.DesiredSize.Height));
                root.UpdateLayout();
            }
            var grid = (ItemsControl)window.FindName("ShortcutsGrid");
            Assert.Equal(708, grid.ActualWidth, 1);
            var tile = window.TileAt(1)!;
            Assert.IsType<TileCell>(tile.DataContext);
            Assert.Equal(108, tile.ActualWidth, 1);
            var clip = LayoutInformation.GetLayoutClip(tile);
            Assert.True(clip == null || clip.Bounds.Width >= tile.ActualWidth,
                $"Clip {clip?.Bounds.Width}, tuile {tile.ActualWidth}");
        }
        finally { window.Close(); ShortcutService.Save(entries); AppSettingsService.Update(s => s.Discovery = old); }
    });
}
