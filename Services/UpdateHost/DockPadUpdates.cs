using Mue.Velopack;
using Mue;
using Mue.Wpf;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;

namespace DockPad.Services.UpdateHost;

public static class DockPadUpdates
{
    private static UpdateService? _service;
    public static UpdateService Service => _service ??= new(new VelopackBackend(BackendOptions), ServiceOptions);
    public static IUpdateDialogHost DialogHost { get; } = new DockPadUpdateDialogHost();
    public static VelopackBackendOptions BackendOptions => new("https://github.com/syl-craft/DockPad")
    {
        Prerelease = false,
        RestartArgs = ["--update-restarted"],
        FallbackVersion = AppInfo.VersionText,
        ShutdownBehavior = UpdateShutdownBehavior.Refuse,
    };
    public static UpdateServiceOptions ServiceOptions => new()
    {
        Log = new DockPadUpdateLog(),
        Schedule = new DockPadUpdateSchedule(),
        PendingStore = new FileUpdatePendingStore(AppPaths.UpdatePending),
        NotesSource = ChangelogNotesSource.Instance,
    };
    public static UpdatesDialogOptions DialogOptions => new()
    {
        ApplicationIcon = new IconBitmapDecoder(new Uri("pack://application:,,,/DockPad;component/app.ico"),
            BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames.MaxBy(frame => frame.PixelWidth),
    };
    public static UpdatesDialog CreateDialog(UpdateService? updates = null) => new(updates ?? Service, DialogHost, DialogOptions);
    public static void Stop() => _service?.Dispose();

    public static async Task HandleLaunchAsync(Window mainWindow)
    {
        try
        {
            var outcome = await UpdatesDialog.HandleLaunchAsync(Service, DialogHost, mainWindow, DialogOptions);
            if (outcome.Result == UpdateLaunchResult.Succeeded)
                LogService.Info($"Update succeeded: expected {outcome.ExpectedVersion}, current {outcome.CurrentVersion}");
            else if (outcome.Result == UpdateLaunchResult.RolledBack)
                LogService.Warn($"Update rolled back: expected {outcome.ExpectedVersion}, current {outcome.CurrentVersion}");
        }
        catch (Exception ex) { LogService.Warn(ex, "Cannot handle update launch"); }
    }
}

public sealed class DockPadUpdateLog : IUpdateLog
{
    public void Warn(Exception ex, string context) => LogService.Warn(ex, context);
}

public sealed class DockPadUpdateSchedule : IUpdateSchedule
{
    public bool Automatic
    {
        get => AppSettingsService.Current.CheckForUpdates;
        set => AppSettingsService.Update(s => s.CheckForUpdates = value);
    }
    public DateTimeOffset LastCheck => AppSettingsService.Current.LastUpdateCheck;
    public void RecordCheck(DateTimeOffset at) => AppSettingsService.Update(s => s.LastUpdateCheck = at);
}
