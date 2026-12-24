using System.Windows.Media;
using DockPad.Controls;

namespace DockPad.Tests;

public class FaIconTests
{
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
