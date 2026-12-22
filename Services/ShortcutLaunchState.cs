using System.ComponentModel;
using System.Threading.Tasks;
using DockPad.Models;

namespace DockPad.Services;

/// <summary>
/// Une seule demande à la fois ; l'erreur reste visible jusqu'à la demande suivante.
/// </summary>
public sealed class ShortcutLaunchState : INotifyPropertyChanged
{
    public bool IsRunning { get; private set; }
    public Exception? Error { get; private set; }
    public string Name { get; private set; } = "";
    public bool HasError => Error != null;
    public bool HasFeedback => IsRunning || HasError;
    public string Status
    {
        get
        {
            if (IsRunning) return Loc.F("Quick_LaunchPending", Name);
            if (Error == null) return "";
            return Loc.F("Quick_LaunchFailed", Name, Error.Message);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public void RefreshText() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Status)));

    public async Task<bool> RunAsync(ShortcutEntry entry, Func<ShortcutEntry, Task> launch)
    {
        if (IsRunning) return false;

        Name = entry.Name;
        Error = null;
        IsRunning = true;
        Notify();
        LogService.Info($"Lancement du raccourci « {entry.Name} » ({entry.Type}) : début.");
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            await launch(entry);
            LogService.Info($"Lancement du raccourci « {entry.Name} » ({entry.Type}) : demande terminée en {elapsed.ElapsedMilliseconds} ms.");
            return true;
        }
        catch (Exception ex)
        {
            Error = ex;
            LogService.Error(ex, $"Exécution du raccourci « {entry.Name} » ({entry.Type}) après {elapsed.ElapsedMilliseconds} ms");
            return false;
        }
        finally
        {
            IsRunning = false;
            Notify();
        }
    }

    private void Notify() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
}
