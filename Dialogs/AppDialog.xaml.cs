using System.Windows;
using System.Windows.Media;

namespace DockPad;

public enum AppDialogType { Info, Warning, Error, Confirm, DestructiveConfirm }

public partial class AppDialog : Window
{
    public bool Result { get; private set; }

    private AppDialog(string title, string message, AppDialogType type, bool isConfirm)
    {
        InitializeComponent();

        TitleText.Text   = title;
        MessageText.Text = message;

        var (brushKey, icon, primaryStyle) = type switch
        {
            AppDialogType.Error => ("Brush.DangerStrong", DockPad.Controls.FaKind.Close, "DangerButton"),
            AppDialogType.Warning => ("Brush.WarningStrong", DockPad.Controls.FaKind.Warning, "PrimaryButton"),
            AppDialogType.DestructiveConfirm => ("Brush.DangerStrong", DockPad.Controls.FaKind.Warning, "DangerButton"),
            _ => ("Brush.Accent", DockPad.Controls.FaKind.Info, "PrimaryButton"),
        };
        AccentBar.SetResourceReference(BackgroundProperty, brushKey);
        IconBadge.SetResourceReference(BackgroundProperty, brushKey);
        IconText.Kind = icon;

        BtnPrimary.Style = (Style)FindResource(primaryStyle);

        if (isConfirm)
        {
            BtnPrimary.Content            = Loc.T("Common_Yes");
            BtnSecondary.Visibility       = Visibility.Visible;
        }

        // Fermeture avec Echap
        KeyDown += (_, e) =>
        {
            if (e.Key == System.Windows.Input.Key.Escape) { Result = false; Close(); }
            if (e.Key == System.Windows.Input.Key.Enter)  { Result = true;  Close(); }
        };
    }

    private void BtnPrimary_Click(object sender, RoutedEventArgs e)   { Result = true;  Close(); }
    private void BtnSecondary_Click(object sender, RoutedEventArgs e) { Result = false; Close(); }

    // ── API statique ────────────────────────────────────────────────────────────

    public static bool Confirm(string message, string? title = null, Window? owner = null, bool destructive = false)
    {
        var dlg = new AppDialog(title ?? Loc.T("Dialog_Title_Confirm"), message,
            destructive ? AppDialogType.DestructiveConfirm : AppDialogType.Confirm, isConfirm: true);
        CenterOn(dlg, owner);
        dlg.ShowDialog();
        return dlg.Result;
    }

    public static void Error(string message, string? title = null, Window? owner = null)
    {
        var dlg = new AppDialog(title ?? Loc.T("Dialog_Title_Error"), message, AppDialogType.Error, isConfirm: false);
        CenterOn(dlg, owner);
        dlg.ShowDialog();
    }

    public static void Warning(string message, string? title = null, Window? owner = null)
    {
        var dlg = new AppDialog(title ?? Loc.T("Dialog_Title_Warning"), message, AppDialogType.Warning, isConfirm: false);
        CenterOn(dlg, owner);
        dlg.ShowDialog();
    }

    public static void Info(string message, string? title = null, Window? owner = null)
    {
        var dlg = new AppDialog(title ?? Loc.T("Dialog_Title_Info"), message, AppDialogType.Info, isConfirm: false);
        CenterOn(dlg, owner);
        dlg.ShowDialog();
    }

    private static void CenterOn(AppDialog dlg, Window? owner)
    {
        if (owner != null)
        {
            dlg.Owner = owner;
            dlg.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
    }
}
