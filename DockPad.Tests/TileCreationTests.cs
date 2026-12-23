using DockPad.Models;
using DockPad.Services;

namespace DockPad.Tests;

public class TileCreationTests
{
    [Theory]
    [InlineData("", false, null)]
    [InlineData("https://example.org/a", false, ShortcutType.OpenUrl)]
    [InlineData("www.example.org", false, ShortcutType.OpenUrl)]
    [InlineData("example.dev/test", false, ShortcutType.OpenUrl)]
    [InlineData("\"C:\\Program Files\\Demo.exe\" --open", false, ShortcutType.RunCommand)]
    [InlineData("C:\\Program Files\\Demo.exe", false, ShortcutType.RunCommand)]
    [InlineData("C:\\Projets", true, ShortcutType.OpenFolder)]
    [InlineData("C:\\Projets.v2", true, ShortcutType.OpenFolder)]
    [InlineData("C:\\Introuvable", false, ShortcutType.OpenFolder)]
    [InlineData("%USERPROFILE%\\Projets", false, ShortcutType.OpenFolder)]
    [InlineData("\\\\serveur\\partage", false, ShortcutType.OpenFolder)]
    [InlineData("git status", false, ShortcutType.RunCommand)]
    public void Detection(string source, bool exists, ShortcutType? expected) => Assert.Equal(expected, TileCreation.Detect(source, exists));

    [Theory]
    [InlineData(ShortcutType.OpenFolder, "C:\\Absent", false, false, "Creation_FolderMissing")]
    [InlineData(ShortcutType.OpenFolder, "C:\\Present", true, false, null)]
    [InlineData(ShortcutType.RunCommand, "\"C:\\Absent.exe\" --arg", false, false, "Creation_FileMissing")]
    [InlineData(ShortcutType.RunCommand, "C:\\Present.exe", false, true, null)]
    [InlineData(ShortcutType.RunCommand, "git status", false, false, null)]
    [InlineData(ShortcutType.OpenUrl, "https://", false, false, "Creation_InvalidUrl")]
    [InlineData(ShortcutType.OpenUrl, "javascript:alert(1)", false, false, "Creation_InvalidUrl")]
    [InlineData(ShortcutType.OpenUrl, "https://example.org/a b", false, false, "Creation_InvalidUrl")]
    [InlineData(ShortcutType.OpenUrl, "www.example.org", false, false, null)]
    public void Validation(ShortcutType type, string source, bool directory, bool file, string? error) =>
        Assert.Equal(error, TileCreation.Validate(type, source, directory, file));

    [Fact]
    public void TerminalEtFenetre_OntLeursPropresConditions()
    {
        Assert.Null(TileCreation.Validate(ShortcutType.OpenTerminal, "", false, false));
        Assert.Equal("Creation_FolderMissing", TileCreation.Validate(ShortcutType.OpenTerminal, "", false, false, "absent"));
        Assert.Equal("Quick_NoTerminal", TileCreation.Validate(ShortcutType.OpenTerminal, "", false, false, terminalAvailable: false));
        Assert.Equal("Creation_SelectWindow", TileCreation.Validate(ShortcutType.SwitchToProcess, "", false, false));
        Assert.Null(TileCreation.Validate(ShortcutType.SwitchToProcess, "", false, false, windowSelected: true));
    }

    [Theory]
    [InlineData(ShortcutType.OpenFolder, "\"C:\\Projets\\Atlas\\\"", "Atlas")]
    [InlineData(ShortcutType.RunCommand, "\"C:\\Program Files\\Demo.exe\" --arg", "Demo")]
    [InlineData(ShortcutType.OpenUrl, "https://www.example.org/projet", "example.org")]
    public void Nom(ShortcutType type, string source, string expected) => Assert.Equal(expected, TileCreation.GuessName(type, source));
}
