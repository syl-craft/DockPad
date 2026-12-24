using System.Windows.Controls;
using DockPad.Services;
using DockPad.Services.Localization;

namespace DockPad.Tests;

public class TileModeDialogTests
{
    [Fact]
    public Task Modes_SelectionIdempotenteEtRechercheReinitialisee() => WpfTestHost.Run(() =>
    {
        var window = new QuickAccessWindow(new DockPad.Services.Usage.UsageViewModel(), new FakeSystemLoadMonitor());
        try
        {
            var search = (TextBox)window.FindName("SearchBox");
            var placeholder = (TextBlock)window.FindName("SearchPlaceholder");
            search.Text = "demo";
            window.FavoritesModeCommand.Execute(null);
            Assert.Empty(search.Text);
            Assert.Equal(Loc.T("Grid_SearchFavorites"), placeholder.Text);
            Assert.False(((DockPad.Controls.FaIcon)window.FindName("FavoritesStar")).Regular);
            window.FavoritesModeCommand.Execute(null);
            Assert.Equal(Loc.T("Grid_SearchFavorites"), placeholder.Text);
            window.ShortcutsModeCommand.Execute(null);
            Assert.Equal(Loc.T("Grid_SearchShortcuts"), placeholder.Text);
        }
        finally { window.Close(); }
    });
}
