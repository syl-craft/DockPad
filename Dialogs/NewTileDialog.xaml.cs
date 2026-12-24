using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DockPad.Models;
using DockPad.Services;
using Brush = System.Windows.Media.Brush;
using Button = System.Windows.Controls.Button;
using Clipboard = System.Windows.Clipboard;
using Image = System.Windows.Controls.Image;

namespace DockPad;

public partial class NewTileDialog : Window
{
    private ShortcutType? _manual;
    private bool _ready, _pick, _showError, _nameChosen, _settingName;
    private string? _color, _tabColor;
    private string _icon = "", _clipboard = "";
    private static readonly FaviconService Favicons = new();
    private System.Threading.CancellationTokenSource? _faviconRequest;
    private string? _faviconSource, _faviconPath;
    private readonly bool _allowNetworkPreview;
    private TerminalInfo? _terminal;
    private readonly int _row, _col;
    private readonly Func<string, bool> _directoryExists, _fileExists;
    public ShortcutEntry Entry { get; private set; } = new();
    public ShortcutType? DetectedType { get; private set; }
    public string? ValidationError { get; private set; }
    private sealed record WindowChoice(string Title, string Executable, string ProcessName, ImageSource? Icon);
    internal static readonly string[] TypeBrushes = ["Brush.Accent", "Brush.CreationFolder", "Brush.CreationWeb", "Brush.CreationTerminal", "Brush.CreationSwitch"];
    private static readonly DockPad.Controls.FaKind[] Glyphs = [DockPad.Controls.FaKind.Play, DockPad.Controls.FaKind.Folder,
        DockPad.Controls.FaKind.Globe, DockPad.Controls.FaKind.Terminal, DockPad.Controls.FaKind.Switch];
    private static string TypeLabel(ShortcutType type) => Loc.T(type switch {
        ShortcutType.OpenFolder => "Creation_TypeFolder", ShortcutType.OpenUrl => "Creation_TypeWeb",
        ShortcutType.OpenTerminal => "Creation_TypeTerminal", ShortcutType.SwitchToProcess => "Creation_TypeSwitch", _ => "Creation_TypeLaunch" });
    private static string TypeHeading(ShortcutType? type) => Loc.T(type switch {
        ShortcutType.OpenFolder => "Creation_HeadingFolder", ShortcutType.OpenUrl => "Creation_HeadingWeb",
        ShortcutType.OpenTerminal => "Creation_HeadingTerminal", ShortcutType.SwitchToProcess => "Creation_HeadingSwitch",
        ShortcutType.RunCommand => "Creation_HeadingLaunch", _ => "Creation_Title" });
    private static string ErrorMessage(string key) => Loc.T(key switch {
        "Creation_Required" => "Creation_Required", "Creation_FolderMissing" => "Creation_FolderMissing",
        "Creation_FileMissing" => "Creation_FileMissing", "Creation_InvalidUrl" => "Creation_InvalidUrl",
        "Creation_SelectWindow" => "Creation_SelectWindow", "Quick_NoTerminal" => "Quick_NoTerminal",
        "Shortcut_Err_BandColor" => "Shortcut_Err_BandColor", _ => "Shortcut_Err_NameRequired" });

    public NewTileDialog(int row = 0, int col = 0, string source = "", Func<string, bool>? directoryExists = null,
        Func<string, bool>? fileExists = null, bool readClipboard = true, bool allowNetworkPreview = true)
    {
        _row = row; _col = col;
        _allowNetworkPreview = allowNetworkPreview;
        _directoryExists = directoryExists ?? (path => Directory.Exists(Environment.ExpandEnvironmentVariables(path)));
        _fileExists = fileExists ?? (path => File.Exists(Environment.ExpandEnvironmentVariables(path)));
        InitializeComponent();
        _terminal = TerminalDetectionService.ResolveDefault();
        foreach (var type in Enum.GetValues<ShortcutType>())
        {
            var content = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var glyph = new DockPad.Controls.FaIcon { Kind = Glyphs[(int)type], FontSize = 18 };
            glyph.SetResourceReference(ForegroundProperty, "Brush.OnAccent");
            var badge = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(4), Child = glyph, SnapsToDevicePixels = true, UseLayoutRounding = true };
            badge.SetResourceReference(BackgroundProperty, TypeBrushes[(int)type]);
            content.Children.Add(badge);
            content.Children.Add(new TextBlock { Text = TypeLabel(type), FontSize = 12, Margin = new Thickness(0, 10, 0, 0), TextAlignment = TextAlignment.Center });
            var button = new Button { Content = content, Height = 84, Margin = new Thickness(0, 0, 6, 0), Padding = new Thickness(3), Style = (Style)FindResource("SecondaryButton"), BorderThickness = new Thickness(1) };
            button.SetResourceReference(BorderBrushProperty, "Brush.Border");
            button.SetResourceReference(BackgroundProperty, "Brush.SurfaceCard");
            button.Click += (_, _) => { _manual = type; _pick = false; _nameChosen = false; _color = null; _showError = false; if (type == ShortcutType.SwitchToProcess) LoadWindows(); Refresh(); };
            TypeCards.Children.Add(button);
        }
        FillSwatches(Colors, value => { _color = value; Refresh(); });
        FillSwatches(TabColors, value => { _tabColor = value; Refresh(); });
        if (readClipboard)
        {
            try { if (Clipboard.ContainsText()) _clipboard = Clipboard.GetText().Trim(); }
            catch (Exception ex) { LogService.Warn(ex, "Lecture du presse-papier pour la création de tuile"); }
        }
        _ready = true;
        SourceBox.Text = source;
        Refresh();
        Loaded += (_, _) => SourceBox.Focus();
        Loc.LanguageChanged += LanguageChanged;
        Closed += (_, _) => { Loc.LanguageChanged -= LanguageChanged; _faviconRequest?.Cancel(); _faviconRequest?.Dispose(); };
    }

    private void LanguageChanged(object? sender, EventArgs e) => Refresh();
    private void FillSwatches(Panel panel, Action<string> choose)
    {
        foreach (var key in TypeBrushes.Concat(new[] { "Brush.CreationTeal", "Brush.CreationOrange", "Brush.CreationPink", "Brush.CreationGray", "Brush.CreationNavy" }))
        {
            var button = new Button { Width = 24, Height = 24, Margin = new Thickness(0, 0, 6, 0), Padding = new Thickness(0), Tag = key, Style = (Style)FindResource("Swatch") };
            button.SetResourceReference(BackgroundProperty, key);
            button.ToolTip = Loc.T(key switch { "Brush.Accent" => "Creation_ColorBlue", "Brush.CreationFolder" => "Creation_ColorFolder", "Brush.CreationWeb" => "Creation_ColorWeb", "Brush.CreationTerminal" => "Creation_ColorTerminal", "Brush.CreationSwitch" => "Creation_ColorSwitch", "Brush.CreationTeal" => "Creation_ColorTeal", "Brush.CreationOrange" => "Creation_ColorOrange", "Brush.CreationPink" => "Creation_ColorPink", "Brush.CreationGray" => "Creation_ColorGray", _ => "Creation_ColorNavy" });
            System.Windows.Automation.AutomationProperties.SetName(button, button.ToolTip.ToString());
            button.Click += (_, _) => choose("#" + ((SolidColorBrush)FindResource(key)).Color.ToString()[3..]);
            panel.Children.Add(button);
        }
    }

    private ShortcutType? CurrentType => _manual ?? DetectedType;
    private void Refresh()
    {
        if (!_ready) return;
        var source = TileCreation.Clean(SourceBox.Text);
        DetectedType = TileCreation.Detect(SourceBox.Text, _directoryExists(source));
        var type = CurrentType;
        bool terminal = type == ShortcutType.OpenTerminal, windows = type == ShortcutType.SwitchToProcess;
        SourcePanel.Visibility = terminal || windows ? Visibility.Collapsed : Visibility.Visible;
        TerminalPanel.Visibility = terminal ? Visibility.Visible : Visibility.Collapsed;
        TabColorPanel.Visibility = TerminalPanel.Visibility;
        WindowsPanel.Visibility = windows ? Visibility.Visible : Visibility.Collapsed;
        CardsPanel.Visibility = type == null || _pick ? Visibility.Visible : Visibility.Collapsed;
        Customize.Visibility = type != null && !_pick ? Visibility.Visible : Visibility.Collapsed;
        BackButton.Visibility = _manual != null ? Visibility.Visible : Visibility.Collapsed;
        TypeChip.Visibility = type != null && _manual == null ? Visibility.Visible : Visibility.Collapsed;
        TypeChip.Content = type == null ? "" : new StackPanel { Orientation = Orientation.Horizontal, Children = { new TextBlock { Text = TypeLabel(type.Value) }, new DockPad.Controls.FaIcon { Kind = DockPad.Controls.FaKind.ChevronDown, FontSize = 10, Margin = new Thickness(8, 0, 0, 0) } } };
        TypeChip.SetResourceReference(BorderBrushProperty, type == null ? "Brush.Border" : TypeBrushes[(int)type]);
        Heading.Text = TypeHeading(type);
        Subtitle.Text = Loc.T(type == null ? "Creation_Intro" : terminal ? "Creation_TerminalHelp" : windows ? "Creation_WindowHelp" : "Creation_Guessed");
        TerminalChoice.Content = Loc.F("Creation_TerminalChoice", _terminal?.DisplayName ?? Loc.T("Shortcut_Terminal_None"));
        ClipboardButton.Visibility = source.Length == 0 && _manual == null && (TileCreation.IsPath(_clipboard) || TileCreation.IsUrl(_clipboard)) ? Visibility.Visible : Visibility.Collapsed;
        ClipboardLabel.Text = Loc.F("Creation_Paste", _clipboard);
        if (!_nameChosen)
        {
            _settingName = true;
            NameBox.Text = windows ? (OpenWindows.SelectedItem as WindowChoice)?.Title ?? "" : terminal
                ? (TerminalDirectory.Text.Length > 0 ? TileCreation.GuessName(ShortcutType.OpenFolder, TerminalDirectory.Text) : Loc.T("Creation_TypeTerminal"))
                : TileCreation.GuessName(type, SourceBox.Text);
            _settingName = false;
        }
        PreviewName.Text = string.IsNullOrWhiteSpace(NameBox.Text) ? Loc.T("Creation_Title") : NameBox.Text;
        var brush = _color != null && TileGroupService.IsValidColor(_color)
            ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(_color)) : (Brush)FindResource(type == null ? "Brush.Border" : TypeBrushes[(int)type]);
        PreviewBand.Background = brush;
        PreviewIconBackground.Background = brush;
        foreach (var swatch in Colors.Children.OfType<Button>())
            swatch.BorderBrush = Equals(((SolidColorBrush)FindResource(swatch.Tag)).Color, ((SolidColorBrush)brush).Color) ? (Brush)FindResource("Brush.Text") : System.Windows.Media.Brushes.Transparent;
        foreach (var swatch in TabColors.Children.OfType<Button>())
            swatch.BorderBrush = _tabColor == "#" + ((SolidColorBrush)FindResource(swatch.Tag)).Color.ToString()[3..] ? (Brush)FindResource("Brush.Text") : System.Windows.Media.Brushes.Transparent;
        PreviewGlyph.Kind = type == null ? DockPad.Controls.FaKind.Plus : Glyphs[(int)type];
        var iconPath = _icon.Length > 0 ? _icon : windows ? (OpenWindows.SelectedItem as WindowChoice)?.Executable : terminal ? _terminal?.ExePath : type == ShortcutType.RunCommand ? TileCreation.Executable(SourceBox.Text) : null;
        PreviewIcon.Source = windows && _icon.Length == 0 ? (OpenWindows.SelectedItem as WindowChoice)?.Icon : IconStoreService.LoadImage(iconPath);
        if (type == ShortcutType.OpenUrl && _icon.Length == 0)
        {
            if (_faviconSource == source) PreviewIcon.Source = IconStoreService.LoadImage(_faviconPath);
            else if (_allowNetworkPreview && TileCreation.IsUrl(source) && SettingsService.LoadAutoFavicon())
            {
                _faviconSource = source; _faviconPath = null;
                _faviconRequest?.Cancel(); _faviconRequest?.Dispose();
                _faviconRequest = new();
                _ = PreviewFaviconAsync(source, _faviconRequest.Token);
            }
        }
        if (type == ShortcutType.OpenFolder && _icon.Length == 0)
            PreviewIcon.Source = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/DockPad;component/Assets/folder.png"));
        PreviewGlyph.Visibility = PreviewIcon.Source == null ? Visibility.Visible : Visibility.Collapsed;
        ValidationError = TileCreation.Validate(type, SourceBox.Text, _directoryExists(source), _fileExists(TileCreation.Executable(SourceBox.Text)),
            TerminalDirectory.Text.Trim(), _directoryExists(TileCreation.Clean(TerminalDirectory.Text)), _terminal != null, OpenWindows.SelectedItem != null);
        if (_color != null && !TileGroupService.IsValidColor(_color)) ValidationError = "Shortcut_Err_BandColor";
        if (string.IsNullOrWhiteSpace(NameBox.Text) && type != null && ValidationError == null) ValidationError = "Shortcut_Err_NameRequired";
        ErrorText.Text = _showError && ValidationError != null ? ErrorMessage(ValidationError) : "";
        ErrorText.Visibility = ErrorText.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        SourceBox.SetResourceReference(BorderBrushProperty, ErrorText.Text.Length > 0 ? "Brush.Danger" : "Brush.BorderStrong");
        CreateButton.IsEnabled = ValidationError == null;
    }

    private async Task PreviewFaviconAsync(string source, System.Threading.CancellationToken token)
    {
        try
        {
            await Task.Delay(350, token);
            TileCreation.TryUrl(source, out var uri);
            var path = await Favicons.TryFetchIntoStoreAsync(uri!.AbsoluteUri, token);
            if (token.IsCancellationRequested || source != TileCreation.Clean(SourceBox.Text)) return;
            _faviconPath = IconStoreService.ResolveProfilePath(path);
            Refresh();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { LogService.Warn(ex, "Aperçu de l’icône du site"); }
    }

    private void Source_Changed(object sender, TextChangedEventArgs e) { _nameChosen = false; _pick = false; Refresh(); }
    private void Field_Changed(object sender, TextChangedEventArgs e) => Refresh();
    private void Field_Blur(object sender, RoutedEventArgs e) { _showError = true; Refresh(); }
    private void Name_Changed(object sender, TextChangedEventArgs e) { if (!_settingName) { _nameChosen = true; Refresh(); } }
    private void Color_Changed(object sender, TextChangedEventArgs e) { if (!_ready) return; _color = string.IsNullOrWhiteSpace(ColorBox.Text) ? null : ColorBox.Text.Trim(); Refresh(); }
    private void Window_Changed(object sender, SelectionChangedEventArgs e) => Refresh();
    private void ChooseType_Click(object sender, RoutedEventArgs e) { _pick = true; Refresh(); }
    private void Back_Click(object sender, RoutedEventArgs e)
    {
        _manual = null; _nameChosen = false; _color = null; _tabColor = null; _icon = ""; _showError = false;
        Customize.IsExpanded = false; TerminalDirectory.Text = ""; TerminalCommand.Text = ""; SourceBox.Text = "";
        _pick = true; Refresh();
    }
    private void Paste_Click(object sender, RoutedEventArgs e) => SourceBox.Text = _clipboard;
    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentType == ShortcutType.OpenFolder) { BrowseFolder(SourceBox); return; }
        var dialog = new Microsoft.Win32.OpenFileDialog();
        if (dialog.ShowDialog(this) == true) SourceBox.Text = dialog.FileName;
    }
    private void BrowseFolder(TextBox target)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog();
        if (dialog.ShowDialog(this) == true) target.Text = dialog.FolderName;
    }
    private void BrowseTerminal_Click(object sender, RoutedEventArgs e) => BrowseFolder(TerminalDirectory);
    private void TerminalChoice_Click(object sender, RoutedEventArgs e)
    {
        new TerminalConfigDialog { Owner = this }.ShowDialog();
        _terminal = TerminalDetectionService.ResolveDefault(); Refresh();
    }
    private void Icon_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = Loc.T("Shortcut_PickIcon_Filter") };
        if (dialog.ShowDialog(this) == true) { _icon = dialog.FileName; Refresh(); }
    }
    private void AutoIcon_Click(object sender, RoutedEventArgs e) { _icon = ""; Refresh(); }
    private void LoadWindows()
    {
        var choices = new List<WindowChoice>();
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    if (process.Id == Environment.ProcessId || process.MainWindowHandle == IntPtr.Zero || string.IsNullOrWhiteSpace(process.MainWindowTitle)) continue;
                    var exe = process.MainModule?.FileName;
                    if (exe != null) choices.Add(new(process.MainWindowTitle, exe, process.ProcessName, IconStoreService.LoadImage(exe)));
                }
                catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or NotSupportedException)
                { LogService.Warn(ex, "Fenêtre ignorée lors de la découverte"); }
            }
        }
        OpenWindows.ItemsSource = choices.OrderBy(x => x.Title).ToList();
    }
    private ShortcutEntry BuildEntry()
    {
        var type = CurrentType ?? ShortcutType.RunCommand;
        var source = TileCreation.Clean(SourceBox.Text);
        var window = OpenWindows.SelectedItem as WindowChoice;
        return new ShortcutEntry
        {
            Row = _row, Col = _col, Name = NameBox.Text.Trim(), Type = type,
            Color = _color ?? "#" + ((SolidColorBrush)FindResource(TypeBrushes[(int)type])).Color.ToString()[3..],
            Command = type == ShortcutType.OpenUrl && TileCreation.TryUrl(source, out var uri) ? uri!.AbsoluteUri
                : type == ShortcutType.RunCommand ? (TileCreation.IsPath(source) && SourceBox.Text.Trim() == TileCreation.Executable(SourceBox.Text) && source.Contains(' ') ? $"\"{source}\"" : SourceBox.Text.Trim())
                : type == ShortcutType.OpenTerminal ? TerminalDirectory.Text.Trim() : source,
            IconPath = _icon,
            Terminal = type == ShortcutType.OpenTerminal ? new TerminalConfig { ExePath = _terminal?.ExePath ?? "", StartingDirectory = TileCreation.Clean(TerminalDirectory.Text), RunCommand = TerminalCommand.Text.Trim(), TabColor = _tabColor ?? "" } : null,
            ProcessSwitch = type == ShortcutType.SwitchToProcess && window != null ? new ProcessSwitchConfig { Executable = window.Executable, ProcessName = window.ProcessName } : null,
        };
    }
    private void Advanced_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ShortcutDialog(BuildEntry(), isNew: true) { Owner = this };
        if (dialog.ShowDialog() == true) { Entry = dialog.Entry; DialogResult = true; }
    }
    private void Create_Click(object sender, RoutedEventArgs e)
    {
        _showError = true; Refresh();
        if (ValidationError != null) return;
        Entry = BuildEntry();
        if (_icon.Length == 0)
        {
            Entry.IconPath = Entry.Type switch { ShortcutType.RunCommand => TileCreation.Executable(SourceBox.Text), ShortcutType.OpenTerminal => _terminal?.ExePath ?? "", ShortcutType.SwitchToProcess => Entry.ProcessSwitch?.Executable ?? "", _ => "" };
            if (Entry.Type == ShortcutType.OpenFolder) Entry.IconProfilePath = IconStoreService.StoreDefaultFolderIcon();
        }
        Entry.IconProfilePath ??= IconStoreService.CopyToProfile(Entry.IconPath);
        DialogResult = true;
    }
}
