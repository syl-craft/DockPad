using System.Reflection;
using Button = System.Windows.Controls.Button;
using Brush = System.Windows.Media.Brush;
using Size = System.Windows.Size;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DockPad;
using DockPad.Models;
using DockPad.Services;
using DockPad.Services.Usage;
using DockPad.Services.StreamDock;

namespace DialogShot;

internal static class IconShots
{
    public static void Render(string target, string path)
    {
        AppSettingsService.Update(s => s.Discovery = new DiscoveryProgress());
        var config = new UsageConfig { Enabled = true, Placement = target.Contains("bottom") ? UsagePlacement.Bottom : UsagePlacement.Right,
            Providers = [new() { Id = "claude", Name = "Claude", Detected = true }] };
        UsageConfigService.Save(config);
        ShortcutService.Save([new() { Name = "Projets", Type = ShortcutType.OpenFolder, Command = @"C:\Projets" }]);
        // Valeurs fictives, fournisseur éligible aux jauges de la barre (IsDemo les exclurait).
        var provider = new FixedProvider();
        var usage = new UsageViewModel(new UsageService([provider]), () => config);
        var window = new QuickAccessWindow(usage, new FixedLoad());
        usage.RefreshAsync().GetAwaiter().GetResult();
        window.ShowInTaskbar = false;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = -10000; window.Top = -10000;
        var scale = target.Contains("125") ? 1.25 : 1;
        var root = (FrameworkElement)window.Content;
        window.SourceInitialized += (_, _) => VisualTreeHelper.SetRootDpi(window, new DpiScale(scale, scale));
        var report = new List<string>();
        void Settle()
        {
            for (var pass = 0; pass < 3; pass++)
            {
                window.UpdateLayout();
                var frame = new DispatcherFrame();
                window.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, () => frame.Continue = false);
                Dispatcher.PushFrame(frame);
            }
        }
        void Capture(string state)
        {
            Settle();
            report.Add($"{state}: Width={window.Width}; ActualWidth={window.ActualWidth}; contenu={root.ActualWidth}; grille={((FrameworkElement)window.FindName("ShortcutsGrid")).ActualWidth}; DPI contenu={VisualTreeHelper.GetDpi(root).DpiScaleX}");
            if (state == "ouvert")
                foreach (var name in new[] { "MenuButton", "ShortcutsModeButton", "TileModeButton", "TileLockButton" })
                {
                    var button = (Button)window.FindName(name);
                    report.Add($"{name}: {button.ActualWidth} x {button.ActualHeight}");
                }
            if (state == "ouvert")
                foreach (var button in Descendants((FrameworkElement)VisualTreeHelper.GetParent((Button)window.FindName("MenuButton"))).OfType<Button>())
                    report.Add($"toolbar {button.Name}: {button.ActualWidth} x {button.ActualHeight}");
            if (state == "ouvert")
                foreach (var button in Descendants((FrameworkElement)window.FindName("DiscoveryPanel")).OfType<Button>())
                    report.Add($"decouvrir {button.Name}: {button.ActualWidth} x {button.ActualHeight}");
            var file = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path)!, $"{System.IO.Path.GetFileNameWithoutExtension(path)}-{state}-{window.ActualWidth:0.##}dip.png");
            Save(root, window.Background, file, scale);
            if (state == "ouvert")
            {
                var toolbar = (FrameworkElement)window.FindName("MenuButton");
                var parent = (FrameworkElement)VisualTreeHelper.GetParent(toolbar);
                Save(parent, window.Background, file.Replace(".png", "-toolbar.png"), 2);
            }
        }
        try
        {
            window.Show();
            Capture("ouvert");
            DiscoveryService.SetDisplay(true, true); Capture("masque-direct");
            DiscoveryService.SetDisplay(false); Capture("reouvert-apres-masquage");
            DiscoveryService.SetDisplay(true); Capture("pastille");
            DiscoveryService.SetDisplay(false); Capture("reouvert");
            DiscoveryService.SetDisplay(true, true); Capture("masque");
            System.IO.File.WriteAllLines(System.IO.Path.ChangeExtension(path, ".txt"), report);
        }
        finally
        {
            window.Hide();
            typeof(QuickAccessWindow).GetMethod("UnregisterHotkey", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(window, null);
            typeof(QuickAccessWindow).GetMethod("DetachFromStatics", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(window, null);
        }
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            yield return child;
            foreach (var item in Descendants(child)) yield return item;
        }
    }

    private static void Save(FrameworkElement element, Brush background, string path, double scale)
    {
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(element.ActualWidth * scale),
            (int)Math.Ceiling(element.ActualHeight * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        var drawing = new DrawingVisual();
        using (var context = drawing.RenderOpen())
        {
            context.DrawRectangle(background, null, new Rect(element.RenderSize));
        }
        bitmap.Render(drawing);
        // VisualBrush étire ses anciennes limites de contenu après réduction du HWND.
        // Render conserve au contraire les coordonnées WPF et les 708 DIP de la grille.
        bitmap.Render(element);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        using var output = System.IO.File.Create(path); encoder.Save(output);
    }

    private sealed class FixedLoad : ISystemLoadMonitor
    {
        public SystemLoad Sample() => new(23, 61);
        public void Reset() { }
    }

    private sealed class FixedProvider : IUsageProvider
    {
        public string Id => "claude";
        public string Name => "Claude";
        public AiProbe Probe() => new() { Available = true, DisplayName = Name };
        public Task<AiUsage?> ReadAsync(CancellationToken ct) => Task.FromResult<AiUsage?>(new AiUsage
        {
            ProviderId = Id, Name = Name, Glyph = "✳", AccentColor = "#D97757",
            Session = new UsageWindow { UsedPct = 35, ResetsAt = DateTime.Now.AddHours(2) },
            Week = new UsageWindow { UsedPct = 61, ResetsAt = DateTime.Now.AddDays(3) },
        });
    }
}
