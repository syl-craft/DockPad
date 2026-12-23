using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using DockPad.Services;

namespace DockPad.Secrets;

/// <summary>Une organisation du coffre, telle que <c>bw list organizations</c> la rend.</summary>
public sealed class BwOrganization
{
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";
}

/// <summary>Une collection d'organisation, telle que <c>bw list collections</c> la rend.</summary>
public sealed class BwCollection
{
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public string? OrganizationId { get; set; }
}

/// <summary>Ce qu'un appel à la CLI a produit.</summary>
public sealed record CliResult(int ExitCode, string Stdout, string Stderr)
{
    public bool Ok => ExitCode == 0;
}

/// <summary>
/// Le seul point qui parle à <c>bw.exe</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Ni le mot de passe maître ni la clé de session ne passent par la ligne de commande.</b> Ils
/// vont dans <c>ProcessStartInfo.Environment</c>, qui n'appartient qu'au processus enfant : une
/// ligne de commande est lisible par tout autre processus de la machine — DockPad lui-même en lit
/// par WMI pour <c>SwitchToProcess</c>. Le script PowerShell d'origine passait
/// <c>--session $env:BW_SESSION</c> en argument, et posait <c>BW_PASSWORD</c> sur son propre
/// shell ; les deux sont corrigés ici, et une garde de test empêche la régression.
/// </para>
/// <para>
/// <c>UseShellExecute = false</c> et <c>ArgumentList</c> : aucun <c>cmd</c>, aucun
/// <c>powershell</c>, donc rien à échapper et aucune fenêtre console qui clignote.
/// </para>
/// <para>
/// <b>La sortie standard ne va jamais au journal</b> : elle porte les données du coffre. Seuls
/// l'erreur standard et le code de sortie sont des diagnostics.
/// </para>
/// </remarks>
public static class BitwardenCli
{
    /// <summary>Au-delà, on rend la main : un Vaultwarden injoignable ne doit pas figer la fenêtre.</summary>
    public const int TimeoutSeconds = 60;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    // ───────────── Localisation ─────────────

    /// <summary>
    /// Le chemin de <c>bw.exe</c> : celui qui est réglé s'il existe, sinon le <c>PATH</c>, sinon
    /// l'arborescence WinGet.
    /// </summary>
    /// <remarks>
    /// <b>Un chemin réglé qui n'existe plus retombe sur la détection</b>, et ce n'est pas de la
    /// complaisance : le dossier d'installation WinGet porte un identifiant de version, donc un
    /// chemin enregistré devient faux à la première mise à jour de la CLI. Le cas se produira.
    /// </remarks>
    public static string? FindExecutable(string configured, string pathVariable, string wingetRoot)
    {
        if (!string.IsNullOrWhiteSpace(configured))
        {
            try
            {
                var path = AppPaths.FromApplication(Environment.ExpandEnvironmentVariables(configured.Trim().Trim('"')));
                if (File.Exists(path)) return path;
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException)
            {
                LogService.Warn(ex, "Chemin de la CLI Bitwarden invalide");
            }
        }

        foreach (var dir in pathVariable.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                var candidate = AppPaths.FromApplication(Path.Combine(dir.Trim().Trim('"'), "bw.exe"));
                if (File.Exists(candidate)) return candidate;
            }
            catch (ArgumentException)
            {
                // Le PATH d'une machine réelle porte des entrées mortes et des caractères illégaux.
            }
        }

        if (string.IsNullOrWhiteSpace(wingetRoot) || !Directory.Exists(wingetRoot)) return null;

        try
        {
            return Directory
                .EnumerateFiles(wingetRoot, "bw.exe", SearchOption.AllDirectories)
                .FirstOrDefault();
        }
        catch (Exception ex)
        {
            Services.LogService.Warn(ex, "Recherche de bw.exe sous WinGet");
            return null;
        }
    }

    /// <summary>Le chemin résolu depuis les réglages, ou <c>null</c> si la CLI est introuvable.</summary>
    public static string? Locate(string configured) => FindExecutable(
        configured,
        Environment.GetEnvironmentVariable("PATH") ?? "",
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            @"Microsoft\WinGet\Packages"));

    // ───────────── Décodage ─────────────

    /// <summary>Le statut rendu par <c>bw status</c>, ou <c>null</c> si la sortie est illisible.</summary>
    /// <remarks>
    /// On repart du premier <c>{</c> : la CLI préfixe parfois sa sortie d'un avertissement de mise
    /// à jour, qui ferait échouer une désérialisation appliquée à la ligne entière.
    /// </remarks>
    public static string? ParseStatus(string stdout)
    {
        var json = FromFirstBrace(stdout, '{');
        if (json is null) return null;

        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("status", out var status) ? status.GetString() : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>
    /// La date de dernière synchronisation, ou <c>null</c> si le coffre n'en a jamais eu.
    /// </summary>
    /// <remarks>
    /// La CLI travaille sur un <b>cache local</b> : cette date dit si ce qu'on s'apprête à lire est
    /// à jour. Un item ajouté au coffre après elle n'existe pas encore pour <c>bw list items</c> —
    /// c'est la confusion la plus coûteuse de cette fonctionnalité, et l'afficher la désamorce.
    /// </remarks>
    public static DateTime? ParseLastSync(string stdout)
    {
        var json = FromFirstBrace(stdout, '{');
        if (json is null) return null;

        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("lastSync", out var last)
                && last.ValueKind == JsonValueKind.String
                && DateTime.TryParse(last.GetString(), System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal,
                    out var parsed)
                ? parsed
                : null;
        }
        catch (JsonException) { return null; }
    }

    public static IReadOnlyList<BwItem> ParseItems(string stdout) => ParseArray<BwItem>(stdout);

    /// <summary>
    /// La lecture d'une pièce jointe sur stdout. Sans <c>--raw</c>, la CLI l'écrirait dans le dossier
    /// courant ; et elle reçoit l'identifiant, la CLI cherchant sinon une sous-chaîne du nom.
    /// </summary>
    public static string[] AttachmentArguments(SecretAttachmentRead read) =>
        ["get", "attachment", read.AttachmentId, "--itemid", read.ItemId, "--raw"];

    public static IReadOnlyList<BwOrganization> ParseOrganizations(string stdout) =>
        ParseArray<BwOrganization>(stdout);

    public static IReadOnlyList<BwCollection> ParseCollections(string stdout) =>
        ParseArray<BwCollection>(stdout);

    private static IReadOnlyList<T> ParseArray<T>(string stdout)
    {
        var json = FromFirstBrace(stdout, '[');
        if (json is null) return [];

        try { return JsonSerializer.Deserialize<List<T>>(json, JsonOpts) ?? []; }
        catch (JsonException) { return []; }
    }

    /// <summary>
    /// La fiche rendue par <c>bw get item</c>, à partir de sa première accolade, ou <c>null</c>.
    /// </summary>
    /// <remarks>
    /// Même découpe que les autres lectures : la CLI peut faire précéder son JSON d'un
    /// avertissement, et <see cref="BwItemPatch.AddFields"/> ne saurait pas le lire.
    /// </remarks>
    public static string? ItemJson(string stdout) => FromFirstBrace(stdout, '{');

    private static string? FromFirstBrace(string stdout, char brace)
    {
        var start = stdout.IndexOf(brace);
        return start < 0 ? null : stdout[start..];
    }

    // ───────────── Exécution ─────────────

    /// <summary>
    /// Lance la CLI. <paramref name="secretEnvironment"/> est le <b>seul</b> chemin par lequel un
    /// mot de passe ou une clé de session atteint le processus, et <paramref name="stdin"/> le seul
    /// par lequel une fiche l'atteint.
    /// </summary>
    /// <param name="stdin">
    /// Une fiche encodée pour <c>bw create</c> ou <c>bw edit</c>. Jamais en argument : une ligne de
    /// commande est lisible de tout processus de la machine. L'écriture est couverte par le même
    /// délai et le même arrêt forcé que le reste de l'appel — une annulation pendant l'écriture ne
    /// doit pas laisser bw.exe vivant avec une clé de session déverrouillée.
    /// </param>
    public static async Task<CliResult> RunAsync(
        string exe,
        IReadOnlyList<string> arguments,
        IReadOnlyDictionary<string, string> secretEnvironment,
        CancellationToken token,
        string? stdin = null)
    {
        var psi = new ProcessStartInfo(LaunchWorkingDirectory.ResolveExecutable(exe))
        {
            WorkingDirectory = LaunchWorkingDirectory.For(exe),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = stdin is not null,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        foreach (var argument in arguments) psi.ArgumentList.Add(argument);
        foreach (var (name, value) in secretEnvironment) psi.Environment[name] = value;

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException("The Bitwarden CLI could not be started.");

        // Lecture asynchrone des deux flux : `bw list items` remplit largement le tampon d'un pipe,
        // et attendre la fin du processus avant de lire l'interbloquerait. Démarrée avant l'écriture
        // sur l'entrée standard, pour la même raison : un `bw create item` qui écrirait déjà sur sa
        // sortie pendant qu'on lui envoie la fiche interbloquerait sans ces lectures en vol.
        var stdout = process.StandardOutput.ReadToEndAsync(token);
        var stderr = process.StandardError.ReadToEndAsync(token);

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));

        // L'écriture sur l'entrée standard vit dans CE `try` : une annulation pendant l'écriture —
        // le délai comme la fermeture de la fenêtre d'injection — doit tuer bw.exe comme une
        // annulation pendant l'attente de fin. Sans ça, un processus tenant une clé de session
        // déverrouillée survivrait à l'exception, sans que rien ne le referme.
        try
        {
            if (stdin is not null)
            {
                // Base64 : pur ASCII, donc indifférent à l'encodage de la console.
                await process.StandardInput.WriteAsync(stdin.AsMemory(), deadline.Token).ConfigureAwait(false);
                process.StandardInput.Close();
            }

            await process.WaitForExitAsync(deadline.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            try { process.Kill(entireProcessTree: true); } catch (Exception ex) { Services.LogService.Warn(ex, "Arrêt de bw.exe"); }
            throw;
        }

        return new CliResult(process.ExitCode,
            await stdout.ConfigureAwait(false),
            await stderr.ConfigureAwait(false));
    }
}
