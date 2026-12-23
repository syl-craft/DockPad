using DockPad.Models;

namespace DockPad.Services;

/// <summary>Une écriture par nouveau geste, sans dépendance à une fenêtre ou à son thread.</summary>
public static class DiscoveryService
{
    public static event Action<string?>? Changed;
    public static void Complete(string id)
    {
        if (!DiscoveryProgress.IsStep(id)) return;
        bool changed = false;
        try
        {
            lock (ConfigLock.Gate)
            {
                if (AppSettingsService.Current.Discovery.Completed.Contains(id)) return;
                AppSettingsService.Update(s => changed = s.Discovery.Complete(id));
            }
            if (changed) Notify(id);
        }
        catch (Exception ex) { LogService.Warn(ex, "Enregistrement de la découverte de DockPad"); }
    }
    /// <summary>Coche ou décoche une étape à la main, depuis le panneau.</summary>
    public static void SetCompleted(string id, bool done)
    {
        if (done) { Complete(id); return; }
        bool changed = false;
        try
        {
            lock (ConfigLock.Gate)
                AppSettingsService.Update(s => changed = s.Discovery.Uncomplete(id));
            if (changed) Notify(null);
        }
        catch (Exception ex) { LogService.Warn(ex, "Enregistrement de la découverte de DockPad"); }
    }
    public static void SetDisplay(bool collapsed, bool dismissed = false)
    {
        AppSettingsService.Update(s => { s.Discovery.Collapsed = collapsed; s.Discovery.Dismissed = dismissed; });
        Notify(null);
    }
    private static void Notify(string? id)
    {
        if (Changed is not { } subscribers) return;
        foreach (Action<string?> subscriber in subscribers.GetInvocationList())
            try { subscriber(id); }
            catch (Exception ex) { LogService.Warn(ex, "Actualisation du panneau de découverte"); }
    }
}
