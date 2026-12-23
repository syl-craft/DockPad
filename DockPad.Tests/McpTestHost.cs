using DockPad.Mcp;
using DockPad.Services;

namespace DockPad.Tests;

/// <summary>Héberge uniquement le relais testé : aucune Application WPF, aucun lancement de DockPad.</summary>
internal static class McpTestHost
{
    public static async Task<int> Main(string[] args)
    {
        if (args is not ["--mcp-test-host"]) return 2;
        // Le profil de fixture est fourni par le test parent avant le démarrage du processus.
        StartupWorkingDirectory.Initialize();
        LogService.Init();
        try
        {
            await McpRelay.RunAsync();
            return 0;
        }
        finally { LogService.Shutdown(); }
    }
}
