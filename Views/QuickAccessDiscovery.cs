using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using DockPad.Models;
using DockPad.Services;
using DockPad.Views;
using System.Windows.Input;
using System.Windows.Automation;

namespace DockPad;

public partial class QuickAccessWindow
{
    /// <summary>Largeur que la fenêtre gagne quand le panneau Découvrir est ouvert.</summary>
    private const double DiscoveryWidthAdded = 300;
    private bool _discoveryReserved;
    private DispatcherTimer? _discoveryCompletionTimer;
    private DiscoveryGuide? _discoveryGuide;
    private IInputElement? _discoveryReturnFocus;
    private void InitializeDiscovery()
    {
        DiscoveryPanel.ShowRequested += ShowDiscoveryTarget;
        DiscoveryPanel.Explain = ExplainDiscovery;
        DiscoveryService.Changed += DiscoveryChanged;
        Loc.LanguageChanged += DiscoveryLanguageChanged;
        RefreshDiscovery();
    }
    private void DetachDiscovery()
    {
        DiscoveryService.Changed -= DiscoveryChanged;
        Loc.LanguageChanged -= DiscoveryLanguageChanged;
        _discoveryCompletionTimer?.Stop();
        CloseDiscoveryGuide();
    }
    private void DiscoveryLanguageChanged(object? sender, EventArgs e) { CloseDiscoveryGuide(); RefreshDiscovery(); }
    private void DiscoveryChanged(string? id)
    {
        if (Dispatcher.CheckAccess()) RefreshDiscovery(id);
        else Dispatcher.BeginInvoke(() => RefreshDiscovery(id));
    }
    private void RefreshDiscovery(string? justCompleted = null)
    {
        _discoveryCompletionTimer?.Stop();
        CloseDiscoveryGuide();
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
            _discoveryReserved = open;
            var delta = open ? DiscoveryWidthAdded : -DiscoveryWidthAdded;
            var width = Width + delta;
            // Le HWND applique immédiatement MinWidth. Baisser Width d'abord la
            // faisait remonter à l'ancien minimum ; monter MinWidth peut aussi modifier Width.
            MinWidth += delta;
            Width = width;
        }
        var barSpace = _widthPlacement == UsagePlacement.Right ? _barReservedWidth : 0;
        TilesBlock.Margin = new Thickness(open ? 16 : _tilesBlockMargin.Left, _tilesBlockMargin.Top,
            (open ? 16 : _tilesBlockMargin.Right) + barSpace, _tilesBlockMargin.Bottom);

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
        // Même cercle que l'Ellipse : case de 28, marge de 4, trait de 3.
        const double center = 14, radius = 8.5;
        if (progress >= 1) return new EllipseGeometry(new Point(center, center), radius, radius);
        var angle = progress * 2 * Math.PI;
        var end = new Point(center + radius * Math.Sin(angle), center - radius * Math.Cos(angle));
        var figure = new PathFigure { StartPoint = new Point(center, center - radius) };
        figure.Segments.Add(new ArcSegment(end, new Size(radius, radius), 0, progress > .5, SweepDirection.Clockwise, true));
        return new PathGeometry([figure]);
    }
    private void OpenDiscovery_Click(object sender, RoutedEventArgs e) => DiscoveryService.SetDisplay(false);
    private void ShowDiscoveryTarget(string id)
    {
        CloseDiscoveryGuide();
        _discoveryReturnFocus = Keyboard.FocusedElement;
        if (id is "O2" or "O3" or "O4" or "O7")
        {
            ClearSearch();
            if (_mode.IsFavorites) ToggleTileMode();
            ShortcutsGrid.UpdateLayout();
        }
        FrameworkElement? empty = Enumerable.Range(0, 24).Select(TileAt).FirstOrDefault(t => t?.DataContext is TileCell { IsEmpty: true });
        if (id is "O2" or "O3" && empty == null)
        {
            var all = ShortcutService.Load(Files.EntriesPath);
            GoToPage(all.Count == 0 ? 0 : all.Max(t => t.Page) + 1);
            ShortcutsGrid.UpdateLayout();
            empty = TileAt(0);
        }
        var occupied = Enumerable.Range(0, 24).Select(TileAt).FirstOrDefault(t => t?.DataContext is TileCell { IsEmpty: false });
        FrameworkElement? preview = null;
        FrameworkElement target = id switch
        {
            "O1" => TxtHotkey, "O2" or "O3" => empty ?? ShortcutsGrid,
            "O4" => ShortcutsGrid, "O7" => occupied ?? empty ?? ShortcutsGrid,
            "O5" => TileLockButton, "O6" => PaginationBar.Children.OfType<Button>().Last(),
            "O9" or "O10" or "O12" => MenuButton,
            "O11" => UsageBanner.Visibility == Visibility.Visible ? UsageBanner : UsageBar.Visibility == Visibility.Visible ? UsageBar : MenuButton,
            _ => ShortcutsGrid,
        };
        if (id == "O8")
        {
            // Le vrai gabarit du sélecteur, en aperçu inerte : aucune URL ouverte et aucun favori écrit.
            var picker = new BrowserPickerWindow(Loc.T("Discovery_ExampleUrl"), new BrowsersConfig { AutoOpenSeconds = 0 });
            target = (FrameworkElement)picker.FindName("BtnFavorite");
            preview = (FrameworkElement)picker.Content;
            picker.Content = null;
            preview.Width = 440;
            picker.Close();
            AutomationProperties.SetName(preview, Loc.T("Discovery_PickerPreview"));
        }
        target.BringIntoView();
        if (id == "O4") ShowHintOverlay(true);
        var root = (Grid)Content;
        _discoveryGuide = new DiscoveryGuide(target, DockPad.Views.DiscoveryPanel.StepLabel(id), ExplainDiscovery(id), CloseDiscoveryGuide,
            () => { CloseDiscoveryGuide(); DiscoveryService.Complete(id); SearchBox.Focus(); }, preview);
        Grid.SetRowSpan(_discoveryGuide, root.RowDefinitions.Count);
        Panel.SetZIndex(_discoveryGuide, 1000);
        root.Children.Add(_discoveryGuide);
        root.UpdateLayout();
        _discoveryGuide.Position();
        _discoveryGuide.Understood.Focus();
    }
    private string ExplainDiscovery(string id) => DockPad.Views.DiscoveryPanel.StepExplanation(id, TxtHotkey.Text,
        _triggerFirst == ModifierKeys.Control ? "Ctrl" : _triggerFirst.ToString(),
        _triggerSecond == ModifierKeys.Control ? "Ctrl" : _triggerSecond.ToString());

    private void CloseDiscoveryGuide()
    {
        if (_discoveryGuide == null) return;
        if (_discoveryGuide.Parent is Panel parent) parent.Children.Remove(_discoveryGuide);
        _discoveryGuide = null;
        HideHintOverlay();
        if (_discoveryReturnFocus is UIElement { IsVisible: true } element) element.Focus();
        _discoveryReturnFocus = null;
    }
}
