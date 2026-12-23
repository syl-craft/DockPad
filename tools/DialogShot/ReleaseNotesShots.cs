using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Button = System.Windows.Controls.Button;
using System.Windows.Media;
using System.Windows.Threading;
using DockPad.Services.UpdateHost;
using Mue;
using Mue.Wpf;

namespace DialogShot;

/// <summary>Vraies fenêtres Mue, ressources DockPad et médias locaux dans un cache réservé aux captures.</summary>
internal static class ReleaseNotesShots
{
    private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;

    public static void Render(string target, string output, bool gif)
    {
        // Stabilise le rendu et les animations dans le seul processus de capture.
        RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        typeof(UpdatesDialog).Assembly.GetType("Mue.Wpf.InstallationMotion", true)!
            .GetProperty("Reduced", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!
            .SetValue(null, (Func<bool>)(() => true));
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        Pump(CaptureAsync(target, output, gif));
    }

    private static async Task CaptureAsync(string target, string output, bool gif)
    {
        var versions = (await ChangelogNotesSource.Instance.GetNotesAsync()).ToArray();
        // Le CHANGELOG livré n'a pas encore d'illustrations. Ces deux URL et le Markdown enrichi
        // n'existent que dans cet outil ; le cache évite toute requête réseau.
        versions[0] = versions[0] with { Markdown = versions[0].Markdown
            .Replace("- **Raccourcis", "  ![Fenêtre Nouvelle tuile](https://capture.invalid/tile.png)\n\n- **Raccourcis")
            .Replace("- **Découvrir", "  ![Dépôt depuis l’Explorateur](https://capture.invalid/drop.gif)\n\n- **Découvrir") };
        var history = new UpdateHistory(versions, "1.36.0", "1.35.0");
        var cache = new UpdateMediaCache(Path.Combine(Path.GetTempPath(), "dockpad-dialogshot", "news-media"));
        Directory.CreateDirectory(cache.DirectoryPath);
        var mediaRoot = Environment.GetEnvironmentVariable("DOCKPAD_SHOT_MEDIA")
            ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../../DockPad-media"));
        foreach (var (url, relative) in new[]
        {
            ("https://capture.invalid/tile.png", "captures/creation-tuile/tile-new-light.png"),
            ("https://capture.invalid/drop.gif", "videos/12-explorer-drop-light.gif"),
        }) File.Copy(Path.Combine(mediaRoot, relative), cache.FilePath(url), true);
        var host = new CaptureHost(cache);
        Window window;
        if (target == "update-news-history") window = new ReleaseNotesDialog(history, host);
        else
        {
            var success = new UpdateBlockersDialog(UpdateBlockerQuery.ForDirectory("fixture"), new([]), host, UpdateShutdownBehavior.Refuse)
            { ApplicationIcon = DockPadUpdates.DialogOptions.ApplicationIcon };
            typeof(UpdateBlockersDialog).GetProperty("AllNotes", Internal)!.SetValue(success,
                (Action)(() => new ReleaseNotesDialog(history, host) { Owner = success }.ShowDialog()));
            typeof(UpdateBlockersDialog).GetMethod("ShowSuccess", Internal)!.Invoke(success,
                [new UpdateLaunchOutcome(UpdateLaunchResult.Succeeded, "1.36.0", "1.36.0")
                { PreviousVersion = "1.35.0", Duration = TimeSpan.FromSeconds(11) }, history, cache]);
            window = success;
        }
        try
        {
            // Mue charge ses médias à l'affichage ; ShotApp empêche tout démarrage de DockPad.
            window.WindowStyle = WindowStyle.None;
            window.SizeToContent = SizeToContent.WidthAndHeight;
            var root = (FrameworkElement)window.Content;
            root.Width = target == "update-news-history" ? 1000 : 720;
            root.Height = target == "update-news-history" ? 688 : 668;
            window.Show();
            if (window is UpdateBlockersDialog)
                await (Task)typeof(UpdateBlockersDialog).GetProperty("NotesReady", Internal)!.GetValue(window)!;
            else
                await (Task)typeof(ReleaseNotesDialog).GetProperty("MediaReady", Internal)!.GetValue(window)!;
            window.UpdateLayout();
            if (gif)
            {
                var next = Descendants(root).OfType<Button>().Single(b => AutomationProperties.GetName(b) == UpdateTexts.T("Notes_Next"));
                next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                // La première trame du GIF fourni est un fondu presque blanc. Photographier une
                // trame du dépôt, sans activer de minuteur ni modifier le fichier original.
                var media = Descendants(root).OfType<FrameworkElement>()
                    .Single(e => e.GetType().Name == "ReleaseMedia" && e.IsVisible);
                await (Task)media.GetType().GetMethod("DecodeAsync", Internal)!.Invoke(media, [90])!;
            }
            // Laisse la copie du tampon décodé et les liaisons atteindre le Dispatcher.
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            window.Width = root.Width; window.Height = root.Height;
            Program.Render(window, output, target, "fr");
        }
        finally { window.Close(); }
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var nested in Descendants(child)) yield return nested;
        }
    }

    private static void Pump(Task task)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var frame = new DispatcherFrame();
        _ = task.ContinueWith(_ => dispatcher.BeginInvoke(() => frame.Continue = false), TaskScheduler.Default);
        if (!task.IsCompleted) Dispatcher.PushFrame(frame);
        task.GetAwaiter().GetResult();
    }

    private sealed class CaptureHost(UpdateMediaCache cache) : IUpdateDialogHost
    {
        private readonly DockPadUpdateDialogHost _host = new();
        public UpdateMediaCache MediaCache => cache;
        public IUpdateNotesSource NotesSource => _host.NotesSource;
        public IUpdateLog Log => _host.Log;
        public IUpdateBlockerClassifier Classifier => _host.Classifier;
        public IUpdateBlockerFinder Finder => _host.Finder;
        public bool IsExiting => false;
        public string LatestReleasePage => _host.LatestReleasePage;
        public string ReleasePage(string version) => _host.ReleasePage(version);
        public Task<UpdatePreparationCheck> CheckAsync(object owner, CancellationToken token) => throw new NotSupportedException("Capture only");
        public Task<bool> PrepareAsync(object owner, CancellationToken token) => throw new NotSupportedException("Capture only");
        public void BeforeApply() => throw new NotSupportedException("Capture only");
        public void ApplyFailed() { }
        public void ExitAfterApply() => throw new NotSupportedException("Capture only");
        public void ShowError(string message, object owner) => throw new InvalidOperationException(message);
    }
}
