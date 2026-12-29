using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DockPad.Models;
using DockPad.Services;
using DockPad.Services.StreamDock;
using DockPad.Services.Usage;
using DockPad.Views;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;

namespace DockPad;

public partial class QuickAccessWindow : Window, IQuickAccessView
{
    /// <summary>
    /// Ce que la fenêtre sait faire, en commandes. Le XAML s'y lie ; le code-behind ne garde que les
    /// gestes qu'une fenêtre est seule à pouvoir faire — voir <see cref="QuickAccessCommands"/>.
    /// </summary>
    public QuickAccessCommands Commands { get; }
    private readonly Mue.UpdateService? _updates;
    public Mue.UpdateService Updates => _updates ?? Services.UpdateHost.DockPadUpdates.Service;
    public void ShowUpdates()
    {
        var dialog = Services.UpdateHost.DockPadUpdates.CreateDialog(Updates);
        dialog.Owner = this;
        dialog.ShowDialog();
    }

    /// <summary>
    /// Laquelle des deux grilles est affichée. Voir <see cref="TileModeState"/> : le mode Favoris
    /// est un détour, il se repose quand la fenêtre est rangée et rien n'est écrit sur le disque.
    /// </summary>
    private readonly TileModeState _mode = new();
    private readonly FolderMenuCache _folderMenu = new();
    public ShortcutLaunchState Launch { get; } = new();
    private readonly Func<ShortcutEntry, Task> _launch;

    /// <summary>Les deux fichiers de la grille affichée — tout passe par là, lecture et écriture.</summary>
    private TileFiles Files => TileStore.FilesFor(_mode.Target);

    /// <summary>
    /// Page Raccourcis ; le dock passe par ShowShortcutPageFromDock, jamais par Set directement.
    /// </summary>
    public ShortcutPageState ShortcutPage { get; }
    private int _pageFavorites = 0;

    /// <summary>
    /// La page affichée dans le mode courant ; les favoris gardent leur propre numéro.
    /// </summary>
    private int CurrentPage
    {
        get => _mode.IsFavorites ? _pageFavorites : ShortcutPage.Page;
        set
        {
            if (_mode.IsFavorites) _pageFavorites = value;
            else ShortcutPage.Set(value, PageChangeOrigin.DockPad);
        }
    }

    /// <summary>
    /// Relit le fichier des raccourcis depuis n’importe quel thread, sans toucher à l’état de la fenêtre.
    /// </summary>
    public IReadOnlyList<ShortcutEntry> ShortcutEntries() =>
        ShortcutService.Load(TileStore.FilesFor(TileTarget.Shortcuts).EntriesPath);

    /// <summary>
    /// Relit le fichier des pages depuis n’importe quel thread, sans toucher à l’état de la fenêtre.
    /// </summary>
    public IReadOnlyList<PageConfig> ShortcutPages() =>
        PageConfigService.Load(TileStore.FilesFor(TileTarget.Shortcuts).PagesPath);

    private IntPtr _hwnd;
    private Point _dragStartPoint;

    /// <summary>
    /// Verrou du déplacement des tuiles, posé au démarrage. Voir <see cref="TileLockState"/> : sans
    /// lui, un clic manqué de quelques pixels déplaçait la tuile qu'on voulait lancer.
    /// </summary>
    private readonly TileLockState _tileLock = new();
    private ShortcutEntry? _dragSource;
    private List<ShortcutEntry>? _dragEntries;

    private readonly TileHintOverlay _hintOverlay;
    private bool? _hintIsCtrl; // null = caché, true = premier trigger, false = second trigger
    private ModifierKeys _triggerFirst  = ModifierKeys.Control;
    private ModifierKeys _triggerSecond = ModifierKeys.Shift;

    private readonly UsageViewModel _usage;
    private readonly SystemLoadFeed _loadFeed;
    private readonly UsageBarViewModel _usageBar;
    private readonly Thickness _tilesBlockMargin;
    private readonly double _baseMinWidth;

    /// <summary>
    /// Position dont la largeur de la fenêtre porte la trace : le point de départ du prochain calcul de largeur.
    /// </summary>
    private UsagePlacement _widthPlacement = UsagePlacement.Bottom;

    /// <summary>
    /// Largeur que la fenêtre gagne à droite (la barre et l'écart entre tuiles, moins une marge extérieure), connue à la
    /// première mise en page.
    /// </summary>
    private double? _barAddedWidth;

    /// <summary>
    /// Place de la barre et de son écart à droite de la grille.
    /// </summary>
    private double _barReservedWidth;

    private bool _isLoadFeedRunning;

    public QuickAccessWindow() : this(new UsageViewModel(), new SystemLoadMonitor())
    {
    }

    /// <summary>
    /// Les relevés et la mesure de charge sont fournis par l'appelant : les tests et l'outil de capture n'interrogent
    /// ni les vrais fournisseurs ni le vrai processeur.
    /// </summary>
    public QuickAccessWindow(UsageViewModel usage, ISystemLoadMonitor loadMonitor, TimeProvider? time = null,
        Mue.UpdateService? updates = null, Func<ShortcutEntry, Task>? launch = null)
    {
        _updates = updates;
        _launch = launch ?? (entry => Task.Run(() => ShortcutLauncher.Launch(entry)));
        ShortcutPage = new ShortcutPageState(Dispatcher);
        InitializeComponent();
        _baseMinWidth = MinWidth;
        Loaded += (_, _) => { _ = _folderMenu.RefreshAsync(); };
        _hintOverlay = new TileHintOverlay(HintOverlay);

        Commands = new QuickAccessCommands(this);
        // La fenêtre est son propre contexte de liaison : « {Binding Commands.Refresh} » suffit
        // alors, là où un RelativeSource sur chaque bouton serait illisible. Le bandeau garde le
        // sien, qu'il pose lui-même.
        DataContext = this;

        // Le menu ☰ est un ContextMenu : il vit dans son propre arbre visuel et n'hérite donc de
        // rien. Sans cette ligne, ses dix commandes se lient à un contexte vide et le menu entier
        // devient cliquable et inerte, sans erreur de compilation ni exception.
        if (MenuButton.ContextMenu is { } menu) menu.DataContext = this;

        ApplyTileMode();   // avant PopulateGrid : c'est lui qui décide de quel fichier elle vient
        PopulateGrid();
        UpdateHotkeyDisplay();
        UpdateTriggerMods();
        ApplyTileLock();

        // La langue se change depuis les Options, qui sont modales : cette fenêtre est visible
        // derrière, et son contenu construit en code — badge de raccourci, infobulles de tuiles,
        // menus contextuels — ne se retraduit pas seul. Sans cet abonnement, annuler les Options
        // après avoir changé la langue laissait la grille dans l'ancienne indéfiniment, puisque le
        // chemin d'annulation ne rafraîchit rien.
        Loc.LanguageChanged += OnLanguageChanged;
        ShortcutPage.Changed += OnShortcutPageChanged;

        // Les gestionnaires de survol et de dépôt posent la couleur d'une tuile en VALEUR LOCALE
        // (btn.Background = …), et une valeur locale bat définitivement le style et son
        // DynamicResource : une tuile déjà survolée gardait l'ancienne couleur jusqu'au survol
        // suivant. Republier les cellules reconstruit les boutons, donc efface ces valeurs.
        ThemeService.ThemeChanged += OnThemeChanged;
        // ThemeService est statique : sans désabonnement, il garderait une référence sur la fenêtre
        // pour toute la vie du processus.
        Closed += (_, _) => DetachFromStatics();

        _usage = usage;
        _tilesBlockMargin = TilesBlock.Margin;
        UsageBanner.ViewModel = usage;
        // Les mesures sont publiées sur le thread de la fenêtre, comme les relevés.
        _loadFeed = new SystemLoadFeed(loadMonitor, time ?? TimeProvider.System, new DispatcherSynchronizationContext(Dispatcher));
        _usageBar = new UsageBarViewModel(usage, _loadFeed);
        UsageBar.ViewModel = _usageBar;
        UsageBar.SettingsRequested += (_, _) => ShowUsageConfig();
        // LayoutUpdated et non Loaded : la mise en page a lieu même quand la fenêtre n'est pas
        // affichée (l'outil de capture mesure et arrange son contenu hors écran), et Loaded ne
        // se déclenche jamais dans ce cas.
        EventHandler? align = null;
        align = (_, _) =>
        {
            if (ShortcutsGrid.ActualWidth <= 0) return;
            // Une tuile REELLE, cherchee dans l'arbre visuel : les enfants d'un ItemsControl sont
            // generes, on ne les prend plus directement dans une collection Children.
            if (FirstTile() is not { } tile || tile.ActualHeight <= 0) return;

            // Dimensions prises sur la grille et sur une tuile réelle, pas recopiées depuis le
            // style : une seule source de vérité, qui suit automatiquement un changement de taille
            // de tuile. La largeur retire les marges horizontales d'une tuile, sinon le bandeau
            // dépasse de 5 px de chaque côté — la grille mesure les boîtes de mise en page, pas les
            // bords visibles.
            UsageBanner.Width = ShortcutsGrid.ActualWidth - (tile.Margin.Left + tile.Margin.Right);
            UsageBanner.Height = tile.ActualHeight;
            LayoutUpdated -= align;   // se désabonner évite la boucle : poser la taille relance un passage
        };
        LayoutUpdated += align;

        // La config adoptée par le modèle est celle du démarrage : sans elle la barre attendrait le premier relevé.
        _usage.ApplyConfig();
        _usage.PropertyChanged += OnUsageChanged;
        UsageConfigService.Changed += OnUsageConfigChanged;
        UsageConfigService.AutoChosen += OnUsageAutoChosen;
        LayoutUpdated += (_, _) => SyncUsageBarGeometry();
        ApplyUsagePlacement();

        // Un glissement de la poignée est diagonal : WPF repasse SizeToContent en Manual et la
        // hauteur reste figée à ce que l'utilisateur a lâché — éventuellement sous la taille du
        // contenu, sans barre de défilement pour le rattraper puisque toutes les lignes sont en
        // Auto. On rend la hauteur au contenu ; la largeur, elle, reste libre.
        SizeChanged += (_, _) =>
        {
            if (SizeToContent != SizeToContent.Height) SizeToContent = SizeToContent.Height;
        };
        // Un seul point de branchement pour le bandeau : l'état d'affichage réel de la fenêtre.
        // Brancher chaque Show()/Hide() du code laisserait passer les prochains appels ajoutés.
        IsVisibleChanged += (_, _) => SyncWindowActivity();
        StateChanged += (_, _) => SyncWindowActivity();
        InitializeDiscovery();
    }

    /// <summary>
    /// Le bandeau, exposé pour l'outil de capture : celui-ci doit substituer un ViewModel de
    /// démonstration avant tout affichage, sinon la capture embarquerait la consommation réelle de
    /// l'utilisateur. Les champs nommés en XAML sont internes, donc invisibles depuis l'outil.
    /// </summary>
    public UsagePanel UsageBannerPanel => UsageBanner;

    /// <summary>
    /// La barre à droite, exposée pour la même raison : l'outil de capture lui donne un flux de charge déjà rempli.
    /// </summary>
    public UsageBar UsageBarPanel => UsageBar;

    /// <summary>
    /// Rend les abonnements aux événements statiques et arrête les mesures de charge : sans cela ces événements
    /// garderaient la fenêtre vivante, et lui parleraient depuis un autre thread.
    /// </summary>
    internal void DetachFromStatics()
    {
        DetachDiscovery();
        Loc.LanguageChanged -= OnLanguageChanged;
        ShortcutPage.Changed -= OnShortcutPageChanged;
        ThemeService.ThemeChanged -= OnThemeChanged;
        UsageConfigService.Changed -= OnUsageConfigChanged;
        UsageConfigService.AutoChosen -= OnUsageAutoChosen;
        _usage.PropertyChanged -= OnUsageChanged;
        _usageBar.Dispose();
        _loadFeed.Stop();
    }

    /// <summary>
    /// Le suivi de la config Usage IA, qui peut changer pendant que la fenêtre Usage IA reste ouverte : la fenêtre
    /// relit sans lire les fournisseurs, puis applique la position.
    /// </summary>
    private void OnUsageConfigChanged() => Dispatcher.BeginInvoke(() =>
    {
        _usage.ApplyConfig();
        ApplyUsagePlacement();
        RefreshDiscovery();
        if (IsVisible && UsageConfigService.Load().Enabled && UsageConfigService.Load().Providers.Any(p => p.Detected)) DiscoveryService.Complete("O11");
    });

    /// <summary>
    /// Le choix explicite de « Auto » dans la fenêtre Usage IA : il lève la suspension même quand la config dit déjà Auto.
    /// </summary>
    private void OnUsageAutoChosen() => Dispatcher.BeginInvoke(() => _usage.ChooseAuto());

    /// <summary>
    /// Un relevé adopte la config du fichier : une modification faite hors de la fenêtre Usage IA est vue aussi.
    /// </summary>
    private void OnUsageChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(UsageViewModel.Snapshots)) ApplyUsagePlacement();
    }

    /// <summary>
    /// Met la fenêtre d'accord avec la config adoptée : bandeau ou barre, largeur, pagination, mesures de charge.
    /// </summary>
    /// <remarks>
    /// La barre est visible dès que Usage IA est activé et la position à droite, quelles que soient les données.
    /// Idempotent : un relevé comme un changement de config peuvent l'appeler.
    /// </remarks>
    private void ApplyUsagePlacement()
    {
        var config = _usage.Config;
        var isBarShown = config.Enabled && config.Placement == UsagePlacement.Right;

        UsageBar.Visibility = isBarShown ? Visibility.Visible : Visibility.Collapsed;
        UsageBanner.IsFolded = config.Placement == UsagePlacement.Right;
        ApplyBarWidth(isBarShown ? UsagePlacement.Right : UsagePlacement.Bottom);
        SyncLoadFeed();
    }

    /// <summary>
    /// La fenêtre gagne la barre et son écart, moins une marge extérieure, en passant à droite, et les perd en revenant en
    /// bas. La grille est centrée sur la largeur moins la barre, et la pagination reçoit la même marge.
    /// </summary>
    private void ApplyBarWidth(UsagePlacement placement)
    {
        if (_barAddedWidth == null || placement == _widthPlacement) return;

        var added = _barAddedWidth.Value;
        var (width, minWidth) = UsageBarLayout.Apply(_widthPlacement, placement, Width, MinWidth, added);
        MinWidth = minWidth;
        Width = width;
        _widthPlacement = placement;

        // La grille garde à sa droite la place entière de la barre et de son écart, même quand la fenêtre en gagne moins.
        var addedRight = placement == UsagePlacement.Right ? _barReservedWidth : 0;
        TilesBlock.Margin = new Thickness(_discoveryReserved ? 16 : _tilesBlockMargin.Left, _tilesBlockMargin.Top,
            (_discoveryReserved ? 16 : _tilesBlockMargin.Right) + addedRight, _tilesBlockMargin.Bottom);
    }

    private void SyncFooterPagination()
    {
        if (ShortcutsGrid.ActualWidth <= 0 || FooterLayout.ActualWidth <= 0) return;
        // Centre sous les tuiles tant que la place le permet ; les badges bornent la zone de défilement.
        var available = FooterLayout.ColumnDefinitions[1].ActualWidth;
        var width = Math.Min(PaginationBar.DesiredSize.Width + AddPageButton.DesiredSize.Width, Math.Max(0, available - 16));
        var center = ShortcutsGrid.TranslatePoint(new Point(ShortcutsGrid.ActualWidth / 2, 0), FooterLayout).X
            - FooterLayout.ColumnDefinitions[0].ActualWidth;
        var left = Math.Clamp(center - width / 2, 8, Math.Max(8, available - width - 8));
        var margin = new Thickness(left, 0, 0, 0);
        if (PaginationLayout.Width != width) PaginationLayout.Width = width;
        if (PaginationLayout.Margin != margin) PaginationLayout.Margin = margin;
    }

    private void Pagination_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (PaginationHost.ScrollableWidth <= 0) return;
        // Trois boutons par cran, y compris avec une molette haute résolution.
        var step = AddPageButton.ActualWidth + AddPageButton.Margin.Left + AddPageButton.Margin.Right;
        PaginationHost.ScrollToHorizontalOffset(PaginationHost.HorizontalOffset - e.Delta / 120d * step * 3);
        e.Handled = true;
    }

    /// <summary>
    /// Cale la barre sur le bloc de tuiles, à chaque mise en page : haut et bas sur les bords visibles de la première
    /// et de la dernière rangée, à l'écart d'une tuile de la grille. Le bandeau du mode déplacement n'y entre pas, et un
    /// défilement de la grille ne l'entraîne pas.
    /// </summary>
    /// <remarks>
    /// Les valeurs ne sont posées que si elles changent : les poser relance un passage de mise en page.
    /// </remarks>
    private void SyncUsageBarGeometry()
    {
        SyncFooterPagination();
        if (ShortcutsGrid.ActualWidth <= 0 || TileAt(0) is not { } tile || tile.ActualHeight <= 0) return;

        var gap = tile.Margin.Left + tile.Margin.Right;
        var barWidth = tile.ActualWidth;
        var origin = ShortcutsGrid.TranslatePoint(new Point(0, 0), TilesRow);
        if (_barAddedWidth == null)
        {
            // La réservation dépend de la géométrie nominale, pas d'un premier Arrange :
            // ActualWidth peut encore porter l'ancienne largeur (panneau, chrome natif ou redimensionnement).
            var outerMargin = (_baseMinWidth - ShortcutsGrid.Width) / 2 + tile.Margin.Left;
            _barReservedWidth = barWidth + gap;
            _barAddedWidth = UsageBarLayout.AddedWidth(barWidth, gap, outerMargin);
            ApplyUsagePlacement();
        }
        if (UsageBar.Visibility != Visibility.Visible) return;

        var top = Math.Max(origin.Y + tile.Margin.Top, 0);
        var bottom = Math.Min(origin.Y + ShortcutsGrid.ActualHeight - tile.Margin.Bottom, TilesRow.ActualHeight);
        var left = origin.X + ShortcutsGrid.ActualWidth - tile.Margin.Right + gap;
        var height = Math.Max(bottom - top, 0);

        if (Math.Abs(UsageBar.Width - barWidth) > 0.5) UsageBar.Width = barWidth;
        if (Math.Abs(UsageBar.Height - height) > 0.5) UsageBar.Height = height;
        if (Math.Abs(UsageBar.Margin.Left - left) > 0.5 || Math.Abs(UsageBar.Margin.Top - top) > 0.5)
            UsageBar.Margin = new Thickness(left, top, 0, 0);
    }

    /// <summary>
    /// Démarre ou arrête les mesures de charge selon <see cref="UsageBarLayout.ShouldSampleLoad"/>.
    /// </summary>
    private void SyncLoadFeed()
    {
        var config = _usage.Config;
        var isWindowActive = IsVisible && WindowState != WindowState.Minimized;
        var shouldRun = UsageBarLayout.ShouldSampleLoad(isWindowActive, config.Enabled, config.Placement,
            config.ShowSystemLoad);
        if (shouldRun == _isLoadFeedRunning) return;

        _isLoadFeedRunning = shouldRun;
        if (shouldRun) _loadFeed.Start();
        else _loadFeed.Stop();
    }

    /// <summary>
    /// La fenêtre est-elle sous les yeux de l'utilisateur ? Le bandeau se met à jour ou se met au
    /// repos, et le verrou des tuiles se repose quand la fenêtre est rangée.
    /// </summary>
    /// <remarks>
    /// Un seul point pour les deux : DockPad passe l'essentiel de son temps dans la barre système,
    /// et cette question est posée par <c>IsVisibleChanged</c>, <c>StateChanged</c> et le raccourci
    /// global. Un rappel dans chaque <c>Hide()</c> se serait perdu au premier appel ajouté ensuite.
    /// </remarks>
    private void SyncWindowActivity()
    {
        if (IsVisible && WindowState != WindowState.Minimized)
        {
            UsageBanner.Start();
            if (UsageConfigService.Load().Enabled && UsageConfigService.Load().Providers.Any(p => p.Detected)) DiscoveryService.Complete("O11");
            SyncLoadFeed();
            return;
        }

        CancelMove();
        UsageBanner.Stop();
        SyncLoadFeed();
        // Ranger la fenêtre repose le verrou : on ne peut pas oublier de le refermer.
        _tileLock.Lock();
        ApplyTileLock();

        // Et repose le mode, pour la même raison : le mode Favoris est un détour, pas un état.
        // Le retrouver deux jours plus tard sans savoir pourquoi la grille a changé serait
        // déroutant. Rien ne se repeuple ici — la fenêtre n'est plus visible, PopulateGrid aura
        // lieu au prochain affichage par le chemin qui la remonte.
        if (_mode.IsFavorites)
        {
            _mode.Reset();
            ApplyTileMode();
            PopulateGrid();
        }
    }

    /// <summary>
    /// Retraduit ce que la fenêtre construit en code : les libellés liés par <c>{loc:T}</c> se
    /// mettent à jour seuls, pas les tuiles ni le badge de raccourci.
    /// </summary>
    private void OnThemeChanged() { CloseDiscoveryGuide(); PopulateGrid(); }

    /// <summary>
    /// Change la page Raccourcis sur le thread UI, sans afficher la fenêtre ni quitter les favoris.
    /// </summary>
    public void ShowShortcutPageFromDock(int page)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => ShowShortcutPageFromDock(page));
            return;
        }
        ShortcutPage.Set(page, PageChangeOrigin.StreamDock);
    }

    private void OnShortcutPageChanged(int page, PageChangeOrigin origin)
    {
        if (origin != PageChangeOrigin.StreamDock) return;
        if (!_mode.IsFavorites) PopulateGrid();
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        Launch.RefreshText();
        UpdateHotkeyDisplay();
        ApplyTileLock();
        ApplyTileMode();
        PopulateGrid();   // infobulles de tuiles et libellés de type
        TileEvents.RaiseGridChanged();
    }

    /// <summary>Reporte l'état du verrou sur le bouton de la toolbar.</summary>
    private void ApplyTileLock()
    {
        Resources["Cursor.GroupTitle"] = _tileLock.IsUnlocked ? Cursors.SizeAll : Cursors.Arrow;
        TileLockButton.Content = new DockPad.Controls.FaIcon { Kind = _tileLock.IsUnlocked ? DockPad.Controls.FaKind.Check : DockPad.Controls.FaKind.Lock };
        TileLockButton.ToolTip = _tileLock.Tooltip;
        // Le glyphe seul n'est pas lu par un lecteur d'ecran, et l'infobulle ne le supplee pas.
        System.Windows.Automation.AutomationProperties.SetName(TileLockButton, _tileLock.Tooltip);
        // Déverrouillé, le bouton passe en bleu accent : c'est un mode actif, il doit se voir depuis
        // l'autre bout de la fenêtre. Le Padding posé en XAML est une valeur locale, il survit au
        // changement de style.
        TileLockButton.Style = (Style)FindResource(_tileLock.IsUnlocked ? "PrimaryButton" : "SecondaryButton");
    }
    // ── IQuickAccessView : ce que les commandes demandent a la fenetre ────────────
    //
    // Ouvrir un dialogue veut dire un Owner, se reduire veut dire une fenetre : ces gestes ne
    // peuvent pas quitter la vue. Tout le reste — quoi faire, dans quel ordre, avec quel message —
    // vit dans QuickAccessCommands, ou il se teste.

    public void ShowContextMenuManager() => new ContextMenuManagerWindow().Show();

    public void ShowPresets() => new PresetsDialog { Owner = this }.ShowDialog();

    public void ShowBrowsers() => new BrowserConfigDialog { Owner = this }.ShowDialog();
    public void ShowTerminals() => new TerminalConfigDialog { Owner = this }.ShowDialog();

    public void ShowMcpConfig() => new McpConfigDialog { Owner = this }.ShowDialog();

    public void ShowSecretSettings() => new SettingsDialog(SettingsTab.Secrets) { Owner = this }.ShowDialog();

    /// <summary>
    /// Rafraîchit le cache local de la CLI Bitwarden.
    /// </summary>
    /// <remarks>
    /// Passe par la façade : c'est la fenêtre du dossier <c>Secrets/</c> qui recueille le mot de
    /// passe maître, jamais celle-ci. Ce point d'entrée est déclaré dans
    /// <c>SecretBoundaryGuardTests</c> — l'y ajouter était un geste délibéré.
    /// </remarks>
    public void SyncVault() => Secrets.SecretInjection.SyncVault(this);

    public void ShowUsageConfig()
    {
        new UsageConfigDialog { Owner = this }.ShowDialog();
        // Les réglages sont écrits au fil des clics : le bandeau doit relire en sortant.
        _ = UsageBanner.ViewModel?.RefreshAsync();
    }

    public void ShowSettings()
    {
        if (new SettingsDialog { Owner = this }.ShowDialog() != true) return;

        // Le raccourci global a pu changer : le réenregistrer, et remettre l'affichage d'accord.
        UnregisterHotkey();
        RegisterHotkey();
        UpdateHotkeyDisplay();
        UpdateTriggerMods();
    }

    /// <summary>Reporte le mode affiché sur le bouton de la toolbar.</summary>
    /// <remarks>
    /// Même patron que <see cref="ApplyTileLock"/>, y compris le nom d'accessibilité : le bouton
    /// n'a qu'un glyphe, et un lecteur d'écran annoncerait sinon « bouton » sans plus. Ni infobulle
    /// ni nom ne peuvent venir d'un <c>{loc:T}</c> en XAML — cette affectation est une valeur
    /// locale, elle remplacerait la liaison dès l'initialisation.
    /// </remarks>
    private void ApplyTileMode()
    {
        var favorites = _mode.IsFavorites;
        FavoritesStar.Regular = !favorites;
        FavoritesStar.SetResourceReference(TextBlock.ForegroundProperty, favorites ? "Brush.FavoriteGold" : "Brush.TextSubtle");
        TileModeButton.FontWeight = favorites ? FontWeights.SemiBold : FontWeights.Normal;
        ShortcutsModeButton.FontWeight = favorites ? FontWeights.Normal : FontWeights.SemiBold;
        TileModeButton.SetResourceReference(Control.ForegroundProperty, favorites ? "Brush.FavoriteText" : "Brush.TextSubtle");
        ShortcutsModeButton.SetResourceReference(Control.ForegroundProperty, favorites ? "Brush.TextSubtle" : "Brush.AccentText");
        TileModeButton.SetResourceReference(Control.BackgroundProperty, favorites ? "Brush.AccentSoft" : "Brush.Surface");
        ShortcutsModeButton.SetResourceReference(Control.BackgroundProperty, favorites ? "Brush.Surface" : "Brush.AccentSoft");
        TileModeButton.SetResourceReference(Control.BorderBrushProperty, favorites ? "Brush.Accent" : "Brush.Surface");
        ShortcutsModeButton.SetResourceReference(Control.BorderBrushProperty, favorites ? "Brush.Surface" : "Brush.Accent");
        TileModeButton.BorderThickness = ShortcutsModeButton.BorderThickness = new Thickness(1);
        SearchPlaceholder.Text = Loc.T(favorites ? "Grid_SearchFavorites" : "Grid_SearchShortcuts");
        System.Windows.Automation.AutomationProperties.SetName(SearchBox, SearchPlaceholder.Text);
        System.Windows.Automation.AutomationProperties.SetName(TileModeButton, Loc.T("Grid_Favorites"));
        System.Windows.Automation.AutomationProperties.SetName(ShortcutsModeButton, Loc.T("Grid_Shortcuts"));
    }

    public System.Windows.Input.ICommand ShortcutsModeCommand => new RelayCommand(() => { if (_mode.IsFavorites) ToggleTileMode(); });
    public System.Windows.Input.ICommand FavoritesModeCommand => new RelayCommand(() => { if (!_mode.IsFavorites) ToggleTileMode(); });

    public void ToggleTileMode()
    {
        ClearSearch();   // la recherche filtre le mode courant : ses résultats ne valent plus rien
        CancelMove();
        _mode.Toggle();
        ApplyTileMode();
        PopulateGrid();
    }

    public void ToggleTileLock()
    {
        _tileLock.Toggle();
        ApplyTileLock();
    }

    public void Minimize() => WindowState = WindowState.Minimized;

    public void HideToTray()
    {
        ClearSearch();
        Hide();
    }

    public void Quit()
    {
        if (!AppDialog.Confirm(Loc.T("Quick_ConfirmQuit"), Loc.T("Quick_Menu_Quit"), this)) return;

        App.Exit();
    }

    /// <summary>
    /// Ouvre un chemin avec l'application par défaut. Le dossier est créé au besoin : le profil peut
    /// ne pas exister au tout premier lancement, et l'Explorateur afficherait une erreur.
    /// </summary>
    /// <summary>
    /// Ouvre le fichier de la grille affichée dans l'éditeur associé.
    /// </summary>
    /// <remarks>
    /// <b>Le fichier est créé s'il manque.</b> <see cref="OpenPath"/> ne crée que le dossier, donc
    /// « ✎ Modifier » levait une <c>Win32Exception</c> sur une configuration jamais écrite — cas
    /// normal des favoris, qui commencent vides.
    /// </remarks>
    public void OpenCurrentConfig()
    {
        var path = Files.EntriesPath;
        if (!File.Exists(path)) ShortcutService.Save([], path);
        OpenPath(path);
    }

    public void OpenPath(string path)
    {
        if (Path.GetExtension(path).Length == 0) Directory.CreateDirectory(path);
        else Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        Process.Start(new ProcessStartInfo(path)
        {
            UseShellExecute = true,
            WorkingDirectory = LaunchWorkingDirectory.For(preferredDirectory: Directory.Exists(path) ? path : null),
        });
    }

    public void ShowInfo(string message) => AppDialog.Info(message, owner: this);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _hwnd = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(_hwnd)?.AddHook(WndProc);
        RegisterHotkey();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!App.IsExiting)
        {
            e.Cancel = true;
            ClearSearch();
            Hide();
            return;
        }
        UnregisterHotkey();
        base.OnClosing(e);
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        Dispatcher.BeginInvoke(() => SearchBox.Focus());
    }

    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseDown(e);
        var source = e.OriginalSource as DependencyObject;
        bool isInsideSearch = IsDescendant(source, SearchBox) || IsDescendant(source, SearchResults);
        if (SearchPopup.IsOpen && !isInsideSearch)
            SearchPopup.IsOpen = false;
    }

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        CloseDiscoveryGuide();
        if (_hintIsCtrl != null) { _hintIsCtrl = null; HideHintOverlay(); }
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (_discoveryGuide != null)
        {
            if (e.Key == Key.Escape) { CloseDiscoveryGuide(); e.Handled = true; }
            return;
        }

        // Avant l'overlay : Ctrl seul l'a peut-être ouvert, et Ctrl + Tab ne doit pas laisser la touche à un focus.
        var step = UsageBarShortcut.Handles(e.Key, Keyboard.Modifiers, _usage.Config.Enabled, _usage.Config.Placement,
            _usage.EligibleIds.Count, SearchBox.Text.Length == 0, _moveSource is not null, _dragSource is not null);
        if (step != null)
        {
            if (_hintIsCtrl != null) { _hintIsCtrl = null; HideHintOverlay(); }
            _usageBar.Cycle(step.Value);
            e.Handled = true;
            return;
        }

        if (_moveSource is not null)
        {
            if (e.Key == Key.Escape) { CancelMove(); PopulateGrid(); e.Handled = true; return; }
            if (e.Key is Key.Left or Key.Right && Keyboard.Modifiers == ModifierKeys.None)
            { GoToAdjacentPage(e.Key == Key.Right ? 1 : -1); e.Handled = true; return; }
            // Garder la navigation Tab/Entrée vers les cases, mais suspendre les lancements par numéro.
            if (e.Key != Key.Tab && e.Key != Key.Enter && e.Key != Key.Space) e.Handled = true;
            return;
        }

        if (SearchBox.Text.Length > 0)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                if (!e.IsRepeat) ExecuteSelectedSearchResult();
            }
            return;
        }

        // Premier trigger seul → overlay gauche
        if (IsAloneModifier(e, _triggerFirst) && _hintIsCtrl != true)
        {
            _hintIsCtrl = true;
            ShowHintOverlay(isCtrl: true);
            return;
        }

        // Second trigger seul → overlay droite
        if (IsAloneModifier(e, _triggerSecond) && _hintIsCtrl != false)
        {
            _hintIsCtrl = false;
            ShowHintOverlay(isCtrl: false);
            return;
        }

        // Avec le trigger Alt, les touches arrivent en Key.System (SystemKey = vraie touche)
        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        // Premier trigger + touche (0-9, ↑, ↓) → exécuter gauche
        if (IsModHeld(_triggerFirst) && !IsModHeld(_triggerSecond) &&
            GetHintKey(key) is int n1)
        {
            e.Handled = true;
            _hintIsCtrl = null;
            HideHintOverlay();
            ExecuteByHintKey(n1, isCtrl: true);
            return;
        }

        // Second trigger + touche (0-9, ↑, ↓) → exécuter droite
        if (IsModHeld(_triggerSecond) && !IsModHeld(_triggerFirst) &&
            GetHintKey(key) is int n2)
        {
            e.Handled = true;
            _hintIsCtrl = null;
            HideHintOverlay();
            ExecuteByHintKey(n2, isCtrl: false);
            return;
        }

        // Flèches ← / → seules → page précédente / suivante
        if (Keyboard.Modifiers == ModifierKeys.None && key is Key.Left or Key.Right)
        {
            e.Handled = true;
            GoToAdjacentPage(key == Key.Right ? 1 : -1);
        }
    }

    private void GoToAdjacentPage(int delta)
    {
        // Même règle d'affichage que UpdatePagination : pages avec contenu ou config
        var all       = ShortcutService.Load(Files.EntriesPath);
        var configs   = PageConfigService.Load(Files.PagesPath);
        int maxUsed   = all.Count     > 0 ? all.Max(s => s.Page)      : -1;
        int maxConfig = configs.Count > 0 ? configs.Max(p => p.Index) : -1;
        int lastShown = Math.Max(Math.Max(maxUsed, maxConfig), CurrentPage);

        int target = CurrentPage + delta;
        if (target < 0 || target > lastShown) return; // pas de bouclage aux extrémités
        GoToPage(target);
    }

    protected override void OnPreviewKeyUp(KeyEventArgs e)
    {
        base.OnPreviewKeyUp(e);
        if (_discoveryGuide != null) return;
        if (_hintIsCtrl == null) return;

        if (IsModifierReleased(e, _triggerFirst) || IsModifierReleased(e, _triggerSecond))
        {
            _hintIsCtrl = null;
            HideHintOverlay();
        }
    }

    private static string? GetIconInitialDir(string iconPath, string? iconProfilePath)
    {
        if (!string.IsNullOrEmpty(iconPath))
        {
            var dir = Path.GetDirectoryName(iconPath);
            if (Directory.Exists(dir)) return dir;
        }
        var profileAbs = IconStoreService.ResolveProfilePath(iconProfilePath);
        if (!string.IsNullOrEmpty(profileAbs))
        {
            var dir = Path.GetDirectoryName(profileAbs);
            if (Directory.Exists(dir)) return dir;
        }
        return null;
    }

    private static bool IsDescendant(DependencyObject? child, DependencyObject parent)
    {
        while (child != null)
        {
            if (child == parent) return true;
            child = VisualTreeHelper.GetParent(child);
        }
        return false;
    }

    private void RegisterHotkey()
    {
        var (mods, key) = SettingsService.LoadHotkey();
        HotkeyService.RegisterHotKey(_hwnd, HotkeyService.HotkeyId, mods | HotkeyService.MOD_NOREPEAT, key);
    }

    private void UnregisterHotkey()
    {
        HotkeyService.UnregisterHotKey(_hwnd, HotkeyService.HotkeyId);
    }

    /// <summary>
    /// Met la fenêtre sous les yeux de l'utilisateur, d'où que vienne la demande.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Deux chemins y mènent : le <b>raccourci global</b>, et un <b>second lancement</b> de
    /// l'exécutable relayé par le tube. Un seul point, parce que ce sont exactement les mêmes cinq
    /// gestes — et parce qu'un troisième appelant ajouté plus tard doit hériter des quatre pièges
    /// ci-dessous sans avoir à les redécouvrir.
    /// </para>
    /// <para>
    /// <b>Le rafraîchissement est explicite.</b> Si la fenêtre était déjà visible, ni
    /// <c>WindowState</c> ni <c>Show()</c> ne changent quoi que ce soit, donc ni
    /// <c>StateChanged</c> ni <c>IsVisibleChanged</c> ne se déclenchent — le bandeau resterait tel
    /// quel, sans lecture ni sablier, alors que passer au premier plan est justement le moment où
    /// l'on veut des chiffres à jour.
    /// </para>
    /// </remarks>
    public void BringToFront()
    {
        WindowState = WindowState.Normal;
        Show();
        Activate();
        SyncWindowActivity();
        Dispatcher.BeginInvoke(() => SearchBox.Focus());
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        // WM_KEYDOWN / WM_SYSKEYDOWN : mémorise le flag "touche étendue" (bit 24 du lParam).
        // Les vraies flèches sont étendues ; les mêmes VK émis par le pavé numérique
        // (Shift+chiffre ou NumLock off) ne le sont pas — WPF ne l'expose pas dans KeyEventArgs.
        if (msg == HotkeyService.WM_HOTKEY && wParam.ToInt32() == HotkeyService.HotkeyId)
        {
            BringToFront();
            DiscoveryService.Complete("O1");
            handled = true;
        }
        return IntPtr.Zero;
    }

    private void Menu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.ContextMenu is ContextMenu menu)
        {
            menu.PlacementTarget = btn;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            menu.IsOpen = true;
        }
    }
    private void UpdateHotkeyDisplay()
    {
        var (mods, vk) = SettingsService.LoadHotkey();
        var parts = new List<string>();
        if ((mods & HotkeyService.MOD_CONTROL) != 0) parts.Add("Ctrl");
        if ((mods & HotkeyService.MOD_ALT)     != 0) parts.Add("Alt");
        if ((mods & HotkeyService.MOD_SHIFT)   != 0) parts.Add("Shift");
        if ((mods & HotkeyService.MOD_WIN)     != 0) parts.Add("Win");

        parts.Add(HotkeyService.KeyName(vk));

        TxtHotkey.Text = string.Join(" + ", parts);
    }
    /// <summary>
    /// Recharge les vingt-quatre cases de la page courante.
    /// </summary>
    /// <remarks>
    /// La grille est décrite en XAML : ici on ne fabrique plus de boutons, on fournit des données.
    /// Le gabarit et le sélecteur font le reste.
    /// </remarks>
    private void PopulateGrid()
    {
        var all = ShortcutService.Load(Files.EntriesPath);
        UpdatePagination(all);

        var onPage = all.Where(s => s.Page == CurrentPage).ToList();
        var cells = new List<TileCell>(ShortcutActionService.GridRows * ShortcutActionService.GridCols);

        for (int row = 0; row < ShortcutActionService.GridRows; row++)
        {
            for (int col = 0; col < ShortcutActionService.GridCols; col++)
            {
                var entry = onPage.FirstOrDefault(s => s.Row == row && s.Col == col);
                cells.Add(entry?.IsGroup == true ? GroupCell(entry) : entry is { Name.Length: > 0 }
                    ? Occupied(entry) : new TileCell { Page = CurrentPage, Row = row, Col = col });
            }
        }

        MarkMoveTargets(cells, all);
        ShortcutsGrid.ItemsSource = cells;
    }

    private static TileCell Occupied(ShortcutEntry entry) => new()
    {
        Page = entry.Page,
        Slot = entry.Slot,
        Row = entry.Row,
        Col = entry.Col,
        Entry = entry,
        Icon = IconStoreService.LoadImage(
            IconStoreService.ResolveProfilePath(entry.IconProfilePath) ?? entry.IconPath),
        Tooltip = $"[{TypeLabel(entry.Type)}] {entry.Command}",
        Band = EntryBandBrush(entry),
    };

    /// <summary>Cellule portée par un contrôle du gabarit, ou <c>null</c> si l'objet n'en vient pas.</summary>
    private static TileCell? CellOf(object sender) =>
        (sender as FrameworkElement)?.DataContext as TileCell;

    private void UpdatePagination(List<ShortcutEntry> all)
    {
        PaginationBar.Children.Clear();

        var configs     = PageConfigService.Load(Files.PagesPath);
        int maxUsed     = all.Count     > 0 ? all.Max(s => s.Page)      : -1;
        int maxConfig   = configs.Count > 0 ? configs.Max(p => p.Index) : -1;
        // Uniquement les pages avec contenu + la page courante si elle est plus loin
        int lastShown   = Math.Max(Math.Max(maxUsed, maxConfig), CurrentPage);

        for (int p = 0; p <= lastShown; p++)
        {
            int page   = p;
            var config = configs.FirstOrDefault(c => c.Index == page);
            bool active = page == CurrentPage;

            var btn = BuildPageButton(page, config, active, lastShown);
            if (active) btn.Loaded += (_, _) => btn.BringIntoView();
            btn.Click += (_, _) => GoToPage(page);
            PaginationBar.Children.Add(btn);
        }
    }

    private void AddPage_Click(object sender, RoutedEventArgs e)
    {
        var result = PageActionService.Add(files: Files);
        if (!result.Ok) { AppDialog.Error(result.Error!, owner: this); return; }
        GoToPage(PageConfigService.Load(Files.PagesPath).Max(p => p.Index));
        TileEvents.RaiseGridChanged();
    }

    private Button BuildPageButton(int page, PageConfig? config, bool active, int lastShown)
    {
        var src = IconStoreService.LoadImage(IconStoreService.ResolvePageIconPath(config));
        object content = src != null
            ? (object)new Image { Source = src, Width = 18, Height = 18, Stretch = Stretch.Uniform }
            : (page + 1).ToString();

        var btn = new Button
        {
            Content = content,
            Style   = (Style)FindResource(active ? "PageButtonActive" : "PageButton"),
            ToolTip = Loc.F("Quick_Page", page + 1),
        };

        var menu = new ContextMenu();

        if (config != null && (!string.IsNullOrEmpty(config.IconPath) || !string.IsNullOrEmpty(config.IconProfilePath)))
        {
            var removeIcon = new MenuItem { Icon = new DockPad.Controls.FaIcon { Kind = DockPad.Controls.FaKind.Trash }, Header = Loc.T("Quick_Page_RemoveIcon") };
            removeIcon.Click += (_, _) => ClearPageIcon(page);
            menu.Items.Add(removeIcon);
        }
        var changeIcon = new MenuItem { Icon = new DockPad.Controls.FaIcon { Kind = DockPad.Controls.FaKind.Image }, Header = Loc.T("Quick_Page_ChangeIcon") };
        changeIcon.Click += (_, _) => ChangePageIcon(page);
        menu.Items.Add(changeIcon);

        menu.Items.Add(new Separator());

        var moveLeft = new MenuItem { Icon = new DockPad.Controls.FaIcon { Kind = DockPad.Controls.FaKind.ArrowLeft }, Header = Loc.T("Quick_Page_MoveLeft"), IsEnabled = page > 0 };
        moveLeft.Click += (_, _) => MovePage(page, page - 1);
        menu.Items.Add(moveLeft);

        var moveRight = new MenuItem { Icon = new DockPad.Controls.FaIcon { Kind = DockPad.Controls.FaKind.ArrowRight }, Header = Loc.T("Quick_Page_MoveRight"), IsEnabled = page < lastShown };
        moveRight.Click += (_, _) => MovePage(page, page + 1);
        menu.Items.Add(moveRight);

        menu.Items.Add(new Separator());

        var deletePage = new MenuItem { Icon = new DockPad.Controls.FaIcon { Kind = DockPad.Controls.FaKind.Trash }, Header = Loc.T("Quick_Page_Delete") };
        deletePage.Click += (_, _) => DeletePage(page);
        menu.Items.Add(deletePage);

        btn.ContextMenu = menu;
        return btn;
    }

    private void GoToPage(int page)
    {
        CurrentPage = page;
        PopulateGrid();
    }

    private void ChangePageIcon(int pageIndex)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title  = Loc.T("Quick_Page_PickIcon"),
            Filter = Loc.T("Shortcut_PickIcon_Filter"),
        };
        var configs = PageConfigService.Load(Files.PagesPath);
        var current = configs.FirstOrDefault(p => p.Index == pageIndex);
        var initDir = current != null ? GetIconInitialDir(current.IconPath, current.IconProfilePath) : null;
        if (initDir != null) dlg.InitialDirectory = initDir;

        if (dlg.ShowDialog() != true) return;

        var r = PageActionService.Update(pageIndex, iconProvided: true, dlg.FileName, null, Files);
        if (!r.Ok) { AppDialog.Error(r.Error!, owner: this); return; }
        PopulateGrid();
        TileEvents.RaiseGridChanged();
    }

    private void ClearPageIcon(int pageIndex)
    {
        var r = PageActionService.Update(pageIndex, iconProvided: true, null, null, Files);
        if (!r.Ok) return;
        PopulateGrid();
        TileEvents.RaiseGridChanged();
    }

    private void MovePage(int fromIndex, int toIndex)
    {
        var r = PageActionService.Update(fromIndex, iconProvided: false, null, newIndex: toIndex, files: Files);
        if (!r.Ok) { AppDialog.Error(r.Error!, owner: this); return; }

        if      (CurrentPage == fromIndex) CurrentPage = toIndex;
        else if (CurrentPage == toIndex)   CurrentPage = fromIndex;

        PopulateGrid();
        TileEvents.RaiseGridChanged();
    }

    private void DeletePage(int pageIndex)
    {
        var shortcuts    = ShortcutService.Load(Files.EntriesPath);
        int entryCount   = shortcuts.Count(s => s.Page == pageIndex);
        string msg = entryCount > 0
            ? Loc.F("Quick_Page_ConfirmDelete", pageIndex + 1, entryCount)
            : Loc.F("Quick_Page_ConfirmDeleteEmpty", pageIndex + 1);

        if (!AppDialog.Confirm(msg, Loc.T("Quick_Page_Delete"), this, destructive: true))
            return;

        var r = PageActionService.Delete(pageIndex, Files);
        if (!r.Ok) { AppDialog.Error(r.Error!, owner: this); return; }

        var all = ShortcutService.Load(Files.EntriesPath);
        int newMax = all.Count > 0 ? all.Max(s => s.Page) : 0;
        CurrentPage = Math.Min(CurrentPage > pageIndex ? CurrentPage - 1 : CurrentPage, newMax);

        PopulateGrid();
        TileEvents.RaiseGridChanged();
    }

    /// <summary>
    /// Construit le menu d'une tuile <b>à l'ouverture</b>.
    /// </summary>
    /// <remarks>
    /// Il était fabriqué pour les vingt-quatre cases à chaque peuplement de la grille — donc à
    /// chaque changement de page et de langue — y compris la lecture du registre que fait
    /// <see cref="BuildFolderContextMenuSection"/> pour chaque tuile de dossier. Différé, ce travail
    /// n'a lieu que sur la tuile qu'on ouvre.
    /// </remarks>
    private void Tile_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (sender is not Button button || CellOf(sender)?.Entry is not { } entry) return;
        if (button.ContextMenu is not { } menu) return;

        menu.Items.Clear();

        AppendTileMenuTitle(menu, entry.Name);
        var changeIcon = new MenuItem { Icon = new DockPad.Controls.FaIcon { Kind = DockPad.Controls.FaKind.Image }, Header = Loc.T("Quick_Tile_ChangeIcon") };
        changeIcon.Click += (_, _) => ChangeIcon(entry);
        var edit = new MenuItem { Icon = new DockPad.Controls.FaIcon { Kind = DockPad.Controls.FaKind.Pen }, Header = Loc.T("Quick_Tile_Edit") };
        edit.Click += async (_, _) => await EditTile(entry);
        var duplicate = new MenuItem { Icon = new DockPad.Controls.FaIcon { Kind = DockPad.Controls.FaKind.Copy }, Header = Loc.T("Quick_Tile_Duplicate") };
        duplicate.Click += (_, _) => DuplicateTile(entry);
        var delete = new MenuItem { Icon = new DockPad.Controls.FaIcon { Kind = DockPad.Controls.FaKind.Trash }, Header = Loc.T("Quick_Tile_Delete") };
        delete.Click += (_, _) => DeleteTile(entry);

        menu.Items.Add(changeIcon);
        menu.Items.Add(new Separator());
        menu.Items.Add(edit);
        menu.Items.Add(duplicate);
        menu.Items.Add(BuildMoveToPageMenu(entry));

        // Vers l'AUTRE grille. Le libellé nomme la destination et non l'action : « déplacer vers
        // l'autre grille » obligerait à se rappeler dans laquelle on est.
        var toOther = new MenuItem
        {
            Icon = new DockPad.Controls.FaIcon { Kind = _mode.IsFavorites ? DockPad.Controls.FaKind.Grid : DockPad.Controls.FaKind.Star }, Header = Loc.T(_mode.IsFavorites ? "Quick_Tile_MoveToShortcuts" : "Quick_Tile_MoveToFavorites"),
        };
        toOther.Click += (_, _) => TransferTile(entry);
        menu.Items.Add(toOther);

        if (entry.Type == ShortcutType.OpenFolder)
            BuildFolderContextMenuSection(menu, entry.Command);

        menu.Items.Add(new Separator());
        menu.Items.Add(delete);
        AppendGroupMenu(menu, CellOf(sender)!);
    }

    /// <summary>Menu d'une case libre : ajouter, à l'endroit où l'on a cliqué.</summary>
    private void EmptyTile_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (sender is not Button button || CellOf(sender) is not { } cell) return;
        if (button.ContextMenu is not { } menu) return;

        menu.Items.Clear();

        var add = new MenuItem { Icon = new DockPad.Controls.FaIcon { Kind = DockPad.Controls.FaKind.Plus }, Header = Loc.T("Quick_Tile_Add") };
        add.Click += async (_, _) => await AddTile(cell.Row, cell.Col, cell.Slot);
        menu.Items.Add(add);
        AppendGroupMenu(menu, cell);
    }

    /// <summary>
    /// Ajoute une tuile.
    /// </summary>
    /// <remarks>
    /// Asynchrone parce qu'une tuile web sans icône déclenche un téléchargement : quelques
    /// centaines de millisecondes d'ordinaire, cinq secondes au pire si le réseau ne répond pas.
    /// Bloquer le thread d'interface pendant ce temps figerait la grille.
    /// </remarks>
    private async Task AddTile(int row, int col, int? slot = null)
    {
        var dlg = new NewTileDialog(row: row, col: col) { Owner = this };
        if (dlg.ShowDialog() != true) return;

        var item = new ShortcutAddItem
        {
            Name = dlg.Entry.Name, Type = dlg.Entry.Type, Command = dlg.Entry.Command,
            Page = CurrentPage, Row = dlg.Entry.Row, Col = dlg.Entry.Col,
            Color = dlg.Entry.Color ?? "",
            IconPath = string.IsNullOrEmpty(dlg.Entry.IconPath) ? null : dlg.Entry.IconPath,
            Terminal = dlg.Entry.Terminal, ProcessSwitch = dlg.Entry.ProcessSwitch,
        };
        var r = slot is { } childSlot
            ? await ShortcutActionService.AddInGroupAsync(item, childSlot, Files)
            : await ShortcutActionService.AddAsync([item], Files);
        if (!r.Ok) { AppDialog.Error(r.Error!, owner: this); return; }
        DiscoveryService.Complete("O2");
        PopulateGrid();
        TileEvents.RaiseGridChanged();
    }

    private async Task EditTile(ShortcutEntry entry)
    {
        var dlg = new ShortcutDialog(entry) { Owner = this };
        if (dlg.ShowDialog() != true) return;

        var r = await ShortcutActionService.UpdateAsync(entry.Page, entry.Row, entry.Col, new ShortcutUpdate
        {
            Name = dlg.Entry.Name, Type = dlg.Entry.Type, Command = dlg.Entry.Command,
            IconPath = dlg.Entry.IconPath, Terminal = dlg.Entry.Terminal, ProcessSwitch = dlg.Entry.ProcessSwitch,
            Color = dlg.Entry.Color ?? "",
        }, Files, entry.Slot);
        if (!r.Ok) { AppDialog.Error(r.Error!, owner: this); return; }
        PopulateGrid();
        TileEvents.RaiseGridChanged();
    }

    private void DuplicateTile(ShortcutEntry entry)
    {
        var r = ShortcutActionService.Duplicate(entry.Page, entry.Row, entry.Col, Files, entry.Slot);
        if (!r.Ok) { AppDialog.Info(r.Error!, "Dupliquer", this); return; }
        PopulateGrid();
        TileEvents.RaiseGridChanged();
    }

    private MenuItem BuildMoveToPageMenu(ShortcutEntry entry)
    {
        var moveMenu = new MenuItem { Icon = new DockPad.Controls.FaIcon { Kind = DockPad.Controls.FaKind.Move }, Header = Loc.T("Quick_Tile_MoveToPage") };

        var all     = ShortcutService.Load(Files.EntriesPath);
        var configs = PageConfigService.Load(Files.PagesPath);
        int maxUsed   = all.Count     > 0 ? all.Max(s => s.Page)      : -1;
        int maxConfig = configs.Count > 0 ? configs.Max(p => p.Index) : -1;
        int lastPage  = Math.Max(maxUsed, maxConfig) + 1; // inclut une page vide

        for (int p = 0; p <= lastPage; p++)
        {
            if (p == CurrentPage) continue; // pas la page courante

            int targetPage = p;
            var config     = configs.FirstOrDefault(c => c.Index == p);
            bool hasFreeSlot = !all.Any(s => s.Page == p && s.Row == entry.Row && s.Col == entry.Col);

            // Construire le header avec icône si disponible
            object header;
            if (config != null && (!string.IsNullOrEmpty(config.IconPath) || !string.IsNullOrEmpty(config.IconProfilePath)))
            {
                string iconDisp2 = !string.IsNullOrEmpty(config.IconPath) && File.Exists(config.IconPath)
                    ? config.IconPath
                    : IconStoreService.ResolveProfilePath(config.IconProfilePath) ?? "";
                var src = IconStoreService.LoadImage(iconDisp2);
                if (src != null)
                {
                    var sp = new StackPanel { Orientation = Orientation.Horizontal };
                    sp.Children.Add(new Image { Source = src, Width = 14, Height = 14,
                        Stretch = Stretch.Uniform, Margin = new Thickness(0, 0, 6, 0) });
                    sp.Children.Add(new TextBlock { Text = Loc.F("Quick_Page", p + 1) });
                    header = sp;
                }
                else header = Loc.F("Quick_Page", p + 1);
            }
            else header = Loc.F("Quick_Page", p + 1);

            var item = new MenuItem { Header = header };

            // Page pleine = toutes les cases occupées
            var occupiedOnPage = all.Where(s => s.Page == targetPage).Select(s => (s.Row, s.Col)).ToHashSet();
            bool pageFull = Enumerable.Range(0, ShortcutActionService.GridRows).SelectMany(r => Enumerable.Range(0, ShortcutActionService.GridCols).Select(c => (r, c)))
                                      .All(cell => occupiedOnPage.Contains(cell));
            if (pageFull)
            {
                item.IsEnabled = false;
                item.ToolTip   = Loc.T("Quick_Page_Full");
            }
            else
            {
                item.Click += (_, _) => MoveTileToPage(entry, targetPage);
            }

            moveMenu.Items.Add(item);
        }

        if (moveMenu.Items.Count == 0)
            moveMenu.IsEnabled = false;

        return moveMenu;
    }

    /// <summary>
    /// Envoie la tuile dans l'autre grille : raccourcis ↔ favoris.
    /// </summary>
    /// <remarks>
    /// Rien d'asynchrone, contrairement à l'ajout : l'entrée voyage entière avec son
    /// <c>IconProfilePath</c>, et le store d'icônes est commun aux deux grilles — il n'y a aucune
    /// icône à retélécharger.
    /// </remarks>
    private void TransferTile(ShortcutEntry entry)
    {
        var other = _mode.IsFavorites ? TileTarget.Shortcuts : TileTarget.Favorites;

        var r = ShortcutActionService.Transfer(entry.Page, entry.Row, entry.Col,
                                               Files, TileStore.FilesFor(other), entry.Slot);
        if (!r.Ok) { AppDialog.Error(r.Error!, owner: this); return; }

        // On reste sur la grille de départ : la tuile disparaît sous les yeux, ce qui EST le
        // retour d'information. Basculer de mode déplacerait l'utilisateur sans qu'il l'ait
        // demandé, et lui ferait perdre la page où il était.
        PopulateGrid();
        TileEvents.RaiseGridChanged();
    }

    private void MoveTileToPage(ShortcutEntry entry, int targetPage)
    {
        var r = ShortcutActionService.Move(entry.Page, entry.Row, entry.Col, targetPage, files: Files, slot: entry.Slot);
        if (!r.Ok) { AppDialog.Error(r.Error!, owner: this); return; }
        PopulateGrid();
        TileEvents.RaiseGridChanged();
    }

    private void BuildFolderContextMenuSection(ContextMenu menu, string folderPath)
    {
        IReadOnlyList<FolderMenuEntry> entries;
        try { entries = _folderMenu.ReadyEntries ?? FolderMenuCache.LoadEntries(); }
        // Le menu courant garde son instantané ; le suivant verra aussi les changements faits hors de DockPad.
        finally { _ = _folderMenu.RefreshAsync(); }

        if (entries.Count == 0) return;

        menu.Items.Add(new Separator());

        foreach (var e in entries)
        {
            var item = new MenuItem { Header = e.DisplayName };

            var icon = e.Icon;
            if (icon != null)
                item.Icon = new Image { Source = icon, Width = 16, Height = 16, Stretch = Stretch.Uniform };

            // Substitue %V par le chemin du dossier (déjà entre guillemets dans la commande)
            string cmd = e.Command.Replace("%V", folderPath);
            item.Click += (_, _) =>
            {
                try
                {
                    ShortcutLauncher.RunCommandLine(cmd, folderPath);
                }
                catch (Exception ex)
                {
                    Services.LogService.Error(ex, $"Exécution d'une entrée du menu contextuel dossier : {cmd}");
                    AppDialog.Error(Loc.F("Quick_RunError", ex.Message), owner: this);
                }
            };
            menu.Items.Add(item);
        }
    }

    private void DeleteTile(ShortcutEntry entry)
    {
        if (!AppDialog.Confirm(Loc.F("Quick_Tile_ConfirmDelete", entry.Name), Loc.T("Quick_Tile_Delete"), this, destructive: true)) return;

        var result = ShortcutActionService.Delete(entry.Page, entry.Row, entry.Col, Files, entry.Slot);
        PopulateGrid();
        if (result.Ok) TileEvents.RaiseGridChanged();
    }

    private void Tile_Click(object sender, RoutedEventArgs e)
    {
        if (CellOf(sender) is not { } cell || CompleteMove(cell) || cell.Entry is not { } entry) return;
        ExecuteEntry(entry);
    }

    private void ExecuteEntry(ShortcutEntry entry)
    {
        if (entry.IsGroup) { OpenGroupLauncher(entry); return; }
        LaunchEntry(entry);
    }

    public void RunFromDock(ShortcutEntry entry)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => RunFromDock(entry));
            return;
        }
        if (entry.IsGroup)
        {
            LogService.Info("Groupe ignoré lors du lancement depuis le Stream Dock.");
            return;
        }
        LaunchEntry(entry);
    }

    private async void LaunchEntry(ShortcutEntry entry, bool fromKeyboard = false)
    {
        bool succeeded = await Launch.RunAsync(entry, LaunchWithFeedbackAsync);
        if (succeeded && fromKeyboard) DiscoveryService.Complete("O4");
        bool isWindowAvailable = IsVisible && WindowState != WindowState.Minimized;
        bool needsDialog = !succeeded && !isWindowAvailable;
        if (needsDialog && Launch.Error is { } error)
            AppDialog.Error(Loc.F("Quick_RunError", error.Message));
    }

    private async Task LaunchWithFeedbackAsync(ShortcutEntry entry)
    {
        // Rendre le feedback avant le shell/WMI ; la durée minimale rend aussi les lancements rapides perceptibles.
        await Dispatcher.Yield(DispatcherPriority.Background);
        await Task.WhenAll(_launch(entry), Task.Delay(TimeSpan.FromMilliseconds(200)));
    }

    private static string TypeLabel(ShortcutType t) => t switch
    {
        ShortcutType.OpenFolder      => Loc.T("Type_Folder"),
        ShortcutType.OpenUrl         => Loc.T("Type_Browser"),
        ShortcutType.OpenTerminal    => Loc.T("Type_Terminal"),
        ShortcutType.SwitchToProcess => Loc.T("Type_Process"),
        _                            => Loc.T("Type_Command"),
    };

    /// <summary>
    /// Fond d'une tuile au repos.
    /// </summary>
    /// <remarks>
    /// Propriété et non champ : un <c>static readonly</c> résout la palette une fois pour toutes,
    /// et la tuile repeinte au départ de la souris resterait blanche après un passage en thème
    /// sombre. Le coût d'un <c>FindResource</c> par sortie de souris est nul.
    /// </remarks>
    private static Brush TileDefaultBackground => Palette("Brush.SurfaceCard");

    private void TileHover_Enter(object sender, MouseEventArgs e)
    {
        if (sender is not Button { DataContext: TileCell { Entry: { } entry } } btn) return;
        // Le choix de bande ne recolore ni le fond de survol ni le contour.
        var band = TypeBandBrush(entry.Type);
        btn.Background   = HoverBrushes.TryGetValue(band, out var hover) ? hover : btn.Background;
        btn.BorderBrush  = band;
    }

    private void TileHover_Leave(object sender, MouseEventArgs e)
    {
        if (sender is not Button btn) return;
        btn.Background  = TileDefaultBackground;
        btn.BorderBrush = DefaultBorder;
    }

    // Gelées : une Freezable gelée est moins chère à l'usage, partageable entre threads, et ne
    // peut plus être modifiée par accident depuis un autre point du code.
    private static readonly SolidColorBrush BandRunCommand      = Frozen(0xA8, 0xCC, 0xEA); // bleu pastel
    private static readonly SolidColorBrush BandOpenFolder      = Frozen(0xF5, 0xCC, 0x80); // ambre pastel
    private static readonly SolidColorBrush BandOpenUrl         = Frozen(0x92, 0xC6, 0x90); // vert pastel
    private static readonly SolidColorBrush BandOpenTerminal    = Frozen(0xC4, 0xAD, 0xE0); // violet pastel
    private static readonly SolidColorBrush BandSwitchToProcess = Frozen(0xF4, 0xA4, 0xA4); // rouge pastel

    /// <summary>Brosse pleine et gelée, à partir de composantes RVB.</summary>
    private static SolidColorBrush Frozen(byte r, byte g, byte b) => Frozen(Color.FromRgb(r, g, b));

    private static SolidColorBrush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    /// <summary>
    /// Fond de survol d'une tuile : la couleur de sa bande, très diluée.
    /// </summary>
    /// <remarks>
    /// Précalculé par type plutôt que fabriqué à chaque survol : le gestionnaire allouait une brosse
    /// non gelée à chaque passage de souris sur une tuile.
    /// </remarks>
    private static readonly Dictionary<SolidColorBrush, SolidColorBrush> HoverBrushes =
        new[] { BandRunCommand, BandOpenFolder, BandOpenUrl, BandOpenTerminal, BandSwitchToProcess }
            .ToDictionary(b => b, b => Frozen(Color.FromArgb(60, b.Color.R, b.Color.G, b.Color.B)));


    private static SolidColorBrush EntryBandBrush(ShortcutEntry entry) =>
        entry.Color is { } color && TileGroupService.IsValidColor(color)
            ? Frozen((Color)ColorConverter.ConvertFromString(color))
            : TypeBandBrush(entry.Type);

    internal static SolidColorBrush TypeBandBrush(ShortcutType t) => t switch
    {
        ShortcutType.OpenFolder      => BandOpenFolder,
        ShortcutType.OpenUrl         => BandOpenUrl,
        ShortcutType.OpenTerminal    => BandOpenTerminal,
        ShortcutType.SwitchToProcess => BandSwitchToProcess,
        _                            => BandRunCommand,
    };

    private void ChangeIcon(ShortcutEntry entry)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = Loc.T("Quick_Tile_PickIcon"),
            Filter = Loc.T("Shortcut_PickIcon_Filter")
        };

        var initDir = GetIconInitialDir(entry.IconPath, entry.IconProfilePath);
        if (initDir != null) dlg.InitialDirectory = initDir;

        if (dlg.ShowDialog() != true) return;

        string profilePath = IconStoreService.CopyToProfile(dlg.FileName) ?? "";

        entry.IconPath        = dlg.FileName;
        entry.IconProfilePath = profilePath;

        var all = ShortcutService.Load(Files.EntriesPath);
        var existing = TileGroupService.Get(all, TileAddress.Of(entry));
        if (existing != null)
        {
            existing.IconPath        = dlg.FileName;
            existing.IconProfilePath = profilePath;
        }
        ShortcutService.Save(all, Files.EntriesPath);

        // Le contenu du bouton est engendre par le gabarit : on ne va plus y chercher l'Image a
        // la main. Repeupler la grille republie la cellule, donc l'icone.
        PopulateGrid();
        TileEvents.RaiseGridChanged();
    }

    private void TileDrag_MouseDown(object sender, MouseButtonEventArgs e)
    {
        _dragStartPoint = e.GetPosition(null);
    }

    private void TileDrag_MouseMove(object sender, MouseEventArgs e)
    {
        // La seule porte que le verrou ferme : le glissement d'une tuile vers une autre. Le clic
        // simple continue de lancer l'action dans les deux états, et les dépôts venus de
        // l'Explorateur passent par TileDrop_Drop, qui n'est pas concerné.
        if (!_tileLock.IsUnlocked || _moveSource is not null) return;
        if (e.LeftButton != MouseButtonState.Pressed) return;
        if (sender is not Button dragBtn || CellOf(dragBtn)?.Entry is not { } entry) return;

        var pos  = e.GetPosition(null);
        var diff = _dragStartPoint - pos;
        if (Math.Abs(diff.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(diff.Y) < SystemParameters.MinimumVerticalDragDistance) return;

        _dragSource = entry;
        _dragEntries = ShortcutService.Load(Files.EntriesPath);
        try { DragDrop.DoDragDrop((Button)sender, entry, DragDropEffects.Move); }
        finally { _dragSource = null; _dragEntries = null; }
    }

    // Ces deux-la existent deja dans la palette d'App.xaml : les redeclarer en dur, c'etait deux
    // valeurs a changer au lieu d'une le jour ou l'accent bouge. Le type n'est charge qu'une fois
    // l'Application montee, FindResource est donc sur ici.
    // Mêmes raisons que TileDefaultBackground : lues à chaque usage pour suivre le thème.
    private static Brush DragOverBrush => Palette("Brush.Accent");
    private static Brush DefaultBorder => Palette("Brush.Border");

    private static Brush Palette(string key) => (Brush)Application.Current.FindResource(key);

    private void TileDrop_DragOver(object sender, DragEventArgs e)
    {
        if (_dragSource != null)
            e.Effects = CellOf(sender) is { } cell && TileGroupService.CanMove(
                _dragEntries ?? [], TileAddress.Of(_dragSource), _dragSource.IsGroup ? cell.Address.Root : cell.Address)
                ? DragDropEffects.Move : DragDropEffects.None;
        else if (IsExplorerDrop(e))
            e.Effects = DragDropEffects.Copy;
        else
            e.Effects = DragDropEffects.None;

        if (sender is Button btn)
        {
            btn.BorderBrush = e.Effects != DragDropEffects.None ? DragOverBrush : DefaultBorder;
            if (e.Effects != DragDropEffects.None && CellOf(btn)?.IsEmpty == true && DropSource(e) is { } source)
            {
                TileDropFeedback.SetLabel(btn, Loc.F("Grid_DropHint", TileCreation.IsUrl(source) ? TileCreation.GuessName(ShortcutType.OpenUrl, source) : DroppedShortcut.FolderName(source)));
                btn.SetResourceReference(BackgroundProperty, "Brush.AccentSoft"); btn.Opacity = 1;
                btn.IsHitTestVisible = true;
                if (btn.Content is StackPanel content && content.Children.OfType<TextBlock>().LastOrDefault() is { } hint) hint.Visibility = Visibility.Visible;
            }
        }
        e.Handled = true;
    }

    private void TileDrop_DragLeave(object sender, DragEventArgs e)
    {
        if (sender is Button btn) ClearDropFeedback(btn);
    }

    private void TileDrop_Drop(object sender, DragEventArgs e)
    {
        if (sender is Button b) ClearDropFeedback(b);
        if (sender is not Button targetBtn) return;

        // La position vient de la cellule : les boutons ne sont plus des enfants d'une Grid,
        // Grid.GetRow rendait donc 0 pour toutes les cases — tout depot atterrissait en (0,0).
        if (CellOf(targetBtn) is not { } cell) return;
        int targetRow = cell.Row;
        int targetCol = cell.Col;

        // Drop depuis l'Explorateur Windows
        if (_dragSource == null && e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files?.Length > 0)
            {
                if (Directory.Exists(files[0]))
                    CreateFolderShortcutFromDrop(files[0], targetRow, targetCol, cell.Slot);
                else if (Path.GetExtension(files[0]).Equals(".url", StringComparison.OrdinalIgnoreCase))
                    CreateUrlShortcutFromDrop(files[0], targetRow, targetCol, cell.Slot);
                else if (File.Exists(files[0]))
                    SaveDroppedEntry(new ShortcutEntry { Name = TileCreation.GuessName(ShortcutType.RunCommand, files[0]), Type = ShortcutType.RunCommand, Command = $"\"{files[0]}\"", IconPath = files[0], IconProfilePath = IconStoreService.CopyToProfile(files[0]) }, targetRow, targetCol, cell.Slot);
            }
            return;
        }

        if (_dragSource == null && DropSource(e) is { } url && TileCreation.TryUrl(url, out var uri))
        {
            SaveDroppedEntry(new ShortcutEntry { Name = TileCreation.GuessName(ShortcutType.OpenUrl, url), Type = ShortcutType.OpenUrl, Command = uri!.AbsoluteUri, IconProfilePath = EnsureDefaultBrowserIcon() }, targetRow, targetCol, cell.Slot);
            e.Handled = true;
            return;
        }

        // La même règle d'échange s'applique aux cases et aux sous-cases.
        if (_dragSource == null) return;
        e.Handled = true;
        var result = TileGroupService.Mutate(Files,
            all => TileGroupService.MoveCore(all, TileAddress.Of(_dragSource), _dragSource.IsGroup ? cell.Address.Root : cell.Address));
        if (!result.Ok) AppDialog.Info(result.Error!, owner: this);
        PopulateGrid();
        if (result.Ok) { DiscoveryService.Complete("O5"); TileEvents.RaiseGridChanged(); }
    }

    /// <summary>Le presse-papiers de glissement porte-t-il un dépôt dont on sait faire une tuile ?</summary>
    private static bool IsExplorerDrop(DragEventArgs e)
    {
        var source = DropSource(e);
        return source != null && (DroppedShortcut.IsAcceptable(source) || TileCreation.IsUrl(source));
    }

    private static string? DropSource(DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files) return files[0];
        if (e.Data.GetDataPresent(DataFormats.UnicodeText) && e.Data.GetData(DataFormats.UnicodeText) is string text && TileCreation.IsUrl(text)) return text.Trim();
        if (e.Data.GetDataPresent(DataFormats.Text) && e.Data.GetData(DataFormats.Text) is string plain && TileCreation.IsUrl(plain)) return plain.Trim();
        return null;
    }

    private static void ClearDropFeedback(Button button)
    {
        button.ClearValue(BorderBrushProperty); button.ClearValue(BackgroundProperty); button.ClearValue(OpacityProperty);
        TileDropFeedback.SetLabel(button, "");
        if (CellOf(button)?.IsEmpty == true && button.Content is StackPanel content && content.Children.OfType<TextBlock>().LastOrDefault() is { } hint) hint.ClearValue(VisibilityProperty);
    }

    private void CreateFolderShortcutFromDrop(string folderPath, int row, int col, int? slot = null)
    {
        var entry = new ShortcutEntry
        {
            Page            = CurrentPage,
            Row             = row,
            Col             = col,
            Name            = DroppedShortcut.FolderName(folderPath),
            Type            = ShortcutType.OpenFolder,
            Command         = folderPath,
            Color           = ShortcutColor.ForNewShortcut(ShortcutType.OpenFolder, folderPath),
            IconProfilePath = IconStoreService.StoreDefaultFolderIcon(),
        };

        SaveDroppedEntry(entry, row, col, slot);
    }

    private void CreateUrlShortcutFromDrop(string urlFilePath, int row, int col, int? slot = null)
    {
        // La lecture du format .url vit dans DroppedShortcut : null = pas d'URL, donc rien à créer.
        if (DroppedShortcut.FromUrlFile(urlFilePath) is not { } dropped) return;

        SaveDroppedEntry(new ShortcutEntry
        {
            Page            = CurrentPage,
            Row             = row,
            Col             = col,
            Name            = dropped.Name,
            Type            = ShortcutType.OpenUrl,
            Command         = dropped.Url,
            IconProfilePath = EnsureDefaultBrowserIcon(),
        }, row, col, slot);
    }

    private void SaveDroppedEntry(ShortcutEntry entry, int row, int col, int? slot = null)
    {
        var files = Files;
        var address = new TileAddress(CurrentPage, row, col, slot);
        var existing = TileGroupService.Get(ShortcutService.Load(files.EntriesPath), address);
        if (existing?.IsGroup == true) { AppDialog.Info(Loc.T("Group_EditChild"), owner: this); return; }
        if (existing is not null)
        {
            var dlg = new ShortcutDialog(entry, isNew: true) { Owner = this };
            if (dlg.ShowDialog() != true) return;
            entry = dlg.Entry;
        }
        var result = TileGroupService.Mutate(files, all =>
        {
            if (!TileGroupService.IsValidDestination(all, address) || TileGroupService.Get(all, address)?.IsGroup == true)
                return ActionResult.Fail(Loc.T("Group_InvalidDestination"));
            TileGroupService.Put(all, address, entry);
            return ActionResult.Success();
        });
        if (!result.Ok) AppDialog.Error(result.Error!, owner: this);
        PopulateGrid();
        if (result.Ok) { DiscoveryService.Complete("O2"); DiscoveryService.Complete("O3"); TileEvents.RaiseGridChanged(); }
    }

    private static string? EnsureDefaultBrowserIcon()
    {
        try
        {
            using var userChoice = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\http\UserChoice");
            var progId = userChoice?.GetValue("ProgId") as string;
            if (string.IsNullOrEmpty(progId)) return null;

            using var cmdKey = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(
                $@"{progId}\shell\open\command");
            var cmd = cmdKey?.GetValue(null) as string;
            if (string.IsNullOrEmpty(cmd)) return null;

            var exe = ShortcutLauncher.SplitCommand(cmd).FileName;
            return File.Exists(exe) ? IconStoreService.CopyToProfile(exe) : null;
        }
        catch (Exception ex) { Services.LogService.Warn(ex, "Détection de l'icône du navigateur par défaut"); return null; }
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    /// <summary>Resynchronise icônes + grille. Appelé par ↻ Actualiser et après chaque mutation MCP.</summary>
    public void RefreshGrid()
    {
        // Les DEUX grilles, pas seulement celle qu'on regarde : ↻ Actualiser annonce qu'il
        // resynchronise le store pour toutes les entrées existantes. Ne traiter que le mode
        // affiché laissait un favori sans icône jusqu'à ce qu'on pense à refaire le geste depuis
        // l'autre mode — et rien n'expliquait l'écart.
        foreach (var target in new[] { TileTarget.Shortcuts, TileTarget.Favorites })
            ResyncIcons(TileStore.FilesFor(target));

        PopulateGrid();
        TileEvents.RaiseGridChanged();
    }

    /// <summary>Remet le store d'icônes d'accord avec une grille, tuiles et pages.</summary>
    private static void ResyncIcons(TileFiles files)
    {
        var all = ShortcutService.Load(files.EntriesPath);
        if (IconStoreService.SyncAll(all))
            ShortcutService.Save(all, files.EntriesPath);

        var pages = PageConfigService.Load(files.PagesPath);
        if (IconStoreService.SyncAllPages(pages))
            PageConfigService.Save(pages, files.PagesPath);
    }
    // ── Triggers dynamiques ───────────────────────────────────────────────────

    /// <summary>
    /// Relit les modificateurs des deux moitiés. La décision appartient à
    /// <see cref="TileHintMap.ResolveTriggers"/> ; la fenêtre ne fait que lire les réglages.
    /// </summary>
    private void UpdateTriggerMods()
    {
        var (first, second) = SettingsService.LoadTriggerMods();
        var (mods, _) = SettingsService.LoadHotkey();

        (_triggerFirst, _triggerSecond) = TileHintMap.ResolveTriggers(first, second, mods);
    }

    // Vérifie si le modificateur est pressé seul (sans autre modificateur)
    private static bool IsAloneModifier(KeyEventArgs e, ModifierKeys mod) => mod switch
    {
        ModifierKeys.Control => e.Key is Key.LeftCtrl  or Key.RightCtrl  && Keyboard.Modifiers == ModifierKeys.Control,
        ModifierKeys.Shift   => e.Key is Key.LeftShift or Key.RightShift && Keyboard.Modifiers == ModifierKeys.Shift,
        ModifierKeys.Alt     => (e.Key == Key.System && e.SystemKey is Key.LeftAlt or Key.RightAlt)
                                && Keyboard.Modifiers == ModifierKeys.Alt,
        _ => false
    };

    private static bool IsModHeld(ModifierKeys mod) => (Keyboard.Modifiers & mod) != 0;

    private static bool IsModifierReleased(KeyEventArgs e, ModifierKeys mod) => mod switch
    {
        ModifierKeys.Control => e.Key is Key.LeftCtrl  or Key.RightCtrl,
        ModifierKeys.Shift   => e.Key is Key.LeftShift or Key.RightShift,
        ModifierKeys.Alt     => e.Key == Key.System && e.SystemKey is Key.LeftAlt or Key.RightAlt,
        _ => false
    };

    // ── Overlay raccourcis clavier ────────────────────────────────────────────

    // Mapping : 1-9 en lecture (gauche→droite, haut→bas) dans une zone 3×3 (rows 0-2) ;
    // ligne du bas (row 3) : 0, ↑ (keyNum 10), ↓ (keyNum 11)
    // Ctrl → cols 0-2 (gauche), Shift → cols 3-5 (droite)
    private void ShowHintOverlay(bool isCtrl) => _hintOverlay.Show(isCtrl);

    private void HideHintOverlay() => _hintOverlay.Hide();

    /// <summary>Premiere tuile reellement rendue, pour aligner le bandeau sur sa geometrie.</summary>
    private FrameworkElement? FirstTile() => TileAt(0);

    /// <summary>Tuile réellement rendue à cette case de la grille, ou null si elle n'existe pas encore.</summary>
    internal FrameworkElement? TileAt(int index)
    {
        if (ShortcutsGrid.Items.Count <= index) return null;

        return ShortcutsGrid.ItemContainerGenerator.ContainerFromIndex(index) is ContentPresenter presenter
               && VisualTreeHelper.GetChildrenCount(presenter) > 0
            ? VisualTreeHelper.GetChild(presenter, 0) as FrameworkElement
            : null;
    }

    private void ExecuteByHintKey(int keyNum, bool isCtrl)
    {
        var (row, col) = TileHintMap.CellFor(keyNum, isCtrl);
        var entry = ShortcutService.Load(Files.EntriesPath)
            .FirstOrDefault(s => s.Page == CurrentPage && s.Row == row && s.Col == col);
        if (entry != null)
        {
            if (entry.IsGroup) OpenGroupLauncher(entry);
            else LaunchEntry(entry, fromKeyboard: true);
        }
    }

    // Retourne 0-9 pour les chiffres, 10 pour ↑, 11 pour ↓, null sinon.
    /// <summary>
    /// Numéro de touche pour l'overlay. Le drapeau « touche étendue » se lit sur le message clavier
    /// EN COURS via <c>ComponentDispatcher.CurrentKeyboardMessage</c> — WPF ne l'expose pas dans
    /// <c>KeyEventArgs</c>, et un hook <c>WndProc</c> arrive trop tard. C'est la seule partie que la
    /// vue doit garder : la table, elle, vit dans <see cref="TileHintMap"/>.
    /// </summary>
    private static int? GetHintKey(Key key)
    {
        bool extended = (ComponentDispatcher.CurrentKeyboardMessage.lParam.ToInt64() & 0x0100_0000) != 0;
        return TileHintMap.KeyNumberFor(key, extended);
    }

    // ── Recherche ────────────────────────────────────────────────────────────

    private void ExecuteSelectedSearchResult()
    {
        int index = Math.Max(SearchResults.SelectedIndex, 0);
        if (SearchResults.Items.Count <= index) return;
        if (SearchResults.Items[index] is SearchResultItem result) ExecuteSearchResult(result);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        // La regle de filtrage vit dans ShortcutSearch ; la vue ne fait que charger les icones et
        // ouvrir le popup, ce qui la regarde.
        var results = ShortcutSearch.Filter(ShortcutService.Load(Files.EntriesPath), SearchBox.Text)
            .Select(s => new SearchResultItem(
                s, IconStoreService.LoadImage(IconStoreService.ResolveProfilePath(s.IconProfilePath) ?? s.IconPath)))
            .ToList();

        SearchResults.ItemsSource = results;
        SearchResults.SelectedIndex = results.Count > 0 ? 0 : -1;
        SearchPopup.IsOpen = results.Count > 0;
    }

    private void SearchBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Down when SearchPopup.IsOpen && SearchResults.Items.Count > 0:
                SearchResults.SelectedIndex = 0;
                (SearchResults.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem)?.Focus();
                e.Handled = true;
                break;
            case Key.Escape:
                ClearSearch();
                e.Handled = true;
                break;
        }
    }

    private void SearchResults_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                SearchBox.Focus();
                SearchBox.SelectAll();
                SearchPopup.IsOpen = false;
                e.Handled = true;
                break;
            case Key.Up when SearchResults.SelectedIndex <= 0:
                SearchBox.Focus();
                e.Handled = true;
                break;
            case Key.Back when SearchBox.Text.Length > 0:
                SearchBox.Text = SearchBox.Text[..^1];
                SearchBox.Focus();
                SearchBox.CaretIndex = SearchBox.Text.Length;
                e.Handled = true;
                break;
            case Key.Back:
                SearchBox.Focus();
                e.Handled = true;
                break;
        }
    }

    private void SearchResults_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var row = ItemsControl.ContainerFromElement(SearchResults, e.OriginalSource as DependencyObject) as ListBoxItem;
        if (row?.Content is not SearchResultItem item) return;
        e.Handled = true;
        ExecuteSearchResult(item);
    }

    private void ExecuteSearchResult(SearchResultItem result)
    {
        if (Launch.IsRunning) return;
        ClearSearch();
        ExecuteEntry(result.Entry);
    }

    private void ClearSearch()
    {
        SearchBox.Text = "";
        SearchPopup.IsOpen = false;
        if (_hintIsCtrl != null) { _hintIsCtrl = null; HideHintOverlay(); }
    }

    private sealed record SearchResultItem(ShortcutEntry Entry, BitmapSource? Icon)
    {
        public string TypeLabel => Entry.Type switch
        {
            ShortcutType.OpenFolder   => Loc.T("Type_Folder"),
            ShortcutType.OpenUrl      => Loc.T("Type_Url"),
            ShortcutType.OpenTerminal => Loc.T("Type_Terminal"),
            _                         => Loc.T("Type_Command"),
        };

        // Même table que les bandes de tuile, et non une copie : les deux doivent s'accorder, et
        // une propriété calculée allouait ici une brosse à chaque évaluation de liaison.
        public SolidColorBrush TypeBrush => TypeBandBrush(Entry.Type);
    }
}
