using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Mue;

namespace DockPad.Services.UpdateHost;

/// <summary>Historique livré avec cette version, disponible sans réseau ni fichier annexe.</summary>
public sealed class ChangelogNotesSource : IUpdateNotesSource
{
    public static ChangelogNotesSource Instance { get; } = new();
    private static readonly Lazy<IReadOnlyList<UpdateVersionNotes>> Notes = new(() =>
    {
        using var stream = typeof(ChangelogNotesSource).Assembly.GetManifestResourceStream("DockPad.CHANGELOG.md")
            ?? throw new InvalidOperationException("Embedded CHANGELOG is missing");
        using var reader = new StreamReader(stream);
        return UpdateHistory.ParseChangelog(reader.ReadToEnd());
    });

    private ChangelogNotesSource() { }

    public Task<IReadOnlyList<UpdateVersionNotes>> GetNotesAsync(CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        return Task.FromResult(Notes.Value);
    }
}
