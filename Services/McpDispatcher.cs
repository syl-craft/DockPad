using System.Text.Json;
using DockPad.Models;

namespace DockPad.Services;

/// <summary>
/// Traite une requête MCP reçue sur le pipe : options → service d'action → journal → réponse JSON.
/// Requête : {"tool":"dockpad_...","args":{...}} — Réponse : {"ok":bool,"data":...,"error":...}.
/// </summary>
public static class McpDispatcher
{
    /// <summary>
    /// Mutation enregistrée ; chaque abonné reste isolé des erreurs des autres.
    /// </summary>
    public static event Action? Mutated;

    private static readonly HashSet<string> DeleteTools =
        ["dockpad_shortcut_delete", "dockpad_page_delete", "dockpad_rule_delete"];
    private static readonly HashSet<string> ReadTools =
        ["dockpad_grid_get", "dockpad_browser_list", "dockpad_rule_list", "dockpad_usage_get"];

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    public static string Handle(string requestJson, McpConfig? configOverride = null)
    {
        string tool = "?", summary = "";
        try
        {
            using var doc = JsonDocument.Parse(requestJson);
            tool = doc.RootElement.GetProperty("tool").GetString() ?? "?";
            JsonElement args = doc.RootElement.TryGetProperty("args", out var a) ? a.Clone() : default;
            summary = Summarize(args);

            var config = configOverride ?? McpConfigService.Load();
            if (!config.Enabled)
                return Refused(tool, summary, "Le serveur MCP est désactivé dans les options de DockPad.");
            if (DeleteTools.Contains(tool) && !config.AllowDelete)
                return Refused(tool, summary,
                    "La suppression via MCP est désactivée (fenêtre Serveur MCP → Options).");

            var result = Execute(tool, args);
            McpLogService.Add(tool, summary,
                result.Ok ? McpLogStatus.Success : McpLogStatus.Error, result.Error);
            if (result.Ok) DiscoveryService.Complete("O12");
            if (result.Ok && !ReadTools.Contains(tool)) RaiseMutated();
            return Serialize(result);
        }
        catch (Exception ex)
        {
            LogService.Warn(ex, $"Requête MCP invalide ({tool})");
            McpLogService.Add(tool, summary, McpLogStatus.Error, ex.Message);
            return Serialize(ActionResult.Fail($"Requête invalide : {ex.Message}"));
        }
    }

    public static void RaiseMutated()
    {
        var subscribers = Mutated;
        if (subscribers == null) return;
        foreach (Action subscriber in subscribers.GetInvocationList())
        {
            try { subscriber(); }
            catch (Exception ex) { LogService.Warn(ex, "Échec d’un abonné à une mutation MCP."); }
        }
    }

    /// <summary>
    /// Grille visée par la requête. Absente = les raccourcis, donc les appels existants ne changent
    /// pas de sens ; une valeur inconnue lève, et <see cref="Handle"/> en fait un refus nommé.
    /// </summary>
    private static TileFiles Files(JsonElement args) =>
        TileStore.FilesFor(TileStore.Parse(OptString(args, "target")));

    /// <summary>
    /// Déplacer dans la grille, ou d'une grille à l'autre : c'est <c>toTarget</c> qui tranche.
    /// </summary>
    /// <remarks>
    /// <c>toTarget</c> absent — ou égal à <c>target</c> — vaut le comportement d'avant, <c>toPage</c>
    /// compris. Différent, la tuile change de grille et se pose à la première case libre : les
    /// deux grilles ont leurs propres pages, donc une position d'arrivée n'aurait pas de sens.
    /// </remarks>
    private static ActionResult MoveOrTransfer(JsonElement args)
    {
        var from = TileStore.Parse(OptString(args, "target"));
        var to = OptString(args, "toTarget") is { } named ? TileStore.Parse(named) : from;

        if (to == from)
        {
            int? toSlot = OptInt(args, "toSlot");
            // toPage reste requis hors sous-case ; vers une sous-case, il vaut par défaut la page de départ.
            int toPage = toSlot is null ? ReqInt(args, "toPage") : OptInt(args, "toPage") ?? ReqInt(args, "page");
            return ShortcutActionService.Move(
                ReqInt(args, "page"), ReqInt(args, "row"), ReqInt(args, "col"),
                toPage, OptInt(args, "toRow"), OptInt(args, "toCol"),
                TileStore.FilesFor(from), OptInt(args, "slot"), toSlot);
        }

        return ShortcutActionService.Transfer(
            ReqInt(args, "page"), ReqInt(args, "row"), ReqInt(args, "col"),
            TileStore.FilesFor(from), TileStore.FilesFor(to), OptInt(args, "slot"));
    }

    private static TileLayout? OptLayout(JsonElement args) =>
        OptString(args, "layout") is not { } raw ? null
        : Enum.TryParse<TileLayout>(raw, ignoreCase: true, out var layout) && Enum.IsDefined(layout)
            && !int.TryParse(raw, out _)
            ? layout
            : throw new JsonException($"layout inconnu « {raw} » : Simple, Quad ou TwoPlusFour");

    private static ActionResult Execute(string tool, JsonElement args) => tool switch
    {
        "dockpad_grid_get"        => ShortcutActionService.GetGrid(OptInt(args, "page"), Files(args)),
        "dockpad_shortcut_add"    => ShortcutActionService.Add(
                                         Deserialize<List<ShortcutAddItem>>(args, "items")
                                         ?? throw new JsonException("items requis"), Files(args)),
        "dockpad_shortcut_update" => ShortcutActionService.Update(
                                         ReqInt(args, "page"), ReqInt(args, "row"), ReqInt(args, "col"),
                                         Deserialize<ShortcutUpdate>(args, "changes") ?? new ShortcutUpdate(),
                                         Files(args), OptInt(args, "slot")),
        "dockpad_shortcut_move"   => MoveOrTransfer(args),
        "dockpad_shortcut_delete" => ShortcutActionService.Delete(
                                         ReqInt(args, "page"), ReqInt(args, "row"), ReqInt(args, "col"),
                                         Files(args), OptInt(args, "slot")),
        "dockpad_group_set"       => ShortcutActionService.GroupSet(
                                         ReqInt(args, "page"), ReqInt(args, "row"), ReqInt(args, "col"),
                                         OptLayout(args), OptString(args, "name"), OptString(args, "color"),
                                         Files(args)),
        "dockpad_page_add"        => PageActionService.Add(OptString(args, "iconPath"), Files(args)),
        // iconPath : propriété absente = inchangé ; "" = retirer (mappé vers null) ; chemin = nouvelle icône
        "dockpad_page_update"     => PageActionService.Update(
                                         ReqInt(args, "index"),
                                         iconProvided: args.ValueKind == JsonValueKind.Object
                                                       && args.TryGetProperty("iconPath", out _),
                                         OptString(args, "iconPath") is { Length: > 0 } ip ? ip : null,
                                         OptInt(args, "newIndex"), Files(args)),
        "dockpad_page_delete"     => PageActionService.Delete(ReqInt(args, "index"), Files(args)),
        "dockpad_browser_list"    => BrowserActionService.ListBrowsers(),
        "dockpad_browser_update"  => BrowserActionService.UpdateBrowser(
                                         ReqString(args, "id"),
                                         Deserialize<BrowserUpdate>(args, "changes") ?? new BrowserUpdate()),
        "dockpad_rule_list"       => BrowserActionService.ListRules(),
        "dockpad_rule_add"        => BrowserActionService.AddRule(
                                         ReqString(args, "host"), ReqString(args, "browserId")),
        "dockpad_rule_delete"     => BrowserActionService.DeleteRule(ReqString(args, "host")),
        "dockpad_usage_get"       => UsageActionService.GetQuotas(OptString(args, "provider")),
        _ => ActionResult.Fail($"Outil inconnu : {tool}"),
    };

    // ───────────── Aides ─────────────

    private static string Serialize(ActionResult r) =>
        JsonSerializer.Serialize(new { ok = r.Ok, data = r.Data, error = r.Error }, JsonOpts);

    private static string Refused(string tool, string summary, string message)
    {
        McpLogService.Add(tool, summary, McpLogStatus.Refused, message);
        return Serialize(ActionResult.Fail(message));
    }

    private static string Summarize(JsonElement args) =>
        args.ValueKind is JsonValueKind.Object or JsonValueKind.Array
            ? args.GetRawText() is { Length: > 120 } raw ? raw[..120] + "…" : args.GetRawText()
            : "";

    private static int ReqInt(JsonElement args, string name) =>
        args.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number
            ? v.GetInt32() : throw new JsonException($"{name} (entier) requis");

    private static int? OptInt(JsonElement args, string name) =>
        args.ValueKind == JsonValueKind.Object
        && args.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number
            ? v.GetInt32() : null;

    private static string ReqString(JsonElement args, string name) =>
        args.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()! : throw new JsonException($"{name} (chaîne) requis");

    private static string? OptString(JsonElement args, string name) =>
        args.ValueKind == JsonValueKind.Object
        && args.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() : null;

    private static T? Deserialize<T>(JsonElement args, string name) =>
        args.ValueKind == JsonValueKind.Object && args.TryGetProperty(name, out var v)
            ? v.Deserialize<T>(JsonOpts) : default;
}
