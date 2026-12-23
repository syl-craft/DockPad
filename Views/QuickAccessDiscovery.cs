using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using DockPad.Models;
using DockPad.Services;

namespace DockPad;

public partial class QuickAccessWindow
{
    /// <summary>Largeur que la fenêtre gagne quand le panneau Découvrir est ouvert.</summary>
    private const double DiscoveryWidthAdded = 190;
    private bool _discoveryReserved;
    private DispatcherTimer? _discoveryCompletionTimer;
    private void InitializeDiscovery()
    {
        DiscoveryPanel.ShowRequested += ShowDiscoveryTarget;
        DiscoveryService.Changed += DiscoveryChanged;
        Loc.LanguageChanged += DiscoveryLanguageChanged;
        RefreshDiscovery();
    }
    private void DetachDiscovery()
    {
        DiscoveryService.Changed -= DiscoveryChanged;
        Loc.LanguageChanged -= DiscoveryLanguageChanged;
        _discoveryCompletionTimer?.Stop();
    }
    private void DiscoveryLanguageChanged(object? sender, EventArgs e) => RefreshDiscovery();
    private void DiscoveryChanged(string? id)
    {
        if (Dispatcher.CheckAccess()) RefreshDiscovery(id);
        else Dispatcher.BeginInvoke(() => RefreshDiscovery(id));
    }
    private void RefreshDiscovery(string? justCompleted = null)
    {
        var state = AppSettingsService.Current.Discovery;
        var providers = UsageConfigService.Load().Providers;
        var visible = DiscoveryProgress.VisibleSteps(providers.Any(p => p.Detected), providers.Any(p => p.Detected && p.Id == "claude"));
        var open = !state.Collapsed && !state.Dismissed;
        DiscoveryPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        DiscoveryColumn.Width = new GridLength(open ? 300 : 0);
        TilesBlock.VerticalAlignment = open ? VerticalAlignment.Top : VerticalAlignment.Center;
        UsageBanner.Margin = new Thickness(0, 0, open ? 300 : 0, 10);
        DiscoveryPill.Visibility = state.Collapsed && !state.Dismissed ? Visibility.Visible : Visibility.Collapsed;
        if (open != _discoveryReserved)
        {
            Width += open ? DiscoveryWidthAdded : -DiscoveryWidthAdded;
            MinWidth += open ? DiscoveryWidthAdded : -DiscoveryWidthAdded;
            _discoveryReserved = open;
        }
        var barSpace = _widthPlacement == UsagePlacement.Right ? _barReservedWidth : 0;
        TilesBlock.Margin = new Thickness(open ? 16 : _tilesBlockMargin.Left, _tilesBlockMargin.Top,
            (open ? 16 : _tilesBlockMargin.Right) + barSpace, _tilesBlockMargin.Bottom);
        PaginationBar.Margin = new Thickness(0, 0, barSpace + (open ? 300 : 0), 0);
        DiscoveryPanel.Refresh(state, visible, justCompleted);
        var done = state.Count(visible);
        DiscoveryPill.ToolTip = Loc.F("Discovery_Progress", done, visible.Count);
        System.Windows.Automation.AutomationProperties.SetName(DiscoveryPill, DiscoveryPill.ToolTip.ToString());
        DiscoveryRing.Data = RingGeometry(done / (double)visible.Count);
        if (open && done == visible.Count && justCompleted != null)
        {
            _discoveryCompletionTimer?.Stop();
            _discoveryCompletionTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            _discoveryCompletionTimer.Tick += (_, _) => { _discoveryCompletionTimer.Stop(); DiscoveryService.SetDisplay(true); };
            _discoveryCompletionTimer.Start();
        }
    }
    private static Geometry RingGeometry(double progress)
    {
        if (progress <= 0) return Geometry.Empty;
        if (progress >= 1) return new EllipseGeometry(new Point(18, 18), 14, 14);
        var angle = progress * 2 * Math.PI;
        var end = new Point(18 + 14 * Math.Sin(angle), 18 - 14 * Math.Cos(angle));
        var figure = new PathFigure { StartPoint = new Point(18, 4) };
        figure.Segments.Add(new ArcSegment(end, new Size(14, 14), 0, progress > .5, SweepDirection.Clockwise, true));
        return new PathGeometry([figure]);
    }
    private void OpenDiscovery_Click(object sender, RoutedEventArgs e) => DiscoveryService.SetDisplay(false);
    private void ShowDiscoveryTarget(string id)
    {
        FrameworkElement target = id switch
        {
            "O1" => TxtHotkey, "O2" or "O3" or "O4" or "O7" => ShortcutsGrid,
            "O5" => TileLockButton, "O6" => PaginationBar, "O8" => ModeTrack,
            "O9" or "O10" or "O12" => MenuButton, "O11" => UsageBanner.Visibility == Visibility.Visible ? UsageBanner : UsageBar,
            _ => ShortcutsGrid,
        };
        target.BringIntoView();
        if (!SystemParameters.ClientAreaAnimation) { target.Focus(); return; }
        target.BeginAnimation(OpacityProperty, new DoubleAnimation(1, .3, TimeSpan.FromMilliseconds(300))
        { AutoReverse = true, RepeatBehavior = new RepeatBehavior(3), FillBehavior = FillBehavior.Stop });
    }
}
