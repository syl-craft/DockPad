using System.IO;

namespace DockPad.Services;

/// <summary>Libère current\ avant tout relais, chargement WPF ou démarrage MCP.</summary>
// Mue 0.8.0 LeaveInstallDirectory ne prévoit ni repli Temp ni journalisation : garder cette mécanique unique.
internal static class StartupWorkingDirectory
{
    public static void Initialize()
    {
        List<Exception>? warnings = null;
        Change(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Path.GetTempPath(),
            AppContext.BaseDirectory, Directory.SetCurrentDirectory, ex => (warnings ??= []).Add(ex));
        if (warnings == null) return;

        // Le chemin rapide n'initialise pas le journal. Seul un échec en paie le coût.
        LogService.Init();
        try
        {
            foreach (var warning in warnings)
                LogService.Warn(warning, "Impossible de changer le dossier de travail au démarrage");
        }
        finally { LogService.Shutdown(); }
    }

    internal static void Change(string userProfile, string fallback, string applicationDirectory,
        Action<string> changeDirectory, Action<Exception> warn)
    {
        foreach (string candidate in new[] { userProfile, fallback })
        {
            try
            {
                string directory = LaunchWorkingDirectory.For(null, null, candidate, applicationDirectory, Directory.Exists);
                changeDirectory(directory);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException
                or NotSupportedException or System.Security.SecurityException)
            {
                warn(ex);
            }
        }
    }
}
