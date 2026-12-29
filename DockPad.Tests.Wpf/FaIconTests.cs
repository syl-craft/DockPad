using System.Windows.Media;
using System.Windows;
using System.Windows.Controls;
using DockPad.Controls;
using DockPad.Services;

namespace DockPad.Tests;

public class FaIconTests
{
    [Fact]
    public Task CouleurNeutre_ChangeAvecLeTheme_SansMasquerLesEtats() => WpfTestHost.Run(() =>
    {
        var icon = new FaIcon { Kind = FaKind.Lock };
        var button = new Button { Content = icon };
        var host = new Border { Child = button };
        var window = new Window { Content = host, Width = 150, Height = 100, ShowInTaskbar = false, Left = -10000, Top = -10000 };
        try
        {
            window.Show();
            foreach (var dark in new[] { false, true, false })
            {
                ThemeService.Apply(dark);
                foreach (var style in new[] { "SecondaryButton", "PrimaryButton", "DangerButton" })
                {
                    button.Style = (Style)button.FindResource(style);
                    host.Measure(new Size(100, 50)); host.Arrange(new Rect(0, 0, 100, 50)); host.UpdateLayout();
                    WpfTestHost.Flush();
                    Assert.Equal(((SolidColorBrush)(style == "SecondaryButton" ? icon.FindResource("Brush.Icon") : button.Foreground)).Color,
                        ((SolidColorBrush)icon.Foreground).Color);
                    button.IsEnabled = false; host.UpdateLayout();
                    Assert.Equal(((SolidColorBrush)button.Foreground).Color, ((SolidColorBrush)icon.Foreground).Color);
                    button.IsEnabled = true;
                }
                button.SetResourceReference(Control.ForegroundProperty, "Brush.AccentText");
                Assert.Equal(((SolidColorBrush)button.Foreground).Color, ((SolidColorBrush)icon.Foreground).Color);
                icon.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Danger");
                Assert.Equal(((SolidColorBrush)icon.FindResource("Brush.Danger")).Color, ((SolidColorBrush)icon.Foreground).Color);
                icon.ClearValue(TextBlock.ForegroundProperty);
                button.ClearValue(Control.ForegroundProperty);
                var foreground = ((SolidColorBrush)icon.FindResource("Brush.Icon")).Color;
                foreach (var key in new[] { "Brush.Surface", "Brush.SurfaceCard", "Brush.Border", "Brush.SurfacePressed" })
                    Assert.True(Contrast(foreground, ((SolidColorBrush)icon.FindResource(key)).Color) >= 4.5, $"Contraste insuffisant : {dark}, {key}");
            }
        }
        finally { window.Close(); ThemeService.Apply(false); }
    });

    private static double Contrast(Color a, Color b)
    {
        static double L(Color c)
        {
            static double C(byte v) { var s = v / 255d; return s <= .04045 ? s / 12.92 : Math.Pow((s + .055) / 1.055, 2.4); }
            return .2126 * C(c.R) + .7152 * C(c.G) + .0722 * C(c.B);
        }
        return (Math.Max(L(a), L(b)) + .05) / (Math.Min(L(a), L(b)) + .05);
    }

    [Fact]
    public Task PolicesEmbarquees_ContiennentToutesLesIconesSansRepliSysteme() => WpfTestHost.Run(() =>
    {
        Assert.True(new Typeface(FaIcon.SolidFont, System.Windows.FontStyles.Normal,
            System.Windows.FontWeights.Normal, System.Windows.FontStretches.Normal).TryGetGlyphTypeface(out var solid));
        Assert.True(new Typeface(FaIcon.RegularFont, System.Windows.FontStyles.Normal,
            System.Windows.FontWeights.Normal, System.Windows.FontStretches.Normal).TryGetGlyphTypeface(out var regular));
        Assert.Contains("DockPad.Core", solid.FontUri.ToString(), StringComparison.OrdinalIgnoreCase);
        foreach (var kind in Enum.GetValues<FaKind>())
            Assert.True(solid.CharacterToGlyphMap.ContainsKey((int)kind), $"Icône absente : {kind}");
        Assert.True(regular.CharacterToGlyphMap.ContainsKey((int)FaKind.Star));
    });
}
