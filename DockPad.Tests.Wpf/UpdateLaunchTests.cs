using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using DockPad.Services;
using DockPad.Services.Localization;
using DockPad.Services.UpdateHost;
using Mue;
using Mue.Wpf;

namespace DockPad.Tests;

public class UpdateLaunchTests
{
    [Fact]
    public Task OrdinaryLaunchDoesNotScanOrOpenADialog() => WpfTestHost.Run(() =>
    {
        using var service = new UpdateService(new FakeUpdateBackend());
        var owner = new Window();
        try
        {
            owner.Show();
            var task = UpdatesDialog.HandleLaunchAsync(service, new Host(), owner, DockPadUpdates.DialogOptions);
            WpfTestHost.PumpUntilCompleted(task);
            Assert.Equal(UpdateLaunchResult.None, task.Result.Result);
            Assert.Empty(owner.OwnedWindows.Cast<Window>());
        }
        finally { owner.Close(); }
    });

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public Task LaunchFeedbackUsesDockPadIconTextsAndLivePalette(bool rollback, bool dark) => WpfTestHost.Run(() =>
    {
        var previous = Loc.Current;
        Loc.SetCulture(CultureInfo.GetCultureInfo("fr"));
        ThemeService.Apply(dark);
        var store = new MemoryUpdatePendingStore
        {
            ExpectedVersion = "2.0.0",
            Installation = new("1.0.0", "2.0.0", DateTimeOffset.UtcNow.AddSeconds(-11), "- Notes de la version"),
        };
        using var service = new UpdateService(new FakeUpdateBackend { CurrentVersion = rollback ? "1.0.0" : "2.0.0" }, new() { PendingStore = store });
        var owner = new Window();
        var options = DockPadUpdates.DialogOptions;
        Assert.True(options.ApplicationIcon!.Width >= 48);
        var observed = new TaskCompletionSource();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(10) };
        var deadline = DateTime.UtcNow.AddSeconds(5);
        timer.Tick += (_, _) =>
        {
            var dialog = owner.OwnedWindows.Cast<Window>().OfType<UpdateBlockersDialog>().SingleOrDefault();
            if (dialog == null && DateTime.UtcNow < deadline) return;
            timer.Stop();
            try
            {
                Assert.NotNull(dialog);
                Assert.Same(options.ApplicationIcon, dialog.ApplicationIcon);
                Assert.Equal(Loc.F(rollback ? "Install_FailedTitle" : "Install_SuccessTitle", "v2.0.0"), ((TextBlock)dialog.FindName("Heading")).Text);
                Assert.Equal(rollback ? Loc.T("Install_Retry") : Loc.T("Common_Close"), ((Button)dialog.FindName("CloseButton")).Content);
                var before = Assert.IsType<SolidColorBrush>(dialog.Background).Color;
                ThemeService.Apply(!dark);
                Assert.NotEqual(before, Assert.IsType<SolidColorBrush>(dialog.Background).Color);
                observed.SetResult();
            }
            catch (Exception ex) { observed.SetException(ex); }
            finally { dialog?.Close(); }
        };
        try
        {
            owner.Show();
            timer.Start();
            var task = UpdatesDialog.HandleLaunchAsync(service, new Host { AllowScan = rollback }, owner, options);
            WpfTestHost.PumpUntilCompleted(task);
            WpfTestHost.PumpUntilCompleted(observed.Task);
            Assert.Equal(rollback ? UpdateLaunchResult.RolledBack : UpdateLaunchResult.Succeeded, task.Result.Result);
            Assert.Null(store.ExpectedVersion);
        }
        finally { timer.Stop(); owner.Close(); ThemeService.Apply(false); Loc.SetCulture(previous); }
    });

    private sealed class Host : IUpdateDialogHost, IUpdateBlockerFinder
    {
        public bool AllowScan { get; init; }
        public IUpdateLog Log { get; } = new SilentUpdateLog();
        public IUpdateBlockerClassifier Classifier { get; } = new ProgramClassifier();
        public IUpdateBlockerFinder Finder => this;
        public bool IsExiting => false;
        public string LatestReleasePage => "unused";
        public string ReleasePage(string version) => "unused";
        public UpdateBlockerScan Find(UpdateBlockerQuery query, IUpdateBlockerClassifier classifier, bool enrich = true)
        {
            Assert.True(AllowScan);
            return new([new() { Name = "Terminal", Pid = 42, Started = 100, Reason = UpdateBlockerReason.WorkingDirectory }, new() { Name = "Editor", Pid = 43, Started = 101 }]);
        }
        public Task<UpdateBlockerCloseResult> CloseAsync(UpdateBlocker blocker, bool force, CancellationToken token = default) => throw new InvalidOperationException();
        public Task<UpdatePreparationCheck> CheckAsync(object owner, CancellationToken token) => throw new InvalidOperationException();
        public Task<bool> PrepareAsync(object owner, CancellationToken token) => throw new InvalidOperationException();
        public void BeforeApply() => throw new InvalidOperationException();
        public void ApplyFailed() => throw new InvalidOperationException();
        public void ExitAfterApply() => throw new InvalidOperationException();
        public void ShowError(string message, object owner) => throw new InvalidOperationException();
    }
}
