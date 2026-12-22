using DockPad.Services;

namespace DockPad.Tests;

/// <summary>
/// Un processus sans fenêtre n'arrête pas la recherche ; seuls une fenêtre et des paramètres correspondants gagnent.
/// </summary>
public class ProcessSwitchWindowTests
{
    [Fact]
    public void ProcessusSansFenetre_ContinueVersLaFenetreSuivante()
    {
        var window = ProcessSwitchService.FindProcessWindow([(IntPtr.Zero, "app projet"), ((IntPtr)42, "app projet")], "projet");
        Assert.Equal((IntPtr)42, window);
    }

    [Fact]
    public void AucunProcessusAvecFenetre_PermetLeLancement()
    {
        var window = ProcessSwitchService.FindProcessWindow([(IntPtr.Zero, "app projet")], "projet");
        Assert.Equal(IntPtr.Zero, window);
    }

    [Theory]
    [InlineData("app PROJET", "projet", 42)]
    [InlineData("app autre", "projet", 0)]
    [InlineData(null, "projet", 0)]
    [InlineData("app autre", "", 42)]
    public void ParametresCorrespondants_ConserveLeContrat(string? commandLine, string parameters, int expected)
    {
        var window = ProcessSwitchService.FindProcessWindow([((IntPtr)42, commandLine)], parameters);
        Assert.Equal((IntPtr)expected, window);
    }
}
