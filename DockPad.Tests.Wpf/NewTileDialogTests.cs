using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using DockPad.Models;

namespace DockPad.Tests;

public class NewTileDialogTests
{
    [Fact]
    public Task FenetreSelectionnee_ReutiliseSonIconeDansLApercu() => WpfTestHost.Run(() =>
    {
        var dialog = new NewTileDialog(readClipboard: false, allowNetworkPreview: false);
        try
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var icon = new System.Windows.Media.DrawingImage();
            var type = typeof(NewTileDialog).GetNestedType("WindowChoice", System.Reflection.BindingFlags.NonPublic)!;
            var choice = Activator.CreateInstance(type, "Application", "missing.exe", "demo", icon)!;
            typeof(NewTileDialog).GetField("_manual", flags)!.SetValue(dialog, DockPad.Models.ShortcutType.SwitchToProcess);
            var list = (System.Windows.Controls.ListBox)dialog.FindName("OpenWindows");
            list.ItemsSource = new[] { choice };
            list.SelectedIndex = 0;
            Assert.Same(icon, ((System.Windows.Controls.Image)dialog.FindName("PreviewIcon")).Source);
            Assert.Equal(Visibility.Collapsed, ((DockPad.Controls.FaIcon)dialog.FindName("PreviewGlyph")).Visibility);
        }
        finally { dialog.Close(); }
    });

    [Theory]
    [InlineData("git status", "git status")]
    [InlineData("C:\\Program Files\\Demo.exe", "\"C:\\Program Files\\Demo.exe\"")]
    [InlineData("\"C:\\Program Files\\Demo.exe\" --open", "\"C:\\Program Files\\Demo.exe\" --open")]
    public Task CommandeConserveSesArguments_EtLaCouleurDeLApercu(string source, string expected) => WpfTestHost.Run(() =>
    {
        var dialog = new NewTileDialog(source: source, fileExists: _ => true, directoryExists: _ => false, readClipboard: false, allowNetworkPreview: false);
        try
        {
            var entry = (ShortcutEntry)typeof(NewTileDialog).GetMethod("BuildEntry", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(dialog, null)!;
            Assert.Equal(expected, entry.Command);
            var band = (System.Windows.Media.SolidColorBrush)((Border)dialog.FindName("PreviewBand")).Background;
            Assert.Equal("#" + band.Color.ToString()[3..], entry.Color);
        }
        finally { dialog.Close(); }
    });

    [Fact]
    public Task Saisie_ValidePuisErreurPuisCorrection() => WpfTestHost.Run(() =>
    {
        var dialog = new NewTileDialog(row: 2, col: 3, directoryExists: path => path == @"C:\Atlas", fileExists: _ => false, readClipboard: false, allowNetworkPreview: false);
        try
        {
            var source = (TextBox)dialog.FindName("SourceBox");
            var create = (Button)dialog.FindName("CreateButton");
            Assert.False(create.IsEnabled);
            Assert.False(((Expander)dialog.FindName("Customize")).IsExpanded);
            source.Text = @"C:\Atlas";
            Assert.True(create.IsEnabled);
            Assert.Equal(ShortcutType.OpenFolder, dialog.DetectedType);
            Assert.Equal("Atlas", ((TextBlock)dialog.FindName("PreviewName")).Text);
            source.Text = @"C:\Absent";
            source.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
            Assert.False(create.IsEnabled);
            Assert.Equal("Creation_FolderMissing", dialog.ValidationError);
            source.Text = "https://example.org";
            Assert.True(create.IsEnabled);
            ((Button)dialog.FindName("TypeChip")).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Assert.Equal(Visibility.Visible, ((StackPanel)dialog.FindName("CardsPanel")).Visibility);
            Assert.Equal(5, ((System.Windows.Controls.Primitives.UniformGrid)dialog.FindName("TypeCards")).Children.Count);
        }
        finally { dialog.Close(); }
    });
}
