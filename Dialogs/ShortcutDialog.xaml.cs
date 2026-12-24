using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using DockPad.Models;
using DockPad.Services;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;

namespace DockPad;

public partial class ShortcutDialog : Window
{
    public ShortcutEntry Entry { get; private set; }

    private bool _bandColorReady;
    private bool _bandColorChosen;
    private bool _updatingBandColor;

    /// <summary>
    /// Terminal des Options, lancé par toutes les tuiles Terminal ; <c>null</c> si aucun n'est installé.
    /// </summary>
    private readonly TerminalInfo? _terminal = TerminalDetectionService.ResolveDefault();

    public ShortcutDialog(ShortcutEntry? existing = null, int row = 0, int col = 0, bool isNew = false)
    {
        InitializeComponent();

        Entry = existing != null
            ? new ShortcutEntry
            {
                Row = existing.Row, Col = existing.Col,
                Name = existing.Name, Type = existing.Type,
                Command = existing.Command,
                Color = existing.Color,
                IconPath        = existing.IconPath,
                IconProfilePath = existing.IconProfilePath,
                Terminal = existing.Terminal == null ? null : new TerminalConfig
                {
                    ExePath           = existing.Terminal.ExePath,
                    StartingDirectory = existing.Terminal.StartingDirectory,
                    RunCommand        = existing.Terminal.RunCommand,
                    NewTab            = existing.Terminal.NewTab,
                    ExtraArgs         = existing.Terminal.ExtraArgs,
                    TabColor          = existing.Terminal.TabColor,
                },
                ProcessSwitch = existing.ProcessSwitch == null ? null : new ProcessSwitchConfig
                {
                    ProcessName = existing.ProcessSwitch.ProcessName,
                    Executable  = existing.ProcessSwitch.Executable,
                    Parameters  = existing.ProcessSwitch.Parameters,
                },
            }
            : new ShortcutEntry { Row = row, Col = col };

        // Si le fichier source n'existe plus, effacer iconPath et afficher le chemin profil
        if (!string.IsNullOrEmpty(Entry.IconPath) && !File.Exists(Entry.IconPath))
            Entry.IconPath = "";

        TxtHeader.Text   = Loc.T(existing != null ? "Shortcut_Header_Edit" : "Shortcut_Header_New");
        TxtName.Text     = Entry.Name;
        TxtCommand.Text  = Entry.Command;
        TxtIconPath.Text = !string.IsNullOrEmpty(Entry.IconPath)
            ? Entry.IconPath
            : IconStoreService.ResolveProfilePath(Entry.IconProfilePath) ?? "";

        TxtTerminalName.Text = _terminal?.DisplayName ?? Loc.T("Shortcut_Terminal_None");
        FillTabColorSwatches();
        if (Entry.Type == ShortcutType.OpenTerminal)
            RestoreTerminalFields(Entry.Terminal ?? new TerminalConfig { StartingDirectory = Entry.Command });

        SetTypeCombo(Entry.Type);
        TxtIconPath.TextChanged += (_, _) => RefreshIconPreview();
        RefreshIconPreview();
        FillBandColorSwatches();
        // Une entrée proposée par un dépôt reste une création, même si ses champs sont préremplis.
        _bandColorChosen = existing != null && !isNew;
        TxtBandColor.Text = Entry.Color ?? "";
        _bandColorReady = true;
        RefreshAutomaticBandColor();
    }

    // ── Type ─────────────────────────────────────────────────────────────────

    private void SetTypeCombo(ShortcutType type)
    {
        foreach (ComboBoxItem item in CmbType.Items)
        {
            if (item.Tag?.ToString() == type.ToString())
            {
                CmbType.SelectedItem = item;
                return;
            }
        }
        CmbType.SelectedIndex = 0;
    }

    private void CmbType_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PanelCommand == null) return; // pas encore initialisé

        var tag = (CmbType.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        bool isTerminal       = tag == "OpenTerminal";
        bool isProcessSwitch  = tag == "SwitchToProcess";
        bool isStandard       = !isTerminal && !isProcessSwitch;

        PanelCommand.Visibility       = isStandard       ? Visibility.Visible    : Visibility.Collapsed;
        PanelTerminal.Visibility      = isTerminal        ? Visibility.Visible    : Visibility.Collapsed;
        PanelProcessSwitch.Visibility = isProcessSwitch   ? Visibility.Visible    : Visibility.Collapsed;

        if (isStandard)
        {
            LblCommand.Content = Loc.T(tag switch
            {
                "OpenFolder" => "Shortcut_FolderPath",
                "OpenUrl"    => "Shortcut_Url",
                _            => "Shortcut_Command",
            });
            BtnBrowse.Visibility = tag == "OpenUrl" ? Visibility.Collapsed : Visibility.Visible;
        }
        else if (isTerminal)
        {
            UpdatePreview();
        }
        else if (isProcessSwitch)
        {
            if (Entry.ProcessSwitch != null)
            {
                TxtPsExecutable.Text  = Entry.ProcessSwitch.Executable;
                TxtPsProcessName.Text = Entry.ProcessSwitch.ProcessName;
                TxtPsParameters.Text  = Entry.ProcessSwitch.Parameters;
                SetPsSearchMode(Entry.ProcessSwitch.SearchMode);
            }
            else if (CmbPsSearchMode.SelectedItem == null)
            {
                CmbPsSearchMode.SelectedIndex = 0;
            }
        }
        RefreshAutomaticBandColor();
    }

    // Une nouvelle tuile suit le dossier jusqu'au premier choix manuel, y compris « couleur du type ».
    private void RefreshAutomaticBandColor()
    {
        if (!_bandColorReady) return;
        if (!_bandColorChosen)
        {
            var type = Enum.TryParse((CmbType.SelectedItem as ComboBoxItem)?.Tag?.ToString(), out ShortcutType selected)
                ? selected : ShortcutType.RunCommand;
            _updatingBandColor = true;
            TxtBandColor.Text = ShortcutColor.ForNewShortcut(type, TxtCommand.Text) ?? "";
            _updatingBandColor = false;
        }
        RefreshBandColorPreview();
    }

    private void BandFolder_Changed(object sender, TextChangedEventArgs e) => RefreshAutomaticBandColor();

    private void BandColor_Changed(object sender, TextChangedEventArgs e)
    {
        if (!_bandColorReady) return;
        if (!_updatingBandColor) _bandColorChosen = true;
        RefreshBandColorPreview();
    }

    private void RefreshBandColorPreview()
    {
        if (TileGroupService.IsValidColor(TxtBandColor.Text))
            BdBandColor.Background = ColorBrush(TxtBandColor.Text);
        else
        {
            var type = Enum.TryParse((CmbType.SelectedItem as ComboBoxItem)?.Tag?.ToString(), out ShortcutType selected)
                ? selected : ShortcutType.RunCommand;
            BdBandColor.Background = QuickAccessWindow.TypeBandBrush(type);
        }
    }

    private void BandColorType_Click(object sender, RoutedEventArgs e)
    {
        _bandColorChosen = true;
        TxtBandColor.Text = "";
    }

    private void FillBandColorSwatches()
    {
        FillColorSwatches(PnlBandColors, color => { _bandColorChosen = true; TxtBandColor.Text = color; });
    }

    private void RestoreTerminalFields(TerminalConfig cfg)
    {
        TxtTerminalDir.Text       = cfg.StartingDirectory;
        TxtTerminalCommand.Text   = cfg.RunCommand;
        TxtTabColor.Text          = cfg.TabColor;
    }

    /// <summary>
    /// Une pastille par teinte de la palette : un clic la reporte dans le champ.
    /// </summary>
    private void FillTabColorSwatches() => FillColorSwatches(PnlTabColors, color => TxtTabColor.Text = color);

    private static void FillColorSwatches(WrapPanel panel, Action<string> chooseColor)
    {
        foreach (string color in TerminalDetectionService.TabColors)
        {
            var swatch = new Button
            {
                Width = 22, Height = 22, Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(0),
                Background = ColorBrush(color), BorderThickness = new Thickness(0), Tag = color, ToolTip = color,
                Cursor = System.Windows.Input.Cursors.Hand,
            };
            System.Windows.Automation.AutomationProperties.SetName(swatch, color);
            swatch.Click += (_, _) => chooseColor(color);
            panel.Children.Add(swatch);
        }
    }

    private void TabColorAuto_Click(object sender, RoutedEventArgs e) => TxtTabColor.Text = "";

    /// <summary>
    /// La couleur choisie, ou celle tirée du nom du dossier quand le champ est vide.
    /// </summary>
    private string EffectiveTabColor() => TerminalDetectionService.IsTabColor(TxtTabColor.Text)
        ? TxtTabColor.Text.Trim()
        : TerminalDetectionService.TabColor(TerminalDetectionService.FolderName(TxtTerminalDir.Text.Trim()));

    private static System.Windows.Media.SolidColorBrush ColorBrush(string color)
    {
        var brush = new System.Windows.Media.SolidColorBrush(
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }

    // ── Terminal ──────────────────────────────────────────────────────────────

    private void BrowseTerminalDir_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new System.Windows.Forms.FolderBrowserDialog
        {
            Description        = Loc.T("Shortcut_PickStartFolder"),
            UseDescriptionForTitle = true,
        };
        if (Directory.Exists(TxtTerminalDir.Text))
            dlg.InitialDirectory = TxtTerminalDir.Text;

        if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            TxtTerminalDir.Text = dlg.SelectedPath;
    }

    // ── SwitchToProcess ──────────────────────────────────────────────────────

    private void SetPsSearchMode(ProcessSearchMode mode)
    {
        foreach (ComboBoxItem item in CmbPsSearchMode.Items)
        {
            if (item.Tag?.ToString() == mode.ToString())
            {
                CmbPsSearchMode.SelectedItem = item;
                return;
            }
        }
        CmbPsSearchMode.SelectedIndex = 0;
    }

    private void CmbPsSearchMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LblPsSearchTerm == null) return;
        var mode = (CmbPsSearchMode.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        bool isByTitle = mode == "ByWindowTitle";
        LblPsSearchTerm.Content          = Loc.T(isByTitle ? "Shortcut_WindowTitle" : "Shortcut_ProcessName");
        TxtPsProcessName.ToolTip         = isByTitle
            ? Loc.T("Shortcut_WindowTitle_Tip")
            : Loc.T("Shortcut_ProcessName_Tip");
        TxtPsParameters.ToolTip = isByTitle
            ? Loc.T("Shortcut_Params_Tip_Title")
            : Loc.T("Shortcut_Params_Tip_Name");
    }

    private void BrowsePsExecutable_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title  = Loc.T("Entry_Pick_Exe"),
            Filter = Loc.T("Shortcut_PickExe_Filter")
        };
        if (!string.IsNullOrEmpty(TxtPsExecutable.Text))
        {
            var dir = Path.GetDirectoryName(TxtPsExecutable.Text);
            if (Directory.Exists(dir)) dlg.InitialDirectory = dir;
        }
        if (dlg.ShowDialog() != true) return;
        TxtPsExecutable.Text = dlg.FileName;
    }

    private void PsExecutable_Changed(object sender, TextChangedEventArgs e)
    {
        // Auto-remplir ProcessName depuis le nom de fichier de l'exécutable
        if (TxtPsProcessName == null) return;
        var path = TxtPsExecutable.Text.Trim();
        if (!string.IsNullOrEmpty(path) && string.IsNullOrEmpty(TxtPsProcessName.Text))
            TxtPsProcessName.Text = Path.GetFileName(path);
    }

    private void TerminalField_Changed(object sender, EventArgs e) => UpdatePreview();

    private void UpdatePreview()
    {
        if (TxtCmdPreview == null || BdTabColor == null) return;
        BdTabColor.Background = ColorBrush(EffectiveTabColor());
        if (_terminal == null) { TxtCmdPreview.Text = ""; return; }

        var args = TerminalDetectionService.BuildArgs(_terminal, BuildTerminalConfig(), TxtName.Text);
        TxtCmdPreview.Text = string.IsNullOrEmpty(args)
            ? $"\"{_terminal.ExePath}\""
            : $"\"{_terminal.ExePath}\" {args}";
    }

    /// <remarks>
    /// <c>ExePath</c> n'est pas lu au lancement : il garde le terminal du moment, pour l'icône de
    /// la tuile et pour une version antérieure de DockPad.
    /// </remarks>
    private TerminalConfig BuildTerminalConfig()
    {
        return new TerminalConfig
        {
            ExePath           = _terminal?.ExePath ?? "",
            StartingDirectory = TxtTerminalDir.Text.Trim(),
            RunCommand        = TxtTerminalCommand.Text.Trim(),
            TabColor          = TxtTabColor.Text.Trim(),
            // Plus lus : le modèle du terminal décide. Gardés pour une version antérieure de DockPad.
            NewTab            = Entry.Terminal?.NewTab ?? true,
            ExtraArgs         = Entry.Terminal?.ExtraArgs ?? "",
        };
    }

    // ── Commande standard ────────────────────────────────────────────────────

    private void BrowseCommand_Click(object sender, RoutedEventArgs e)
    {
        var tag = (CmbType.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        if (tag is "OpenFolder")
        {
            var dlg = new System.Windows.Forms.FolderBrowserDialog
            {
                Description        = Loc.T("Shortcut_PickFolder"),
                UseDescriptionForTitle = true,
            };
            if (Directory.Exists(TxtCommand.Text))
                dlg.InitialDirectory = TxtCommand.Text;
            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                TxtCommand.Text = dlg.SelectedPath;
        }
        else
        {
            var dlg = new OpenFileDialog
            {
                Title  = Loc.T("Entry_Pick_Exe"),
                Filter = Loc.T("Shortcut_PickExe_Filter")
            };
            if (dlg.ShowDialog() == true)
                TxtCommand.Text = dlg.FileName;
        }
    }

    // ── Icône ────────────────────────────────────────────────────────────────

    private void BrowseIcon_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title  = Loc.T("Quick_Tile_PickIcon"),
            Filter = Loc.T("Shortcut_PickIcon_Filter")
        };
        var initDir = GetIconInitialDir(Entry.IconPath, Entry.IconProfilePath);
        if (initDir != null) dlg.InitialDirectory = initDir;
        if (dlg.ShowDialog() == true)
            TxtIconPath.Text = dlg.FileName;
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

    private void RefreshIconPreview()
    {
        // Une seule porte pour charger une icone : le verrou de fichier, le gel et le respect de
        // l'index se corrigent a un seul endroit.
        ImgIconPreview.Source = IconStoreService.LoadImage(TxtIconPath.Text);
        EmptyIconPreview.Visibility = ImgIconPreview.Source == null ? Visibility.Visible : Visibility.Collapsed;
    }

    // ── Enregistrement ───────────────────────────────────────────────────────

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        string name = TxtName.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            AppDialog.Warning(Loc.T("Shortcut_Err_NameRequired"), owner: this);
            TxtName.Focus();
            return;
        }

        if (TxtBandColor.Text.Length > 0 && !TileGroupService.IsValidColor(TxtBandColor.Text))
        {
            AppDialog.Warning(Loc.T("Shortcut_Err_BandColor"), owner: this);
            TxtBandColor.Focus();
            return;
        }

        ShortcutType type = ShortcutType.RunCommand;
        if (CmbType.SelectedItem is ComboBoxItem item)
            Enum.TryParse(item.Tag?.ToString(), out type);

        if (type == ShortcutType.OpenTerminal)
        {
            if (_terminal == null)
            {
                AppDialog.Warning(Loc.T("Quick_NoTerminal"), owner: this);
                return;
            }
            if (TxtTabColor.Text.Trim() != "" && !TerminalDetectionService.IsTabColor(TxtTabColor.Text))
            {
                AppDialog.Warning(Loc.T("Shortcut_Err_TabColor"), owner: this);
                TxtTabColor.Focus();
                return;
            }
            var cfg = BuildTerminalConfig();
            Entry.Name            = name;
            Entry.Type            = type;
            Entry.Terminal        = cfg;
            Entry.ProcessSwitch   = null;
            Entry.Command         = TxtCmdPreview.Text; // pour le tooltip
            Entry.IconPath        = TxtIconPath.Text.Trim();
            Entry.IconProfilePath = IconStoreService.CopyToProfile(Entry.IconPath);
        }
        else if (type == ShortcutType.SwitchToProcess)
        {
            string exe = TxtPsExecutable.Text.Trim();
            string procName = TxtPsProcessName.Text.Trim();
            var psMode = Enum.TryParse((CmbPsSearchMode.SelectedItem as ComboBoxItem)?.Tag?.ToString(),
                out ProcessSearchMode parsedMode) ? parsedMode : ProcessSearchMode.ByProcessName;
            if (string.IsNullOrWhiteSpace(exe) || string.IsNullOrWhiteSpace(procName))
            {
                string fieldLabel = Loc.T(psMode == ProcessSearchMode.ByWindowTitle
                    ? "Shortcut_FieldLabel_Title" : "Shortcut_FieldLabel_Process");
                AppDialog.Warning(Loc.F("Shortcut_Err_ExeAndField", fieldLabel), owner: this);
                (string.IsNullOrWhiteSpace(exe) ? TxtPsExecutable : TxtPsProcessName).Focus();
                return;
            }
            Entry.Name          = name;
            Entry.Type          = type;
            Entry.Terminal      = null;
            Entry.ProcessSwitch = new ProcessSwitchConfig
            {
                SearchMode  = psMode,
                Executable  = exe,
                ProcessName = procName,
                Parameters  = TxtPsParameters.Text.Trim(),
            };
            Entry.Command         = $"{procName} {Entry.ProcessSwitch.Parameters}".Trim();
            Entry.IconPath        = TxtIconPath.Text.Trim();
            Entry.IconProfilePath = IconStoreService.CopyToProfile(Entry.IconPath);
        }
        else
        {
            string command = TxtCommand.Text.Trim();
            if (string.IsNullOrWhiteSpace(command))
            {
                AppDialog.Warning(Loc.T("Shortcut_Err_CommandRequired"), owner: this);
                TxtCommand.Focus();
                return;
            }
            Entry.Name            = name;
            Entry.Type            = type;
            Entry.Command         = command;
            Entry.Terminal        = null;
            Entry.ProcessSwitch   = null;
            Entry.IconPath        = TxtIconPath.Text.Trim();
            Entry.IconProfilePath = IconStoreService.CopyToProfile(Entry.IconPath);
        }

        Entry.Color = TxtBandColor.Text.ToUpperInvariant();

        if (string.IsNullOrEmpty(Entry.IconPath) && string.IsNullOrEmpty(Entry.IconProfilePath))
            TryAutoFillIcon();

        DialogResult = true;
        Close();
    }

    private void TryAutoFillIcon()
    {
        // Un dossier n'a pas d'exécutable : il prend l'icône que pose déjà son dépôt depuis
        // l'Explorateur, plutôt que de rester la seule tuile sans icône.
        if (Entry.Type == ShortcutType.OpenFolder)
        {
            Entry.IconProfilePath = IconStoreService.StoreDefaultFolderIcon();
            return;
        }

        string? exePath = Entry.Type switch
        {
            ShortcutType.RunCommand      => ParseExe(Entry.Command),
            ShortcutType.SwitchToProcess => Entry.ProcessSwitch?.Executable,
            ShortcutType.OpenTerminal    => Entry.Terminal?.ExePath,
            _                            => null,
        };

        if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath)) return;

        Entry.IconPath        = exePath;
        Entry.IconProfilePath = IconStoreService.CopyToProfile(exePath);
    }

    private static string? ParseExe(string command)
    {
        command = command.Trim();
        string candidate = command.StartsWith('"')
            ? command[1..Math.Max(command.IndexOf('"', 1), 1)]
            : (command.IndexOf(' ') > 0 ? command[..command.IndexOf(' ')] : command);
        return File.Exists(candidate) ? candidate : null;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
