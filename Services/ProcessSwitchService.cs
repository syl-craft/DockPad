using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using DockPad.Models;

namespace DockPad.Services;

public static class ProcessSwitchService
{
    public static void SwitchOrLaunch(ProcessSwitchConfig config)
    {
        if (config.SearchMode == ProcessSearchMode.ByWindowTitle)
        {
            SwitchOrLaunchByWindowTitle(config);
            return;
        }

        string procName = Path.GetFileNameWithoutExtension(config.ProcessName);
        var window = FindProcessWindow(ProcessWindows(procName), config.Parameters);
        if (window != IntPtr.Zero)
        {
            BringToFront(window);
            return;
        }

        Process.Start(new ProcessStartInfo(LaunchWorkingDirectory.ResolveExecutable(config.Executable), config.Parameters)
        {
            UseShellExecute = true,
            WorkingDirectory = LaunchWorkingDirectory.For(config.Executable),
        });
    }

    internal static IntPtr FindProcessWindow(IEnumerable<(IntPtr Handle, string? CommandLine)> windows, string parameters)
    {
        foreach (var window in windows)
        {
            if (window.Handle == IntPtr.Zero) continue;
            if (window.CommandLine == null) continue;
            bool matchesParameters = string.IsNullOrWhiteSpace(parameters)
                || window.CommandLine.Contains(parameters, StringComparison.OrdinalIgnoreCase);
            if (matchesParameters) return window.Handle;
        }
        return IntPtr.Zero;
    }

    private static IEnumerable<(IntPtr Handle, string? CommandLine)> ProcessWindows(string processName)
    {
        var processes = Process.GetProcessesByName(processName);
        try
        {
            foreach (var proc in processes)
            {
                IntPtr handle;
                string? commandLine;
                try
                {
                    handle = proc.MainWindowHandle;
                    if (handle == IntPtr.Zero) continue;
                    commandLine = GetCommandLine(proc.Id);
                }
                // Un processus peut disparaître ou refuser la lecture entre l'énumération et WMI.
                catch { continue; }
                yield return (handle, commandLine);
            }
        }
        finally
        {
            foreach (var proc in processes) proc.Dispose();
        }
    }

    // ── Recherche par titre de fenêtre ────────────────────────────────────────

    private static void SwitchOrLaunchByWindowTitle(ProcessSwitchConfig config)
    {
        IntPtr found = FindWindowByTitle(config.ProcessName);
        if (found != IntPtr.Zero)
        {
            BringToFront(found);
            return;
        }

        // Fenêtre non trouvée → lancer
        Process.Start(new ProcessStartInfo(LaunchWorkingDirectory.ResolveExecutable(config.Executable), config.Parameters)
        {
            UseShellExecute = true,
            WorkingDirectory = LaunchWorkingDirectory.For(config.Executable),
        });
    }

    private static IntPtr FindWindowByTitle(string titleFragment)
    {
        if (string.IsNullOrWhiteSpace(titleFragment)) return IntPtr.Zero;

        IntPtr result = IntPtr.Zero;
        EnumWindows((hWnd, _) =>
        {
            if (!IsWindowVisible(hWnd)) return true;
            var sb = new StringBuilder(256);
            GetWindowText(hWnd, sb, sb.Capacity);
            if (sb.ToString().Contains(titleFragment, StringComparison.OrdinalIgnoreCase))
            {
                result = hWnd;
                return false; // stopper l'énumération
            }
            return true;
        }, IntPtr.Zero);
        return result;
    }

    // ── Utilitaires ───────────────────────────────────────────────────────────

    private static string? GetCommandLine(int pid)
    {
        using var searcher = new ManagementObjectSearcher(
            $"SELECT CommandLine FROM Win32_Process WHERE ProcessId = {pid}");
        foreach (ManagementObject obj in searcher.Get())
            return obj["CommandLine"]?.ToString();
        return null;
    }

    private static void BringToFront(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero) return;
        if (IsIconic(hWnd)) ShowWindow(hWnd, 9); // SW_RESTORE
        // Windows refuse le premier plan quand DockPad ne l'a pas, depuis le Stream Dock surtout : la
        // fenêtre clignote alors dans la barre des tâches. Un dialogue à chaque touche serait pire.
        if (!SetForegroundWindow(hWnd))
            LogService.Warn("Bascule vers un processus : Windows a refusé le premier plan.");
    }

    // ── P/Invoke ──────────────────────────────────────────────────────────────

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern int  GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
}
