using System.IO;
using DockPad.Services;
using DockPad.Services.StreamDock;

namespace DockPad.Tests;

public class StartupWorkingDirectoryTests
{
    [Fact]
    public void LeHelperDeDemarrageChangeReellementDeDossierSansLancerDockPad()
    {
        string before = Environment.CurrentDirectory;
        try
        {
            Environment.CurrentDirectory = AppContext.BaseDirectory;
            StartupWorkingDirectory.Initialize();
            Assert.Equal(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Environment.CurrentDirectory);
        }
        finally { Environment.CurrentDirectory = before; }
    }

    [Fact]
    public void UnRefusDeChangementEstJournalisePuisLeRepliEstTente()
    {
        var attempted = new List<string>();
        var warnings = new List<Exception>();
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string fallback = Path.TrimEndingDirectorySeparator(Path.GetTempPath());
        StartupWorkingDirectory.Change(profile, fallback, AppContext.BaseDirectory, directory =>
        {
            attempted.Add(directory);
            if (directory == profile) throw new UnauthorizedAccessException();
        }, warnings.Add);
        Assert.Equal(new[] { profile, fallback }, attempted);
        Assert.Single(warnings);
    }

    [Fact]
    public void UnEchecDesDeuxDossiersResteSilencieuxEtJournalise()
    {
        var warnings = new List<Exception>();
        StartupWorkingDirectory.Change(AppContext.BaseDirectory, AppContext.BaseDirectory,
            AppContext.BaseDirectory, _ => throw new InvalidOperationException("Dossier interdit"), warnings.Add);
        Assert.Equal(2, warnings.Count);
        Assert.All(warnings, exception => Assert.IsType<DirectoryNotFoundException>(exception));
    }

    [Fact]
    public void LesCheminsDuProfilEtDuTerminalNeDependentPlusDuDossierCourant()
    {
        string before = Environment.CurrentDirectory;
        try
        {
            Environment.CurrentDirectory = Path.GetTempPath();
            Assert.Equal(Path.Combine(AppContext.BaseDirectory, "profil"), AppPaths.Resolve("profil", @"C:\AppData"));
            Assert.Equal(Path.Combine(AppContext.BaseDirectory, "projet"), TerminalRequest.NormalizeFolder("projet"));
            Assert.Equal(Path.Combine(AppContext.BaseDirectory, "config.json"), AppPaths.FromApplication("config.json"));
            var driver = SurfaceDriverLoader.Load("FakeDriver", "TestPlugins");
            Assert.NotNull(driver.Driver);
            Assert.Null(driver.Error);
        }
        finally { Environment.CurrentDirectory = before; }
    }
}
