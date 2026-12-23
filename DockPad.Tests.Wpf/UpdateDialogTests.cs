using Mue.Wpf;
using DockPad.Services.UpdateHost;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DockPad.Services.Localization;
using Mue;

namespace DockPad.Tests;

public class UpdateDialogTests
{
    [Fact]
    public Task UpdateIncompleteScanWarningFollowsRefresh() => WpfTestHost.Run(() =>
    {
        var window = new UpdateBlockersDialog(UpdateBlockerQuery.ForDirectory("unused"),
            new([new() { Pid = 1, Name = "Editor", Unavailable = true }]), new DockPadUpdateDialogHost(), UpdateShutdownBehavior.Refuse,
            refresh: () => Task.FromResult(new UpdateBlockerScan([new() { Pid = 1, Name = "Editor" }])));
        try
        {
            var warning = (TextBlock)window.FindName("ScanIncomplete");
            Assert.Equal(Visibility.Visible, warning.Visibility);
            Assert.Equal(Loc.T("Update_ScanIncomplete"), warning.Text);
            Assert.False(((Button)window.FindName("CloseButton")).IsEnabled);
            ((Button)window.FindName("RetryButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(Visibility.Collapsed, warning.Visibility);
        }
        finally { window.Close(); }
    });

    [Fact]
    public async Task IncompleteClosureStaysInTheSameWindowAndForceIsExplicit() => await WpfTestHost.Run(() =>
    {
        var attempts = new List<(int Pid, bool Force)>();
        UpdateBlocker[] blockers = [
            new() { Pid = 1, Name = "DockPad", IsRelay = true, ParentName = "Claude Code", Selected = true },
            new() { Pid = 2, Name = "Editor" },
        ];
        var window = new UpdateBlockersDialog(UpdateBlockerQuery.ForDirectory("unused"), new(blockers),
            host: new DockPadUpdateDialogHost(), shutdownBehavior: UpdateShutdownBehavior.Refuse, refresh: () => Task.FromResult(new UpdateBlockerScan(blockers)),
            close: (blocker, force) => { attempts.Add((blocker.Pid, force)); return Task.FromResult(UpdateBlockerCloseResult.StillRunning); });
        var button = (Button)window.FindName("CloseButton");
        var heading = (TextBlock)window.FindName("Heading");
        Assert.Equal(Loc.F("Update_CloseCount", 1), button.Content);

        ClickAndWait(window);

        Assert.Equal(new[] { (1, false) }, attempts);
        Assert.Equal(Loc.F("Install_BlockersTitle", 2), heading.Text);
        Assert.Equal(UpdateBlockerState.Failed, blockers[0].State);
        Assert.Equal(UpdateBlockerState.Idle, blockers[1].State);
        Assert.Equal(Visibility.Visible, ((Border)window.FindName("ForceWarning")).Visibility);
        Assert.Equal(Loc.T("Update_ForceInstall"), button.Content);

        ClickAndWait(window);

        Assert.Equal(new[] { (1, false), (1, true) }, attempts);
        window.Close();
    });

    [Fact]
    public async Task SuccessfulSelectedClosuresReturnToTheNormalListWithUncheckedPrograms() => await WpfTestHost.Run(() =>
    {
        var editor = new UpdateBlocker { Pid = 2, Name = "Editor" };
        var relay = new UpdateBlocker { Pid = 1, Name = "DockPad", IsRelay = true, Selected = true };
        var window = new UpdateBlockersDialog(UpdateBlockerQuery.ForDirectory("unused"),
            new([relay, editor]),
            host: new DockPadUpdateDialogHost(), shutdownBehavior: UpdateShutdownBehavior.Refuse, refresh: () => Task.FromResult(new UpdateBlockerScan([editor])), close: (_, _) => Task.FromResult(UpdateBlockerCloseResult.Closed));
        var button = (Button)window.FindName("CloseButton");

        ClickAndWait(window);

        Assert.Equal(Visibility.Collapsed, ((Border)window.FindName("ForceWarning")).Visibility);
        Assert.Equal(Visibility.Visible, ((StackPanel)window.FindName("Processes")).Visibility);
        Assert.Equal(UpdateBlockerState.Closed, relay.State);
        Assert.Equal(UpdateBlockerState.Idle, editor.State);
        Assert.Equal(Loc.T("Install_SelectGroup"), button.Content);
        Assert.False(button.IsEnabled);
        window.Close();
    });

    [Fact]
    public async Task SelectingAGroupUpdatesThePrimaryCountWithoutAConfirmationDialog() => await WpfTestHost.Run(() =>
    {
        UpdateBlocker[] blockers = [new() { Pid = 1, Name = "Editor" }, new() { Pid = 2, Name = "Editor" }];
        var window = new UpdateBlockersDialog(UpdateBlockerQuery.ForDirectory("unused"), new(blockers),
            host: new DockPadUpdateDialogHost(), shutdownBehavior: UpdateShutdownBehavior.Refuse, refresh: () => Task.FromResult(new UpdateBlockerScan(blockers)), close: (_, _) => Task.FromResult(UpdateBlockerCloseResult.StillRunning));
        var button = (Button)window.FindName("CloseButton");
        Assert.False(button.IsEnabled);
        var root = (FrameworkElement)window.Content;
        root.Measure(new Size(720, 660));
        root.Arrange(new Rect(0, 0, 720, 660));
        root.UpdateLayout();
        var selection = Assert.Single(Descendants(root).OfType<CheckBox>());
        selection.IsChecked = true;

        Assert.True(button.IsEnabled);
        Assert.Equal(Loc.F("Update_CloseCount", 2), button.Content);
        Assert.All(blockers, b => Assert.True(b.Selected));
        window.Close();
    });

    private static void ClickAndWait(UpdateBlockersDialog window)
    {
        ((Button)window.FindName("CloseButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        WpfTestHost.PumpUntilCompleted(WaitAsync());
        async Task WaitAsync()
        {
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (!((Button)window.FindName("RetryButton")).IsEnabled)
            {
                if (DateTime.UtcNow > deadline) throw new TimeoutException("Blocker operation did not complete");
                await Task.Delay(10);
            }
        }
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
}
