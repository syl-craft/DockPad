using DockPad.Services.UpdateHost;
using Mue;

namespace DockPad.Tests;

public class ChangelogNotesTests
{
    [Fact]
    public async Task EmbeddedChangelogIncludesIntermediateAndOlderVersionsOffline()
    {
        // Aucune lecture du dépôt : la source ouvre la ressource de l'assembly DockPad.
        var host = new DockPadUpdateDialogHost();
        var notes = await host.NotesSource.GetNotesAsync();
        Assert.Same(host.NotesSource, DockPadUpdates.ServiceOptions.NotesSource);
        var history = new UpdateHistory(notes, "1.36.0", "1.35.0");
        Assert.Equal(new[] { "1.36.0", "1.35.3", "1.35.2", "1.35.1", "1.35.0" },
            history.Versions.Take(5).Select(v => v.Version));
        Assert.Contains(history.Versions, v => v.Version == "1.34.0");
        Assert.Equal(4, history.NewsCount);
        Assert.Equal(6, history.FixCount);
        Assert.Equal(new DateOnly(2026, 12, 23), history.InstalledNotes.Date);
        Assert.Contains(history.InstalledNotes.Blocks, b => b.Title == "Créer une tuile en une saisie");
        Assert.Equal("https://github.com/syl-craft/DockPad/releases/tag/v1.35.2", host.ReleasePage("1.35.2"));
    }

    [Fact]
    public async Task FirstUpgradeFromMue08UsesNewHostHistoryInsteadOfTargetOnlyReceipt()
    {
        var store = new MemoryUpdatePendingStore
        {
            ExpectedVersion = "1.36.0",
            Installation = new("1.35.0", "1.36.0", DateTimeOffset.UtcNow, "### Nouveautés\n- Notes de la cible seulement"),
        };
        using var updates = new UpdateService(new FakeUpdateBackend { CurrentVersion = "1.36.0" }, new() { PendingStore = store });
        var outcome = updates.VerifyLaunch();
        var history = await updates.GetHistoryAsync(outcome, new DockPadUpdateDialogHost().NotesSource);
        Assert.Equal(UpdateLaunchResult.Succeeded, outcome.Result);
        Assert.Equal(4, history.NewsCount);
        Assert.Equal(6, history.FixCount);
        Assert.Contains(history.Versions, v => v.Version == "1.35.0");
    }

    [Fact]
    public async Task EmbeddedSourceHonorsCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ChangelogNotesSource.Instance.GetNotesAsync(cancellation.Token));
    }
}
