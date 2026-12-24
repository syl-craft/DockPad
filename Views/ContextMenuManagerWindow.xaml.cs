using System.Diagnostics;
using System.Security.Principal;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DockPad.Models;
using DockPad.Services;

namespace DockPad;

public partial class ContextMenuManagerWindow : Window
{
    private List<ContextMenuEntryViewModel> _allEntries = new();
    private readonly bool _isElevated = IsElevated();

    public ContextMenuManagerWindow()
    {
        InitializeComponent();
        ApplyElevationState();
        LoadEntries();
    }

    private static bool IsElevated()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    private void ApplyElevationState()
    {
        if (_isElevated) return;

        BtnAdd.IsEnabled      = false;
        BtnElevate.Visibility = Visibility.Visible;
        AdminBanner.Visibility = Visibility.Visible;
        Title += " — " + Loc.T("CtxMenu_NonAdmin");
    }

    private void Elevate_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(DockPad.Services.UpdateHost.AppInstallation.Executable)
            {
                UseShellExecute = true,
                WorkingDirectory = LaunchWorkingDirectory.For(DockPad.Services.UpdateHost.AppInstallation.Executable),
                Verb = "runas"
            });
            Application.Current.Shutdown();
        }
        catch
        {
            TxtStatus.Text = Loc.T("CtxMenu_ElevationCancelled");
        }
    }

    private void LoadEntries()
    {
        try
        {
            _allEntries = RegistryService.LoadAll()
                .Where(e => e.Target is ContextMenuTarget.Files
                                     or ContextMenuTarget.Folders
                                     or ContextMenuTarget.FolderBackground)
                .Where(e => !string.IsNullOrWhiteSpace(e.Command))
                .Select(e => new ContextMenuEntryViewModel(e))
                .ToList();

            ApplyFilter();
            TxtStatus.Text = Loc.F("CtxMenu_FoundTotal", _allEntries.Count);
        }
        catch (Exception ex)
        {
            Services.LogService.Error(ex, "Lecture des entrées de menu contextuel dans le registre");
            TxtStatus.Text = Loc.F("CtxMenu_LoadError", ex.Message);
            AppDialog.Error(Loc.F("CtxMenu_ReadRegistryError", ex.Message), owner: this);
        }
    }

    private void ApplyFilter()
    {
        if (LvEntries == null) return;

        IEnumerable<ContextMenuEntryViewModel> filtered = _allEntries;

        if (CmbFilter.SelectedItem is ComboBoxItem item && item.Tag?.ToString() != "All")
        {
            if (Enum.TryParse<ContextMenuTarget>(item.Tag?.ToString(), out var target))
                filtered = filtered.Where(e => e.Target == target);
        }

        var list = filtered.OrderBy(e => e.TargetLabel).ThenBy(e => e.DisplayName).ToList();
        LvEntries.ItemsSource = list;
        TxtEmpty.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        Dispatcher.InvokeAsync(AutoResizeColumns, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private void AutoResizeColumns()
    {
        if (LvEntries.View is not GridView gridView) return;
        // La largeur utile inclut la réserve de la barre verticale, jamais la largeur du texte.
        var width = Math.Max(0, LvEntries.ActualWidth - SystemParameters.VerticalScrollBarWidth - 12);
        var ratios = new[] { .30, .20, .15, .35 };
        for (var index = 0; index < gridView.Columns.Count; index++)
            gridView.Columns[index].Width = width * ratios[index];
    }

    private void Entries_SizeChanged(object sender, SizeChangedEventArgs e) => AutoResizeColumns();

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new EntryDialog { Owner = this };
        if (dialog.ShowDialog() != true) return;

        var entry = dialog.Entry;

        if (RegistryService.KeyExists(entry.Target, entry.RegistryKey))
        {
            if (!AppDialog.Confirm(
                    Loc.F("CtxMenu_AlreadyExists", entry.RegistryKey),
                    Loc.T("CtxMenu_Title_Conflict"), this, destructive: true)) return;
        }

        try
        {
            RegistryService.Save(entry);
            LoadEntries();
            TxtStatus.Text = Loc.F("CtxMenu_Added", entry.DisplayName);
        }
        catch (Exception ex)
        {
            Services.LogService.Error(ex, $"Ajout de l'entrée de menu contextuel « {entry.DisplayName} »");
            AppDialog.Error(Loc.F("CtxMenu_WriteRegistryError", ex.Message), owner: this);
        }
    }

    private void Edit_Click(object sender, RoutedEventArgs e) => EditSelected();

    private void LvEntries_MouseDoubleClick(object sender, MouseButtonEventArgs e) => EditSelected();

    private void EditSelected()
    {
        if (LvEntries.SelectedItem is not ContextMenuEntryViewModel vm) return;

        var original = vm.ToModel();
        var dialog = new EntryDialog(original) { Owner = this };
        if (dialog.ShowDialog() != true) return;

        var updated = dialog.Entry;

        try
        {
            bool keyChanged = original.RegistryKey != updated.RegistryKey || original.Target != updated.Target;
            if (keyChanged)
                RegistryService.Delete(original);

            RegistryService.Save(updated);
            LoadEntries();
            TxtStatus.Text = Loc.F("CtxMenu_Updated", updated.DisplayName);
        }
        catch (Exception ex)
        {
            Services.LogService.Error(ex, $"Modification de l'entrée de menu contextuel « {updated.DisplayName} »");
            AppDialog.Error(Loc.F("CtxMenu_UpdateError", ex.Message), owner: this);
        }
    }


    private void Duplicate_Click(object sender, RoutedEventArgs e)
    {
        if (LvEntries.SelectedItem is not ContextMenuEntryViewModel vm) return;

        var copy = new ContextMenuEntry
        {
            DisplayName = Loc.F("CtxMenu_CopyName", vm.DisplayName),
            RegistryKey = vm.RegistryKey + "_copy",
            Command     = vm.Command,
            IconPath    = vm.IconPath,
            Target      = vm.Target
        };

        var dialog = new EntryDialog(copy) { Owner = this };
        if (dialog.ShowDialog() != true) return;

        var entry = dialog.Entry;

        if (RegistryService.KeyExists(entry.Target, entry.RegistryKey))
        {
            if (!AppDialog.Confirm(
                    Loc.F("CtxMenu_AlreadyExists", entry.RegistryKey),
                    Loc.T("CtxMenu_Title_Conflict"), this, destructive: true)) return;
        }

        try
        {
            RegistryService.Save(entry);
            LoadEntries();
            TxtStatus.Text = Loc.F("CtxMenu_Duplicated", entry.DisplayName);
        }
        catch (Exception ex)
        {
            Services.LogService.Error(ex, $"Duplication de l'entrée de menu contextuel « {entry.DisplayName} »");
            AppDialog.Error(Loc.F("CtxMenu_WriteRegistryError", ex.Message), owner: this);
        }
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (LvEntries.SelectedItem is not ContextMenuEntryViewModel vm) return;

        if (!AppDialog.Confirm(
                Loc.F("CtxMenu_ConfirmDelete", vm.DisplayName, vm.TargetLabel),
                Loc.T("CtxMenu_Title_ConfirmDelete"), this, destructive: true)) return;

        try
        {
            RegistryService.Delete(vm.ToModel());
            LoadEntries();
            TxtStatus.Text = Loc.F("CtxMenu_Deleted", vm.DisplayName);
        }
        catch (Exception ex)
        {
            Services.LogService.Error(ex, $"Suppression de l'entrée de menu contextuel « {vm.DisplayName} »");
            AppDialog.Error(Loc.F("CtxMenu_DeleteError", ex.Message), owner: this);
        }
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => LoadEntries();

    private void CmbFilter_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilter();

    private void LvEntries_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        bool hasSelection = LvEntries.SelectedItem != null && _isElevated;
        BtnEdit.IsEnabled      = hasSelection;
        BtnDuplicate.IsEnabled = hasSelection;
        BtnDelete.IsEnabled    = hasSelection;
        if (LvEntries.ContextMenu != null)
            LvEntries.ContextMenu.IsEnabled = hasSelection;
    }
}
