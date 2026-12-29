using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DockPad;
using DockPad.Models;
using DockPad.Services;
using DockPad.Services.StreamDock;
using DockPad.Services.Usage;
using DockPad.Views;
using Brush = System.Windows.Media.Brush;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace DialogShot;

/// <summary>Revue de la 1.36.2 : vrais HWND hors écran, profil fictif et démarrage de DockPad annulé par ShotApp.</summary>
internal static class PaginationShots
{
    private static readonly DateTime Now = new(2026, 12, 29, 12, 0, 0);

    public static void Render(string folder)
    {
        Directory.CreateDirectory(folder);
        var report = new List<string>();
        var icon = IconStoreService.StoreDefaultFolderIcon();
        string[] labels = ["Projets", "Documents", "Atelier", "Sauvegardes", "Équipe", "Archives",
            "Développement", "Tests", "Maquettes", "Outils", "Notes", "Images",
            "Applications", "Ressources", "Scripts", "Rapports", "Serveurs", "Bibliothèque",
            "Personnel", "Travail", "Recherche", "Modèles", "Livraisons", "Documentation"];
        ShortcutService.Save(labels.Select((name, i) => new ShortcutEntry
        {
            Page = 0, Row = i / 6, Col = i % 6, Name = name, Type = ShortcutType.OpenFolder,
            Command = @"C:\Projets", IconProfilePath = icon,
        }).ToList());

        foreach (var dark in new[] { false, true })
        {
            ThemeService.Apply(dark);
            foreach (var count in new[] { 3, 9, 15 })
            foreach (var pill in new[] { false, true })
            foreach (var placement in new[] { UsagePlacement.Right, UsagePlacement.Bottom })
            foreach (var scale in new[] { 1d, 1.25 })
                CaptureCase(count, pill, placement, scale, SideStripStyle.HeroStack, dark, folder, report, icon);

            foreach (var style in new[] { SideStripStyle.Columns, SideStripStyle.Rings, SideStripStyle.Reservoir })
                CaptureCase(9, false, UsagePlacement.Right, 1, style, dark, folder, report, icon);
        }
        File.WriteAllLines(Path.Combine(folder, "mesures.txt"), report);
        Console.WriteLine($"Captures et mesures : {folder} ({report.Count} cas)");
    }

    private static void CaptureCase(int count, bool pill, UsagePlacement placement, double scale, SideStripStyle style,
        bool dark, string folder, List<string> report, string? icon)
    {
        AppSettingsService.Update(s => s.Discovery = new DiscoveryProgress { Collapsed = true, Dismissed = !pill });
        PageConfigService.Save(Enumerable.Range(0, count).Select(i => new PageConfig { Index = i, IconProfilePath = icon }).ToList());
        var config = new UsageConfig
        {
            Enabled = true, Placement = placement, BarStyle = style, ShowSystemLoad = true,
            Providers = [new() { Id = "claude", Name = "Claude", Detected = true },
                new() { Id = "codex", Name = "Codex", Detected = true, Order = 1 }],
        };
        UsageConfigService.Save(config);
        var usage = new UsageViewModel(new UsageService([new FixedProvider("claude"), new FixedProvider("codex")]), () => config, () => Now);
        var window = new QuickAccessWindow(usage, new FixedLoad())
            { ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = -10000, Top = -10000 };
        window.SourceInitialized += (_, _) => VisualTreeHelper.SetRootDpi(window, new DpiScale(scale, scale));
        var theme = dark ? "sombre" : "clair";
        var name = $"principal-{theme}-{count}pages-{(pill ? "pastille" : "masquee")}-{(placement == UsagePlacement.Right ? "droite" : "bas")}-{scale * 100:0}";
        try
        {
            usage.RefreshAsync().GetAwaiter().GetResult();
            window.Show(); Settle(window);
            var root = (FrameworkElement)window.Content;
            var host = (ScrollViewer)window.FindName("PaginationHost");
            var layout = (FrameworkElement)window.FindName("PaginationLayout");
            var add = (FrameworkElement)window.FindName("AddPageButton");
            var addBounds = new Rect(add.TranslatePoint(new Point(), layout), add.RenderSize);
            var addVisible = new Rect(layout.RenderSize).Contains(addBounds);
            if (!addVisible || host.ComputedHorizontalScrollBarVisibility == Visibility.Visible)
                throw new InvalidOperationException($"Pagination invalide : {name}");
            report.Add($"{name}-{style}: DPI={VisualTreeHelper.GetDpi(root).DpiScaleX}; fenêtre={window.ActualWidth}×{window.ActualHeight}; viewport={host.ViewportWidth:0.##}; contenu={host.ExtentWidth:0.##}; barre={host.ComputedHorizontalScrollBarVisibility}; ajout={addVisible}");
            if (count >= 9 && style == SideStripStyle.HeroStack)
                Save(root, window.Background, Path.Combine(folder, name + ".png"), scale);
            if (count == 9 && !pill && placement == UsagePlacement.Right && scale == 1)
            {
                Save(root, window.Background, Path.Combine(folder, $"usage-{theme}-{style}.png"), 2, window.UsageBarPanel);
                if (style == SideStripStyle.HeroStack)
                {
                    var menu = (FrameworkElement)window.FindName("MenuButton");
                    Save(root, window.Background, Path.Combine(folder, $"toolbar-{theme}.png"), 2, (FrameworkElement)VisualTreeHelper.GetParent(menu));
                    var card = window.UsageBarPanel.ViewModel!.HeroCard?.HoverCard;
                    if (card != null)
                    {
                        var view = new UsageHoverCardView { DataContext = card };
                        view.Measure(new Size(260, double.PositiveInfinity)); view.Arrange(new Rect(view.DesiredSize)); view.UpdateLayout();
                        Save(view, window.Background, Path.Combine(folder, $"detail-{theme}.png"), 2);
                    }
                }
            }
        }
        finally
        {
            window.Hide();
            typeof(QuickAccessWindow).GetMethod("UnregisterHotkey", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(window, null);
            typeof(QuickAccessWindow).GetMethod("DetachFromStatics", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(window, null);
            typeof(App).GetProperty(nameof(App.IsExiting))!.SetValue(null, true);
            try { window.Close(); }
            finally { typeof(App).GetProperty(nameof(App.IsExiting))!.SetValue(null, false); }
            usage.Stop();
        }
    }

    private static void Settle(Window window)
    {
        for (int i = 0; i < 3; i++)
        {
            window.UpdateLayout();
            var frame = new DispatcherFrame();
            window.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, () => frame.Continue = false);
            Dispatcher.PushFrame(frame);
        }
    }

    private static void Save(FrameworkElement element, Brush background, string path, double scale, FrameworkElement? crop = null)
    {
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(element.ActualWidth * scale),
            (int)Math.Ceiling(element.ActualHeight * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        var drawing = new DrawingVisual();
        using (var context = drawing.RenderOpen())
        {
            var bounds = new Rect(element.RenderSize);
            context.DrawRectangle(background, null, bounds);
            // Un enfant garde son décalage d'Arrange dans Render(element). Le Viewbox explicite
            // ramène barre et toolbar à l'origine sans étirer leurs limites de contenu.
            context.DrawRectangle(new VisualBrush(element) { Viewbox = bounds, ViewboxUnits = BrushMappingMode.Absolute }, null, bounds);
        }
        bitmap.Render(drawing);
        BitmapSource outputBitmap = bitmap;
        if (crop != null)
        {
            // Le rendu part de la racine : une barre déplacée par sa marge peut être hors
            // du repère de son propre VisualBrush. Le recadrage garde les vrais pixels de la fenêtre.
            var origin = crop.TranslatePoint(new Point(), element);
            outputBitmap = new CroppedBitmap(bitmap, new Int32Rect((int)Math.Round(origin.X * scale),
                (int)Math.Round(origin.Y * scale), (int)Math.Round(crop.ActualWidth * scale), (int)Math.Round(crop.ActualHeight * scale)));
        }
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(outputBitmap));
        using var output = File.Create(path); encoder.Save(output);
    }

    private sealed class FixedLoad : ISystemLoadMonitor
    {
        public SystemLoad Sample() => new(23, 61);
        public void Reset() { }
    }

    private sealed class FixedProvider(string id) : IUsageProvider
    {
        public string Id => id;
        public string Name => id == "claude" ? "Claude" : "Codex";
        public AiProbe Probe() => new() { Available = true, DisplayName = Name };
        public Task<AiUsage?> ReadAsync(CancellationToken ct) => Task.FromResult<AiUsage?>(new AiUsage
        {
            ProviderId = Id, Name = Name, Glyph = "X", AccentColor = id == "claude" ? "#D97757" : "#10A37F",
            Session = id == "claude" ? new UsageWindow { UsedPct = 7, ResetsAt = Now.AddHours(2) } : null,
            Week = new UsageWindow { UsedPct = id == "claude" ? 18 : 32, ResetsAt = new DateTime(2027, 1, 1, 9, 0, 0) },
        });
    }
}
