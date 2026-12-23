using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using DockPad;
using DockPad.Models;
using DockPad.Services;
using DockPad.Services.Usage;
using DockPad.Views;
using DockPad.Services.StreamDock;
using Button = System.Windows.Controls.Button;
using Rectangle = System.Windows.Shapes.Rectangle;
using Point = System.Windows.Point;

namespace DialogShot;

internal static class CreationShots
{
    public static void Render(string target, string path, string lang)
    {
        var state = new DiscoveryProgress();
        AppSettingsService.Update(s => s.Discovery = state);
        ShortcutService.Save([
            new() { Row = 0, Col = 0, Name = "Projets", Type = ShortcutType.OpenFolder, Command = @"C:\Projets" },
            new() { Row = 0, Col = 2, Name = "Dev / Test", Layout = TileLayout.Quad, Children = [
                new() { Name = "Code", Command = "code" }, new() { Name = "Tests", Command = "test" }, null, null] },
        ]);
        var config = new UsageConfig { Enabled = true, Placement = UsagePlacement.Right,
            Providers = [new() { Id = "claude", Name = "Claude", Detected = true }] };
        UsageConfigService.Save(config);
        var provider = new DemoUsageProvider("claude", "Claude", "✳", "#D97757",
            new("Sonnet", 42000, 120000, 2400000, 28, "", 35, TimeSpan.FromHours(2), 61, TimeSpan.FromDays(3)));
        var usage = new UsageViewModel(new UsageService([provider]), () => config, () => DateTime.Now);
        var window = new QuickAccessWindow(usage, new FixedLoad());
        usage.RefreshAsync().GetAwaiter().GetResult();
        var root = (FrameworkElement)window.Content;
        var scale = target.Contains("125") ? 1.25 : 1;
        VisualTreeHelper.SetRootDpi(root, new DpiScale(scale, scale));
        void Layout() { for (var i = 0; i < 4; i++) BindingCheck.ForceLayout(root, window.Width); }
        Action? prepareCapture = null;
        Layout();
        if (target.Contains("hover") || target.Contains("closed"))
        {
            // Le chemin demandé : démarrage ouvert à droite, passage en bas, repli, retour à droite.
            config.Placement = UsagePlacement.Bottom; usage.ApplyConfig();
            Invoke(window, "ApplyUsagePlacement"); Layout();
            DiscoveryService.SetDisplay(true); Layout();
            if (!target.Contains("bottom")) config.Placement = UsagePlacement.Right;
            usage.ApplyConfig();
            Invoke(window, "ApplyUsagePlacement"); Layout();
            if (target.Contains("narrow")) { window.MinWidth = 0; window.Width = 850; Layout(); }
            if (target.Contains("favorites")) { window.FavoritesModeCommand.Execute(null); Layout(); }
            var grid = (ItemsControl)window.FindName("ShortcutsGrid");
            var tile = Descendants<Button>(grid).First(b => b.DataContext is TileCell { IsEmpty: true });
            Console.WriteLine($"Grille {grid.ActualWidth}, conteneur {((FrameworkElement)VisualTreeHelper.GetParent(tile)).ActualWidth}, clip {System.Windows.Controls.Primitives.LayoutInformation.GetLayoutClip(tile)}");
            if (target.Contains("hover"))
            {
                var mouseKey = (DependencyPropertyKey)typeof(UIElement).GetField("IsMouseOverPropertyKey", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
                prepareCapture = () => Descendants<Button>(grid)
                    .First(b => b.DataContext is TileCell { IsEmpty: true }).SetValue(mouseKey, true);
                prepareCapture(); Layout();
            }
            foreach (var item in Descendants<FrameworkElement>(tile).Where(e => e is Rectangle || e is ContentPresenter || e is TextBlock))
                Console.WriteLine($"{item.GetType().Name}: {item.ActualWidth:F2} at {item.TranslatePoint(new Point(), tile).X:F2}, desired {item.DesiredSize.Width:F2}");
            Console.WriteLine($"Fenêtre {window.Width}, tuile {tile.ActualWidth}, DPI {scale}");
        }
        else if (target.Contains("O"))
        {
            var id = target[(target.LastIndexOf('O'))..].Split('-')[0];
            var number = int.Parse(id[1..]);
            for (var i = 1; i < number; i++) state.Complete($"O{i}");
            Invoke(window, "RefreshDiscovery", new object?[] { null }); Layout();
            Invoke(window, "ShowDiscoveryTarget", new object[] { id }); Layout();
            prepareCapture = () => Invoke(window, "ShowDiscoveryTarget", new object[] { id });
        }
        Program.Render(window, path, target, lang, prepareCapture);
        window.Close();
    }

    private sealed class FixedLoad : ISystemLoadMonitor
    {
        public SystemLoad Sample() => new(23, 61);
        public void Reset() { }
    }

    private static void Invoke(object instance, string method, object?[]? args = null) =>
        instance.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(instance, args);

    private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T value) yield return value;
            foreach (var descendant in Descendants<T>(child)) yield return descendant;
        }
    }
}
