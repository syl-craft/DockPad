using DockPad.Models;
using DockPad.Services;

namespace DockPad.Tests;

/// <summary>
/// Le lancement signale son début avant l'effet, refuse les demandes concurrentes et conserve les erreurs.
/// </summary>
public class ShortcutLaunchStateTests
{
    [Fact]
    public async Task LancementLent_SignaleImmediatementPuisEffaceLeFeedback()
    {
        var state = new ShortcutLaunchState();
        var completion = new TaskCompletionSource();
        var entry = new ShortcutEntry { Name = "Editeur" };

        var running = state.RunAsync(entry, _ => completion.Task);

        Assert.True(state.IsRunning);
        Assert.True(state.HasFeedback);
        Assert.Contains(entry.Name, state.Status);
        Assert.False(running.IsCompleted);
        completion.SetResult();
        Assert.True(await running);
        Assert.False(state.IsRunning);
        Assert.False(state.HasFeedback);
        Assert.Empty(state.Status);
    }

    [Fact]
    public async Task DemandesConcurrentes_UnSeulLancement()
    {
        var state = new ShortcutLaunchState();
        var completion = new TaskCompletionSource();
        int calls = 0;
        Task Launch(ShortcutEntry _) { calls++; return completion.Task; }
        var entry = new ShortcutEntry { Name = "Editeur" };

        var first = state.RunAsync(entry, Launch);
        Assert.False(await state.RunAsync(entry, Launch));

        Assert.Equal(1, calls);
        completion.SetResult();
        Assert.True(await first);
    }

    [Fact]
    public async Task Echec_EstVisibleEtLaDemandeSuivantePeutReussir()
    {
        var state = new ShortcutLaunchState();
        var entry = new ShortcutEntry { Name = "Editeur" };
        var failure = new InvalidOperationException("Indisponible");

        Assert.False(await state.RunAsync(entry, _ => throw failure));

        Assert.Same(failure, state.Error);
        Assert.False(state.IsRunning);
        Assert.True(state.HasError);
        Assert.True(state.HasFeedback);
        Assert.Contains(entry.Name, state.Status);
        Assert.Contains(failure.Message, state.Status);
        Assert.True(await state.RunAsync(entry, _ => Task.CompletedTask));
        Assert.False(state.HasFeedback);
        Assert.Null(state.Error);
    }

    [Fact]
    public void BasculeSansConfiguration_SignaleUneErreur()
    {
        var entry = new ShortcutEntry { Type = ShortcutType.SwitchToProcess };
        Assert.Throws<InvalidOperationException>(() => ShortcutLauncher.Launch(entry));
    }
}
