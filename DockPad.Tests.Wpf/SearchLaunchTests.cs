using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using DockPad.Models;
using DockPad.Services;
using DockPad.Services.Usage;

namespace DockPad.Tests;

/// <summary>
/// Routage réel des événements de recherche : popup fermée, sélection absente et clic dans les résultats.
/// Aucun programme externe n'est lancé ; le profil et les fournisseurs sont ceux du banc de test.
/// </summary>
public class SearchLaunchTests
{
    [Fact]
    public Task Entree_ApresFermetureDuPopup_ExecuteLePremierResultat() => WpfTestHost.Run(() =>
    {
        using var rig = new Rig();
        rig.Popup.IsOpen = false;

        rig.Enter(rig.Search);

        Assert.Empty(rig.Search.Text);
        rig.AssertOneLaunch();
    });

    [Fact]
    public Task Entree_DansLaListeSansSelection_ExecuteLePremierResultat() => WpfTestHost.Run(() =>
    {
        using var rig = new Rig();
        rig.Results.SelectedIndex = -1;

        rig.Enter(rig.Results);

        Assert.Empty(rig.Search.Text);
        rig.AssertOneLaunch();
    });

    [Fact]
    public Task ClicSurUnResultat_NeFermePasLePopupAvantLeRelachement() => WpfTestHost.Run(() =>
    {
        using var rig = new Rig();
        rig.Results.UpdateLayout();
        var row = Assert.IsType<ListBoxItem>(rig.Results.ItemContainerGenerator.ContainerFromIndex(0));

        row.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
            { RoutedEvent = Mouse.PreviewMouseDownEvent });

        Assert.True(rig.Popup.IsOpen);
    });

    [Fact]
    public Task Entree_DansLeChampSansSelection_ExecuteLePremierResultat() => WpfTestHost.Run(() =>
    {
        using var rig = new Rig();
        rig.Results.SelectedIndex = -1;

        rig.Enter(rig.Search);

        Assert.Empty(rig.Search.Text);
        rig.AssertOneLaunch();
    });

    [Fact]
    public Task DoubleClic_UnSeulLancementEtFeedbackPendantLAttente() => WpfTestHost.Run(() =>
    {
        using var rig = new Rig();
        var row = Assert.IsType<ListBoxItem>(rig.Results.ItemContainerGenerator.ContainerFromIndex(0));

        row.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
            { RoutedEvent = Mouse.PreviewMouseDownEvent });
        Assert.True(rig.Popup.IsOpen);
        row.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
            { RoutedEvent = Mouse.MouseDownEvent });
        row.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
            { RoutedEvent = Mouse.MouseUpEvent });
        rig.AssertOneLaunch();
        Assert.False(rig.Popup.IsOpen);
        Assert.True(rig.Window.Launch.IsRunning);
        var status = Assert.IsType<TextBlock>(rig.Window.FindName("LaunchStatus"));
        Assert.Contains("Recherche", status.Text);
        Assert.True(status.IsVisible);

        row.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
            { RoutedEvent = Mouse.PreviewMouseDownEvent });
        row.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
            { RoutedEvent = Mouse.MouseDownEvent });
        row.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
            { RoutedEvent = Mouse.MouseUpEvent });
        rig.Enter(rig.Search);
        rig.AssertOneLaunch();
    });

    [Fact]
    public Task ClicDansLaListeHorsResultat_NeLancePasLaSelection() => WpfTestHost.Run(() =>
    {
        using var rig = new Rig();

        rig.Results.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
            { RoutedEvent = Mouse.MouseUpEvent });

        Assert.Equal(0, rig.LaunchCount);
        Assert.False(rig.Window.Launch.IsRunning);
    });

    [Fact]
    public Task ResultatsRecalcules_EntreeLanceLaNouvelleSelection() => WpfTestHost.Run(() =>
    {
        using var rig = new Rig();
        ShortcutService.Save([new ShortcutEntry { Name = "Recherche suivante" }]);
        rig.Search.Text = "suivante";
        Assert.Equal(0, rig.Results.SelectedIndex);

        rig.Enter(rig.Search);

        WpfTestHost.Flush();
        Assert.Equal(1, rig.LaunchCount);
        Assert.Equal("Recherche suivante", rig.LaunchedName);
    });

    [Fact]
    public Task Entree_AvecLeFocusSurUneTuile_PrendLaRecherche() => WpfTestHost.Run(() =>
    {
        using var rig = new Rig();
        var tile = Assert.IsAssignableFrom<UIElement>(rig.Window.TileAt(0));

        rig.Enter(tile);

        rig.AssertOneLaunch();
        Assert.Empty(rig.Search.Text);
    });

    [Fact]
    public Task ClicSurUneTuile_PartageLeFeedbackEtLaGardeDeLancement() => WpfTestHost.Run(() =>
    {
        using var rig = new Rig();
        rig.Search.Text = "";
        var tile = Assert.IsType<Button>(rig.Window.TileAt(0));

        tile.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        tile.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        rig.AssertOneLaunch();
        Assert.True(rig.Window.Launch.IsRunning);
        Assert.Contains("Recherche", ((TextBlock)rig.Window.FindName("LaunchStatus")).Text);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task Feedback_RespecteLaPaletteEtAfficheLErreur(bool dark) => WpfTestHost.Run(() =>
    {
        bool originalTheme = ThemeService.CurrentIsDark;
        try
        {
            ThemeService.Apply(dark);
            using var rig = new Rig();
            rig.Search.Text = "";
            var status = Assert.IsType<TextBlock>(rig.Window.FindName("LaunchStatus"));
            var panel = Assert.IsType<Border>(status.Parent);
            var entry = new ShortcutEntry { Name = "Recherche" };
            var running = rig.Window.Launch.RunAsync(entry, _ => rig.Completion);
            WpfTestHost.Flush();

            Assert.True(status.IsVisible);
            Assert.Same(Application.Current.FindResource("Brush.AccentSoft"), panel.Background);
            Assert.Same(Application.Current.FindResource("Brush.AccentText"), status.Foreground);
            rig.Complete();
            WpfTestHost.PumpUntilCompleted(running);
            WpfTestHost.Flush();
            Assert.False(status.IsVisible);

            WpfTestHost.PumpUntilCompleted(rig.Window.Launch.RunAsync(entry,
                _ => Task.FromException(new InvalidOperationException("Indisponible"))));
            WpfTestHost.Flush();

            Assert.True(status.IsVisible);
            Assert.Contains("Indisponible", status.Text);
            Assert.Same(Application.Current.FindResource("Brush.DangerSurface"), panel.Background);
            Assert.Same(Application.Current.FindResource("Brush.Danger"), status.Foreground);
        }
        finally { ThemeService.Apply(originalTheme); }
    });

    private sealed class Rig : IDisposable
    {
        public QuickAccessWindow Window { get; }
        public TextBox Search => (TextBox)Window.FindName("SearchBox");
        public Popup Popup => (Popup)Window.FindName("SearchPopup");
        public ListBox Results => (ListBox)Window.FindName("SearchResults");
        public int LaunchCount { get; private set; }
        public string? LaunchedName { get; private set; }
        private readonly TaskCompletionSource _completion = new();
        public Task Completion => _completion.Task;
        public void Complete() => _completion.TrySetResult();
        // Le contenu garde son parent logique pour tester le tunnel Window, sans afficher ni démarrer la fenêtre.
        private readonly HwndSource _source = new(new HwndSourceParameters("Recherche")
            { Width = 950, Height = 650, PositionX = -10000, PositionY = -10000, WindowStyle = 0 });

        public Rig()
        {
            ShortcutService.Save([new ShortcutEntry { Name = "Recherche", Type = ShortcutType.SwitchToProcess }]);
            var usage = new UsageViewModel(new UsageService([]), () => new UsageConfig { Enabled = false });
            Window = new QuickAccessWindow(usage, new FakeSystemLoadMonitor(), launch: entry =>
            {
                LaunchCount++;
                LaunchedName = entry.Name;
                return _completion.Task;
            });
            _source.RootVisual = (Visual)Window.Content;
            Search.Text = "Recher";
            WpfTestHost.Flush();
            Assert.Single(Results.Items);
            Assert.True(Popup.IsOpen);
        }

        public void Enter(UIElement target) => target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,
            _source, Environment.TickCount, Key.Enter) { RoutedEvent = Keyboard.PreviewKeyDownEvent });

        public void AssertOneLaunch()
        {
            WpfTestHost.Flush();
            Assert.Equal(1, LaunchCount);
            Assert.Equal("Recherche", LaunchedName);
        }

        public void Dispose()
        {
            _completion.TrySetResult();
            var finished = new TaskCompletionSource();
            Window.Launch.PropertyChanged += (_, _) =>
            {
                if (!Window.Launch.IsRunning) finished.TrySetResult();
            };
            if (Window.Launch.IsRunning) WpfTestHost.PumpUntilCompleted(finished.Task);
            Popup.IsOpen = false;
            Window.DetachFromStatics();
            _source.RootVisual = null;
            _source.Dispose();
        }
    }
}
