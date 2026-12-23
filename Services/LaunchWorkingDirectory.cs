using System;
using System.IO;

namespace DockPad.Services;

/// <summary>Un enfant ne doit jamais retenir le dossier que Velopack doit remplacer.</summary>
public static class LaunchWorkingDirectory
{
    public static string For(string? executable = null, string? preferredDirectory = null) =>
        For(executable == null ? null : ResolveExecutable(executable),
            preferredDirectory == null ? null : Environment.ExpandEnvironmentVariables(preferredDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            AppContext.BaseDirectory, Directory.Exists);

    /// <summary>Développe un chemin de programme ; les noms du PATH et les URI restent au shell.</summary>
    public static string ResolveExecutable(string executable)
    {
        string expanded = Environment.ExpandEnvironmentVariables(executable.Trim().Trim('"'));
        if (Uri.TryCreate(expanded, UriKind.Absolute, out var uri) && !uri.IsFile) return expanded;
        return expanded.IndexOfAny(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }) >= 0
            ? Path.GetFullPath(expanded, AppContext.BaseDirectory)
            : expanded;
    }

    /// <summary>
    /// Décision pure : dossier demandé, dossier du programme connu, puis profil utilisateur.
    /// Les chemins relatifs sont ancrés à l'application, jamais au dossier courant du processus.
    /// Le prédicat d'existence est fourni pour pouvoir vérifier la règle sans toucher au disque.
    /// </summary>
    public static string For(string? executable, string? preferredDirectory, string userProfile,
        string applicationDirectory, Func<string, bool> directoryExists)
    {
        string installation = Path.TrimEndingDirectorySeparator(Path.GetFullPath(applicationDirectory, applicationDirectory));
        // Le lanceur stable et ses paquets appartiennent aussi à l'installation.
        if (string.Equals(Path.GetFileName(installation), "current", StringComparison.OrdinalIgnoreCase))
            installation = Path.GetDirectoryName(installation) ?? installation;

        string? Allowed(string? directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) return null;
            try
            {
                string full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(
                    directory.Trim().Trim('"'), applicationDirectory));
                if (string.Equals(full, installation, StringComparison.OrdinalIgnoreCase)
                    || full.StartsWith(Path.EndsInDirectorySeparator(installation) ? installation : installation + Path.DirectorySeparatorChar,
                        StringComparison.OrdinalIgnoreCase)) return null;
                return directoryExists(full) ? full : null;
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException
                or UnauthorizedAccessException)
            {
                return null;
            }
        }

        if (Allowed(preferredDirectory) is { } preferred) return preferred;
        // Un nom nu et une URI ne désignent pas un exécutable dont le dossier est connu.
        if (!string.IsNullOrWhiteSpace(executable))
        {
            try
            {
                string expanded = executable.Trim().Trim('"');
                if (Path.IsPathFullyQualified(expanded) && Allowed(Path.GetDirectoryName(expanded)) is { } folder)
                    return folder;
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException) { }
        }
        return Allowed(userProfile) ?? throw new DirectoryNotFoundException("No working directory outside the installation is available.");
    }
}
