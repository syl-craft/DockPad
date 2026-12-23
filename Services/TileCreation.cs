using System.IO;
using System.Text.RegularExpressions;
using DockPad.Models;

namespace DockPad.Services;

/// <summary>Décisions de création, sans WPF ni accès au disque. Les faits viennent de l'appelant.</summary>
public static class TileCreation
{
    public static string Clean(string? source) => (source ?? "").Trim().Trim('"');
    public static bool IsPath(string source) => Regex.IsMatch(source, @"^(?:[a-z]:[\\/]|\\\\|%\w+%|\.{1,2}[\\/])", RegexOptions.IgnoreCase);
    public static bool IsUrl(string source) => TryUrl(source, out _);
    public static bool TryUrl(string source, out Uri? uri)
    {
        source = Clean(source);
        if (!source.Contains("://") && Regex.IsMatch(source, @"^(?:www\.|[\w-]+\.(?:com|fr|io|dev|org|net)(?:/|$))", RegexOptions.IgnoreCase))
            source = "https://" + source;
        return Uri.TryCreate(source, UriKind.Absolute, out uri) && uri.Scheme is "http" or "https"
            && !string.IsNullOrWhiteSpace(uri.Host) && !source.Any(char.IsWhiteSpace);
    }

    public static string Executable(string source)
    {
        source = source.Trim();
        if (source.StartsWith('"') && source.IndexOf('"', 1) is var end && end > 0) return source[1..end];
        var match = Regex.Match(source, @"^(.+?\.(?:exe|lnk|bat|cmd|ps1))(?=\s|$)", RegexOptions.IgnoreCase);
        return match.Success ? match.Groups[1].Value : source;
    }

    public static ShortcutType? Detect(string source, bool directoryExists = false)
    {
        var clean = Clean(source);
        if (clean.Length == 0) return null;
        if (TryUrl(clean, out _) || Regex.IsMatch(clean, @"^https?://", RegexOptions.IgnoreCase)) return ShortcutType.OpenUrl;
        if (directoryExists) return ShortcutType.OpenFolder;
        if (Regex.IsMatch(Executable(source), @"\.(exe|lnk|bat|cmd|ps1)$", RegexOptions.IgnoreCase)) return ShortcutType.RunCommand;
        return IsPath(clean) && !Path.HasExtension(clean) ? ShortcutType.OpenFolder : ShortcutType.RunCommand;
    }

    /// <returns>Clé de traduction d'erreur, ou null. Les chemins relatifs restent des commandes libres.</returns>
    public static string? Validate(ShortcutType? type, string source, bool directoryExists, bool fileExists,
        string terminalDirectory = "", bool terminalDirectoryExists = false, bool terminalAvailable = true, bool windowSelected = false)
    {
        if (type is null) return "Creation_Required";
        if (type == ShortcutType.OpenTerminal)
            return !terminalAvailable ? "Quick_NoTerminal" : terminalDirectory.Length > 0 && !terminalDirectoryExists ? "Creation_FolderMissing" : null;
        if (type == ShortcutType.SwitchToProcess) return windowSelected ? null : "Creation_SelectWindow";
        if (string.IsNullOrWhiteSpace(source)) return "Creation_Required";
        if (type == ShortcutType.OpenUrl) return TryUrl(source, out _) ? null : "Creation_InvalidUrl";
        if (type == ShortcutType.OpenFolder) return directoryExists ? null : "Creation_FolderMissing";
        return IsPath(Executable(source)) && !fileExists ? "Creation_FileMissing" : null;
    }

    public static string GuessName(ShortcutType? type, string source)
    {
        var clean = Clean(source).TrimEnd('\\', '/');
        if (type == ShortcutType.OpenUrl && TryUrl(clean, out var uri)) return uri!.Host.Replace("www.", "");
        if (type == ShortcutType.RunCommand) clean = Executable(source);
        var last = clean.Split('\\', '/').LastOrDefault() ?? clean;
        return type == ShortcutType.RunCommand ? Path.GetFileNameWithoutExtension(last).Split(' ')[0] : last;
    }
}
