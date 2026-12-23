using System.IO;
using DockPad.Models;
using DockPad.Services;

namespace DockPad.Tests;

public class LaunchWorkingDirectoryTests
{
    private const string Application = @"C:\DockPad\current";
    private const string Home = @"C:\Users\Test";
    private const string Exe = @"D:\Applications\FarmDeck\FarmDeck.exe";
    private const string ExeFolder = @"D:\Applications\FarmDeck";
    private const string Project = @"D:\Projets\Mon dossier";

    private static string Choose(string? exe, string? folder, params string[] missing) =>
        LaunchWorkingDirectory.For(exe, folder, Home, Application,
            path => !missing.Contains(path, StringComparer.OrdinalIgnoreCase));

    [Fact]
    public void LeDossierDemandeExistantEstPrioritaire() =>
        Assert.Equal(Project, Choose(Exe, Project));

    [Fact]
    public void SansDossierDemandeOnPrendCeluiDuProgramme() =>
        Assert.Equal(ExeFolder, Choose(Exe, null));

    [Fact]
    public void UnDossierDemandeAbsentRetombeSurCeluiDuProgramme() =>
        Assert.Equal(ExeFolder, Choose(Exe, Project, Project));

    [Fact]
    public void UnProgrammeDontLeDossierEstAbsentRetombeSurLeProfil() =>
        Assert.Equal(Home, Choose(Exe, null, ExeFolder));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("notepad.exe")]
    [InlineData("https://example.test/a")]
    [InlineData("ms-settings:defaultapps")]
    public void SansDossierDeProgrammeConnuOnPrendLeProfil(string? exe) =>
        Assert.Equal(Home, Choose(exe, null));

    [Theory]
    [InlineData(@"C:\DockPad")]
    [InlineData(@"C:\DockPad\current")]
    [InlineData(@"c:\DOCKPAD\CURRENT\")]
    [InlineData(@"C:\DockPad\current\plugins\StreamDock")]
    [InlineData(@"C:\DockPad\current\plugins\..\.")]
    [InlineData(@"C:\DockPad\packages")]
    public void AucunDossierDeLInstallationNestRetenu(string forbidden)
    {
        Assert.Equal(Home, Choose(Path.Combine(forbidden, "DockPad.exe"), forbidden));
        Assert.Equal(ExeFolder, Choose(Exe, forbidden));
    }

    [Fact]
    public void UnDossierVoisinDuMemePrefixeResteAutorise() =>
        Assert.Equal(@"C:\DockPad-projets", Choose(null, @"C:\DockPad-projets"));

    [Fact]
    public void UnCheminRelatifEstAncreALApplicationEtNePeutPasContournerLExclusion() =>
        Assert.Equal(Home, Choose(null, "plugins"));

    [Fact]
    public void UneInstallationNonVelopackEstAussiExclue()
    {
        Assert.Equal(Home, LaunchWorkingDirectory.For(@"C:\Portable\DockPad.exe", @"C:\Portable\plugins",
            Home, @"C:\Portable", _ => true));
    }

    [Fact]
    public void LaBaseReelleEtSesEnfantsSontExclus()
    {
        Assert.Equal(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            LaunchWorkingDirectory.For(Path.Combine(AppContext.BaseDirectory, "DockPad.exe"),
                Path.Combine(AppContext.BaseDirectory, "plugins")));
    }

    [Fact]
    public void UnProfilDansLInstallationNeDevientJamaisUnRepli() =>
        Assert.Throws<DirectoryNotFoundException>(() => LaunchWorkingDirectory.For(null, null,
            Application, Application, _ => true));

    [Fact]
    public void LesPlansConserventLeDossierDeLaTuileEtDuPredefini()
    {
        var terminal = TerminalDetectionService.Known("wt", "Windows Terminal", Exe);
        var folder = new ShortcutEntry { Type = ShortcutType.OpenFolder, Command = Project };
        var tile = new ShortcutEntry
        {
            Type = ShortcutType.OpenTerminal, Command = "ancien dossier",
            Terminal = new TerminalConfig { StartingDirectory = Project },
        };
        Assert.Equal(Project, ShortcutLauncher.Plan(folder, null)?.PreferredDirectory);
        Assert.Equal(Project, ShortcutLauncher.Plan(tile, terminal)?.PreferredDirectory);
        Assert.Equal(Project, TerminalLaunch.Plan(terminal, new(Project, "claude"))?.PreferredDirectory);
    }

    [Theory]
    [InlineData("notepad.exe")]
    [InlineData("https://example.test/a")]
    [InlineData("ms-settings:defaultapps")]
    public void LesNomsDuPathEtLesUriRestentInchanges(string executable) =>
        Assert.Equal(executable, LaunchWorkingDirectory.ResolveExecutable(executable));

    [Fact]
    public void UnProgrammeRelatifNeDependPasDuDossierCourant() =>
        Assert.Equal(Path.Combine(AppContext.BaseDirectory, "tools", "app.exe"),
            LaunchWorkingDirectory.ResolveExecutable(@"tools\app.exe"));
}
