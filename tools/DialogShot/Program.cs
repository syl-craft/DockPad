using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Application = System.Windows.Application;
using SolidColorBrush = System.Windows.Media.SolidColorBrush;
using System.Windows.Media.Imaging;
using DockPad;
using DockPad.Models;
using DockPad.Services;
using DockPad.Services.Localization;

namespace DialogShot;

/// <summary>
/// Capture une fenêtre de DockPad dans une langue donnée, hors process DockPad, pour vérifier un
/// rendu traduit sans lancer l'application.
/// </summary>
/// <remarks>
/// <para>
/// <c>DialogShot.exe &lt;fenêtre&gt; &lt;langue&gt; &lt;chemin.png&gt;</c> — par exemple
/// <c>DialogShot.exe settings en docs/screenshots/settings-en.png</c>.
/// </para>
/// <para>
/// <b>Rendu hors écran</b> (<c>Measure</c>/<c>Arrange</c> explicites, jamais <c>Show()</c>) : c'est
/// immédiat, ça n'ouvre rien à l'écran, et ça évite la boucle qui affame le dispatcher quand une
/// fenêtre de DockPad est affichée dans un hôte qui n'est pas l'application — voir la remarque de
/// <c>tools/UsageShot</c>.
/// </para>
/// <para>
/// <b>Profil de fixture</b> : <c>DOCKPAD_PROFILE_DIR</c> est posé avant tout accès aux services, donc
/// aucune capture ne lit ni n'écrit le profil réel de l'utilisateur.
/// </para>
/// </remarks>
internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Length < 3)
        {
            Console.WriteLine("usage : DialogShot <settings|settings-streamdock|updates|updates-idle|updates-unavailable|updates-checking|updates-available|updates-downloading|updates-ready|updates-preparing|updates-installing|updates-failed|update-blockers|update-blockers-partial|update-blockers-unavailable|update-blockers-incomplete|update-indicator|update-indicator-idle|ctxmenu|presets|mcp|usage-bottom|usage-right|usage-off|shortcut|entry|inject|inject-failed|inject-files|inject-partial|inject-choice|inject-create|inject-github|inject-github-sent|bindings|grid> <fr|en|qps-Ploc> <chemin.png> [onglet]");
            return;
        }

        var target = args[0];
        var lang = args[1];
        var outPath = Path.GetFullPath(args[2]);

        // Avant toute utilisation des services : AppPaths ne lit la variable qu'une fois.
        var fixture = Path.Combine(Path.GetTempPath(), "dockpad-dialogshot");
        Directory.CreateDirectory(fixture);
        Environment.SetEnvironmentVariable(AppPaths.OverrideVariable, fixture);
        WriteTerminalFixture(fixture);

        // Les ressources d'App.xaml, jamais le vrai démarrage (voir ShotApp).
        var app = DockPad.Tools.ShotApp.Create();
        // L'outil EST l'assembly d'entree, mais il montre les fenetres de DockPad : sans
        // cette pose, le pied de fenetre porterait la version de l'outil (v1.0.0).
        DockPad.Services.AppInfo.Initialize(typeof(App).Assembly);
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

        // Theme de capture : une variable d'environnement plutot qu'un argument, pour ne pas
        // deplacer les arguments des cibles existantes — comme DOCKPAD_SHOT_LANG.
        //
        // « dark-switch » reproduit le geste de l'utilisateur : basculer depuis les Options, donc
        // APRES que la fenetre existe. Ce n'est pas le meme chemin que « dark », qui applique le
        // theme avant toute fenetre — et une couleur deja resolue ne suivrait pas.
        var themeEnv = Environment.GetEnvironmentVariable("DOCKPAD_SHOT_THEME") ?? "";
        _switchAfterBuild = string.Equals(themeEnv, "dark-switch", StringComparison.OrdinalIgnoreCase);
        if (!_switchAfterBuild)
            DockPad.Services.ThemeService.Apply(
                string.Equals(themeEnv, "dark", StringComparison.OrdinalIgnoreCase));


        // Loc.Parse rend null sur une etiquette inconnue, ce qui vaudrait « automatique » et
        // capturerait silencieusement la mauvaise langue : ici on prefere le dire.
        var culture = Loc.Parse(lang);
        if (culture is null)
        {
            Console.WriteLine($"langue inconnue : {lang} (fr | en)");
            return;
        }
        Loc.SetCulture(culture);
        // OnStartup n'est jamais appele dans cet hote : c'est lui qui pose normalement la langue a
        // WPF, dont dependent les StringFormat de liaison.
        App.ApplyWpfLanguage();

        if (target == "pagination-review")
        {
            PaginationShots.Render(Path.GetDirectoryName(outPath)!);
            return;
        }

        if (target.StartsWith("icons-main"))
        {
            IconShots.Render(target, outPath);
            return;
        }

        if (target is "update-news-success" or "update-news-history")
        {
            ReleaseNotesShots.Render(target, outPath, args.Length > 3 && args[3] == "gif");
            return;
        }

        if (target.StartsWith("retouches-"))
        {
            CreationShots.Render(target, outPath, lang);
            return;
        }

        // Cible de verification, sans capture : monte les fenetres et ecoute la trace de liaison.
        if (target == "bindings")
        {
            Environment.ExitCode = CheckBindings();
            return;
        }

        // Cout d'un peuplement de la grille : le geste que refait chaque changement de page.
        if (target == "bench")
        {
            GridBench.Run(folders: args.Length < 3 || args[2] != "command");
            return;
        }

        // Overlay clavier deploye : la seule chose que les captures au repos ne montrent pas.
        if (target == "overlay")
        {
            OverlayShot.Render(args[2], firstHalf: true);
            return;
        }

        // Cablage de la grille de tuiles : ce que lisent le clic, le glissement et le depot.
        if (target == "grid")
        {
            Environment.ExitCode = GridCheck.Run();
            return;
        }

        Window window = target switch
        {
            "icons-picker" => new BrowserPickerWindow("https://example.org", new BrowsersConfig
                { AutoOpenSeconds = 0, Browsers = [new BrowserEntry { Id = "edge", Name = "Microsoft Edge", ExePath = @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe" }] }),
            "icons-info" => IconDialog(AppDialogType.Info),
            "icons-warning" => IconDialog(AppDialogType.Warning),
            "icons-error" => IconDialog(AppDialogType.Error),
            "icons-confirm" => IconDialog(AppDialogType.Confirm),
            "settings" => new SettingsDialog(),
            "settings-streamdock" => new SettingsDialog(SettingsTab.StreamDock),
            "updates" => UpdateShots.Create(),
            "updates-idle" => UpdateShots.Create(Mue.UpdateState.Idle),
            "updates-unavailable" => UpdateShots.Create(Mue.UpdateState.Unavailable),
            "updates-checking" => UpdateShots.Create(Mue.UpdateState.Checking),
            "updates-available" => UpdateShots.Create(),
            "updates-downloading" => UpdateShots.Create(Mue.UpdateState.Downloading),
            "updates-ready" => UpdateShots.Create(Mue.UpdateState.Ready),
            "updates-preparing" => UpdateShots.Create(Mue.UpdateState.Preparing),
            "updates-installing" => UpdateShots.Create(Mue.UpdateState.Installing),
            "updates-failed" => UpdateShots.Create(Mue.UpdateState.Failed),
            "update-install-searching" => UpdateShots.Installation("searching"),
            "update-install-blockers" => UpdateShots.Installation("blockers"),
            "update-install-closing" => UpdateShots.Installation("closing"),
            "update-install-relaunched" => UpdateShots.Installation("relaunched"),
            "update-install-installing" => UpdateShots.Installation("installing"),
            "update-install-succeeded" => UpdateShots.Installation("succeeded"),
            "update-install-failed" => UpdateShots.Installation("failed"),
            "update-blockers" => UpdateShots.Blockers(),
            "update-blockers-partial" => UpdateShots.Blockers(incomplete: true),
            "update-blockers-unavailable" or "update-blockers-incomplete" => UpdateShots.Blockers(unavailable: true),
            "update-indicator" => UpdateShots.Indicator(),
            "update-indicator-idle" => UpdateShots.Indicator(Mue.UpdateState.Idle),
            "ctxmenu" => new ContextMenuManagerWindow(),
            "presets" => new PresetsDialog(),
            "mcp" => new McpConfigDialog(),
            // Fenetre Usage IA : la config est ecrite dans le profil de fixture AVANT la fenetre, qui la relit.
            "usage-bottom" => UsageConfigWindow(UsagePlacement.Bottom),
            "usage-right" => UsageConfigWindow(UsagePlacement.Right, SideStripStyle.HeroStack),
            "usage-off" => UsageConfigWindow(UsagePlacement.Right, enabled: false),
            "terminals" => TerminalsWindow(),
            // Trois fenetres n'avaient aucune couverture de capture : celles d'ajout/modification
            // d'une tuile et d'une entree de registre. Un defaut de couleur y serait passe inapercu.
            "tile-new" => new NewTileDialog(readClipboard: false, allowNetworkPreview: false),
            "tile-folder" => new NewTileDialog(source: @"C:\Projets\Atlas", directoryExists: _ => true, readClipboard: false, allowNetworkPreview: false),
            "tile-error" => NewTileError(),
            "tile-url" => NewTileVariant(ShortcutType.OpenUrl),
            "tile-terminal" => NewTileVariant(ShortcutType.OpenTerminal),
            "tile-switch" => NewTileVariant(ShortcutType.SwitchToProcess),
            "shortcut" => new ShortcutDialog(row: 0, col: 0),
            "shortcut-folder" => FolderShortcutWindow(),
            // Tuile Terminal : le terminal n'est plus choisi ici, il vient des Options.
            "shortcut-terminal" => new ShortcutDialog(new DockPad.Models.ShortcutEntry
            {
                Name = "Demo", Type = DockPad.Models.ShortcutType.OpenTerminal, Command = @"C:\dev\Demo",
                Terminal = new DockPad.Models.TerminalConfig { StartingDirectory = @"C:\dev\Demo", RunCommand = "claude", TabColor = "#E37400" },
            }),
            // Analyse de la création de tuile : une fenêtre neuve par type, telle qu'à l'ouverture.
            "new-command" => NewShortcutWindow(ShortcutType.RunCommand),
            "new-folder" => NewShortcutWindow(ShortcutType.OpenFolder),
            "new-url" => NewShortcutWindow(ShortcutType.OpenUrl),
            "new-terminal" => NewShortcutWindow(ShortcutType.OpenTerminal),
            "new-process" => NewShortcutWindow(ShortcutType.SwitchToProcess),
            "new-process-title" => NewShortcutWindow(ShortcutType.SwitchToProcess, byTitle: true),
            "entry" => new EntryDialog(),
            // La fenetre d'injection traverse quatre etats, dont deux valent une relecture : la
            // saisie du mot de passe et le compte-rendu d'echec. On les pose par reflexion, comme
            // OverlayShot appelle ShowHintOverlay — sans quoi il faudrait un coffre et un reseau.
            "inject" => InjectionWindow(unlocked: false),
            "inject-failed" => InjectionWindow(unlocked: true),
            "inject-files" => InjectionFilesWindow(),
            "inject-partial" => InjectionPartialWindow(),
            "inject-choice" => InjectionChoiceWindow(),
            "inject-create" => InjectionCreateWindow(),
            "inject-github" => InjectionGitHubWindow(),
            "inject-github-sent" => InjectionGitHubSentWindow(),
            _ => throw new ArgumentException($"fenêtre inconnue : {target}"),
        };

        // Onglet a capturer, optionnel et en DERNIERE position : les fenetres a onglets n'en
        // montrent qu'un, et une bascule apres rendu ne se repercute pas. Ajoute a la fin pour ne
        // pas deplacer les arguments des cibles existantes.
        if (window is { } tabbed && args.Length > 3 && int.TryParse(args[3], out var tabIndex))
            SelectTab(tabbed, tabIndex);

        Render(window, outPath, target, lang);
    }

    private static Window IconDialog(AppDialogType type) => (Window)Activator.CreateInstance(typeof(AppDialog),
        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null,
        [Loc.T(type switch { AppDialogType.Error => "Dialog_Title_Error", AppDialogType.Warning => "Dialog_Title_Warning", AppDialogType.Confirm => "Quick_Menu_Quit", _ => "Dialog_Title_Info" }), Loc.T(type == AppDialogType.Confirm ? "Quick_ConfirmQuit" : "Discovery_Title"), type, type == AppDialogType.Confirm], null)!;

    /// <summary>
    /// La fenetre Usage IA sur une config donnee, ecrite dans le profil de fixture et jamais dans celui de l'utilisateur.
    /// </summary>
    private static Window NewTileError()
    {
        var window = new NewTileDialog(source: @"C:\Projets\Atlas-ancien", directoryExists: _ => false, readClipboard: false, allowNetworkPreview: false);
        typeof(NewTileDialog).GetField("_showError", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(window, true);
        typeof(NewTileDialog).GetMethod("Refresh", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(window, null);
        return window;
    }

    private static Window NewTileVariant(ShortcutType type)
    {
        var window = new NewTileDialog(source: type == ShortcutType.OpenUrl ? "https://github.com/syl-craft/DockPad" : "",
            directoryExists: _ => true, readClipboard: false, allowNetworkPreview: false);
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        if (type == ShortcutType.OpenUrl)
            ((System.Windows.Controls.Expander)window.FindName("Customize")).IsExpanded = true;
        else
        {
            typeof(NewTileDialog).GetField("_manual", flags)!.SetValue(window, type);
            if (type == ShortcutType.OpenTerminal)
                ((System.Windows.Controls.TextBox)window.FindName("TerminalDirectory")).Text = @"C:\Projets\Atlas";
            else
            {
                var choiceType = typeof(NewTileDialog).GetNestedType("WindowChoice", System.Reflection.BindingFlags.NonPublic)!;
                var choices = Array.CreateInstance(choiceType, 3);
                var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                var executables = new[] { Path.Combine(windows, "System32", "notepad.exe"),
                    Path.Combine(windows, "System32", "WindowsPowerShell", "v1.0", "powershell.exe"),
                    Path.Combine(windows, "explorer.exe") };
                var titles = new[] { "Notes — Bloc-notes", "PowerShell", "Projets — Explorateur de fichiers" };
                for (int i = 0; i < titles.Length; i++)
                    choices.SetValue(Activator.CreateInstance(choiceType, titles[i], executables[i],
                        Path.GetFileNameWithoutExtension(executables[i]), IconStoreService.LoadImage(executables[i])), i);
                var list = (System.Windows.Controls.ListBox)window.FindName("OpenWindows");
                list.ItemsSource = choices; list.SelectedIndex = 0;
            }
        }
        typeof(NewTileDialog).GetMethod("Refresh", flags)!.Invoke(window, null);
        return window;
    }

    private static Window UsageConfigWindow(UsagePlacement placement, SideStripStyle style = SideStripStyle.Columns,
                                            bool enabled = true)
    {
        var config = new UsageConfig
        {
            Enabled = enabled,
            Placement = placement,
            BarStyle = style,
            Providers =
            {
                new AiProviderEntry { Id = "claude", Name = "Claude", DetectedName = "Claude", Detected = true, Order = 0 },
                new AiProviderEntry { Id = "codex", Name = "Codex", DetectedName = "Codex", Detected = true, Order = 1 },
                new AiProviderEntry { Id = "antigravity", Name = "Antigravity", DetectedName = "Antigravity", Detected = true, Order = 2 },
            },
        };
        UsageConfigService.Save(config);
        return new UsageConfigDialog();
    }

    /// <summary>Selectionne un onglet avant le rendu, s'il y a un TabControl dans la fenetre.</summary>
    private static void SelectTab(Window window, int index)
    {
        if (window.Content is not DependencyObject root) return;
        if (FindTabControl(root) is { } tabs && index >= 0 && index < tabs.Items.Count)
            tabs.SelectedIndex = index;
    }

    private static System.Windows.Controls.TabControl? FindTabControl(DependencyObject root)
    {
        if (root is System.Windows.Controls.TabControl found) return found;

        foreach (var child in System.Windows.LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
            if (FindTabControl(child) is { } nested) return nested;

        return null;
    }

    /// <summary>
    /// La fenetre d'injection, posee sur l'un de ses etats.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Par reflexion, comme <c>OverlayShot</c> : les etats sont poses par des methodes privees, et
    /// les exposer pour l'outil de capture ferait entrer du code de test dans la fenetre.
    /// </para>
    /// <para>
    /// <b>Aucun de ces deux etats ne touche au presse-papier.</b> L'armement appartient au
    /// deroulement, pas a l'affichage — c'est ce qui rend cette capture sans effet de bord sur la
    /// machine qui la produit.
    /// </para>
    /// </remarks>
    private static Window InjectionWindow(bool unlocked)
    {
        var window = new DockPad.Secrets.SecretInjectionWindow(
            Path.Combine(Path.GetTempPath(), "docker-compose.yml"));

        if (unlocked)
        {
            var report = DockPad.Secrets.InjectionReport.Fail(
                Loc.F("Inject_Error_ItemMissingOrg", "ntfy", "Infra maison"), "exit 1 — Not found.");
            Invoke(window, "ShowFailure", report);
        }
        else
        {
            // (object?)null et non null : avec un parametre `params`, un null nu est pris pour le
            // TABLEAU nul — donc zero argument, et la reflexion refuse.
            Invoke(window, "ShowUnlock", (object?)null);
        }

        return window;
    }

    /// <summary>Le compte-rendu du mode fichiers, sans coffre ni ecriture disque.</summary>
    private static Window InjectionFilesWindow()
    {
        var window = new DockPad.Secrets.SecretInjectionWindow(
            Path.Combine(Path.GetTempPath(), "docker-compose.yml"));

        var files = new DockPad.Secrets.SecretFilesOutcome(
            @"C:\Users\moi\infra\vaultwarden\secrets",
            ["ts-authkey", "smtp-password", "push-installation-id", "push-installation-key"], 1, []);

        // Le cas « les deux » COMPLET : c'est celui qui perdait la moitie de son information
        // avant la fusion des panneaux — il montrait les fichiers sans jamais dire que le rendu
        // etait dans le presse-papier.
        var render = DockPad.Secrets.SecretRenderResult.Rendered("services:", 3, 1, []);

        Invoke(window, "ShowResult",
            DockPad.Secrets.InjectionReport.Produced(render, files, []));
        return window;
    }

    /// <summary>
    /// L'ecran de CHOIX : seulement pour un fichier qui porte les deux formats.
    /// </summary>
    /// <remarks>
    /// Il vit dans la fenetre d'injection comme cinquieme etat, et arrive AVANT le mot de passe.
    /// </remarks>
    private static Window InjectionChoiceWindow()
    {
        var window = new DockPad.Secrets.SecretInjectionWindow(
            Path.Combine(Path.GetTempPath(), "docker-compose.yml"));

        Invoke(window, "ShowChoice");
        return window;
    }

    /// <summary>
    /// Le compte-rendu INCOMPLET : produit, mais avec des trous.
    /// </summary>
    /// <remarks>
    /// C'est le seul ecran qui demande une decision — supprimer les fichiers perimes, ou non — et
    /// le seul qui ne se referme pas tout seul. Donc celui qui vaut le plus une relecture.
    /// </remarks>
    private static Window InjectionPartialWindow()
    {
        var window = new DockPad.Secrets.SecretInjectionWindow(
            Path.Combine(Path.GetTempPath(), "docker-compose.yml"));

        var files = new DockPad.Secrets.SecretFilesOutcome(
            @"C:\Users\moi\infra\vaultwarden\secrets",
            ["ts-authkey", "push-installation-id"], 1,
            ["smtp-password", "admin-token"]);

        var render = DockPad.Secrets.SecretRenderResult.Rendered("services:", 3, 1, []);

        var report = DockPad.Secrets.InjectionReport.Produced(render, files,
        [
            "vaultwarden-infra : le champ « smtp-password » est vide dans le coffre.",
            "admin-token : aucun item de ce nom dans le coffre.",
        ]);

        Invoke(window, "ShowResult", report);
        return window;
    }

    /// <summary>
    /// Le formulaire de CREATION : un item neuf, un item existant a completer, deux collections.
    /// </summary>
    /// <remarks>
    /// Le redacteur est factice et ne sera jamais appele : l'ecran ne fait qu'afficher, l'ecriture
    /// appartient au deroulement. Aucun coffre, aucun reseau.
    /// </remarks>
    private static Window InjectionCreateWindow()
    {
        var window = new DockPad.Secrets.SecretInjectionWindow(
            Path.Combine(Path.GetTempPath(), "docker-compose.yml"));

        var writer = new DockPad.Secrets.SecretWriter("Infra maison",
            [new("c1", "identifiants"), new("c2", "infra")],
            (_, _, _) => throw new InvalidOperationException("capture"));

        DockPad.Secrets.SecretPresence Classify(DockPad.Secrets.SecretMarker m) => m.Item == "notif-infra"
            ? new(DockPad.Secrets.SecretPresenceKind.FieldMissing, "n1")
            : new(DockPad.Secrets.SecretPresenceKind.ItemMissing, null);

        var session = new DockPad.Secrets.InjectionSession(
            "A={{ bw:app-infra:db-password }}\nB={{ bw:app-infra:api-key }}\nC={{ bw:notif-infra:webhook-signing-secret-for-offsite-backups }}",
            Path.GetTempPath(), DockPad.Secrets.SecretMode.Clipboard, [], new Dictionary<string, string>(),
            _ => DockPad.Secrets.SecretLookup.Missing("absent"), Classify, writer, warning: null);

        Invoke(window, "ShowCreate", session);
        foreach (var field in Fields((System.Windows.DependencyObject)window.FindName("CreateRows")))
        {
            field.Password = "valeur-de-demonstration";
            break;
        }
        return window;
    }

    private static IEnumerable<System.Windows.Controls.PasswordBox> Fields(System.Windows.DependencyObject root)
    {
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
            if (child is System.Windows.Controls.PasswordBox field) yield return field;
            foreach (var nested in Fields(child)) yield return nested;
        }
    }

    /// <summary>Un inventaire de demonstration : noms neutres, aucune valeur.</summary>
    private const string DemoInventory = """
        # github-secrets repo=${owner}/${project} environment=stores
        @owner = exemple
        @project = mon-extension
        @item = web-store-apps
        FIREFOX_JWT_ISSUER={{ bw:${item}:FIREFOX_JWT_ISSUER }}
        FIREFOX_JWT_SECRET={{ bw:${item}:FIREFOX_JWT_SECRET }}
        EDGE_CLIENT_ID={{ bw:${item}:EDGE_CLIENT_ID }}
        EDGE_API_KEY={{ bw:${item}:EDGE_API_KEY }}
        CHROME_SERVICE_ACCOUNT_PRIVATE_KEY={{ bw:${item}:notes }}
        """;

    /// <summary>
    /// La VERIFICATION d'un inventaire GitHub, avant le mot de passe : a creer, a ecraser avec leur
    /// age, et ce qui n'est que sur GitHub. Ni gh, ni coffre.
    /// </summary>
    private static Window InjectionGitHubWindow()
    {
        var window = new DockPad.Secrets.SecretInjectionWindow(
            Path.Combine(Path.GetTempPath(), "stores.secrets.vault"));

        var inventory = DockPad.Secrets.GitHubInventory.Parse(DemoInventory).Inventory
            ?? throw new InvalidOperationException("inventaire de demonstration invalide");
        var now = DateTimeOffset.Now;

        var check = inventory.Compare([
            new("FIREFOX_JWT_ISSUER", now.AddDays(-12)),
            new("FIREFOX_JWT_SECRET", now.AddHours(-14)),
            new("EDGE_API_KEY", now.AddDays(-64)),
            new("OLD_CHROME_REFRESH_TOKEN", now.AddDays(-200)),
        ]);

        Invoke(window, "ShowGitHub", inventory, check);
        return window;
    }

    /// <summary>Le compte-rendu d'un envoi vers GitHub : des noms, jamais une valeur.</summary>
    private static Window InjectionGitHubSentWindow()
    {
        var window = new DockPad.Secrets.SecretInjectionWindow(
            Path.Combine(Path.GetTempPath(), "stores.secrets.vault"));

        var outcome = new DockPad.Secrets.GitHubSendOutcome(DockPad.Secrets.GitHubTargetKind.Secrets,
            "exemple/mon-extension · environnement stores",
            ["FIREFOX_JWT_ISSUER", "FIREFOX_JWT_SECRET", "EDGE_CLIENT_ID", "EDGE_API_KEY", "CHROME_SERVICE_ACCOUNT_PRIVATE_KEY"],
            []);

        Invoke(window, "ShowResult", DockPad.Secrets.InjectionReport.Sent(outcome, []));
        return window;
    }

    /// <remarks>
    /// <c>params</c> : certains etats se posent sans argument (l'ecran de choix), d'autres avec un
    /// seul. Un parametre obligatoire obligerait a inventer une valeur pour les premiers.
    /// </remarks>
    private static void Invoke(Window window, string method, params object?[] arguments) =>
        window.GetType()
            .GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .Invoke(window, arguments);

    /// <summary>
    /// Monte chaque fenetre et rend le nombre de liaisons cassees.
    /// </summary>
    /// <remarks>
    /// Une liaison qui echoue ne leve pas : elle laisse un controle vide et une ligne dans la trace
    /// de debogage. Un bouton dont la commande ne resout pas reste cliquable et ne fait rien — c'est
    /// invisible a la compilation, et une capture d'ecran ne le montre pas non plus.
    /// </remarks>
    private static int CheckBindings()
    {
        var broken = new List<string>();

        var windows = new (string Name, Func<Window> Build)[]
        {
            ("QuickAccessWindow", () => new DockPad.QuickAccessWindow()),
            ("SettingsDialog", () => new SettingsDialog()),
            ("ContextMenuManagerWindow", () => new ContextMenuManagerWindow()),
            ("PresetsDialog", () => new PresetsDialog()),
            ("McpConfigDialog", () => new McpConfigDialog()),
            ("ShortcutDialog", () => new ShortcutDialog(row: 0, col: 0)),
            ("NewTileDialog", () => new NewTileDialog(readClipboard: false, allowNetworkPreview: false)),
            ("EntryDialog", () => new EntryDialog()),
            ("UsageConfigDialog", () => new UsageConfigDialog()),
            ("BrowserConfigDialog", () => new BrowserConfigDialog()),
            ("SecretInjectionWindow", () => new DockPad.Secrets.SecretInjectionWindow("x.yml")),
        };

        foreach (var (name, build) in windows)
        {
            try
            {
                var window = build();
                var width = double.IsNaN(window.Width) ? 900 : window.Width;
                BindingCheck.ForceLayout((FrameworkElement)window.Content, width);

                var windowBroken = BindingCheck.BrokenCommands(window);
                broken.AddRange(windowBroken.Select(b => $"{name} : {b}"));
                Console.WriteLine($"  {name} — {(windowBroken.Count == 0 ? "ok" : windowBroken.Count + " cassee(s)")}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  ECHEC : {name} — {ex.GetType().Name} : {ex.Message}");
                return 2;
            }
        }

        if (broken.Count == 0)
        {
            Console.WriteLine("aucune liaison de commande cassee");
            return 0;
        }

        Console.WriteLine($"{broken.Count} liaison(s) de commande en echec :");
        foreach (var error in broken) Console.WriteLine("  " + error);
        return 1;
    }

    /// <summary>Basculer le theme APRES construction, comme le fait l'utilisateur.</summary>
    private static bool _switchAfterBuild;

    private static ShortcutDialog NewShortcutWindow(ShortcutType type, bool byTitle = false)
    {
        var dialog = new ShortcutDialog();
        var types = (System.Windows.Controls.ComboBox)dialog.FindName("CmbType");
        types.SelectedItem = types.Items.OfType<System.Windows.Controls.ComboBoxItem>()
            .Where(item => Equals(item.Tag, type.ToString())).Single();
        if (byTitle)
        {
            var modes = (System.Windows.Controls.ComboBox)dialog.FindName("CmbPsSearchMode");
            modes.SelectedItem = modes.Items.OfType<System.Windows.Controls.ComboBoxItem>()
                .Where(item => Equals(item.Tag, "ByWindowTitle")).Single();
        }
        return dialog;
    }

    private static ShortcutDialog FolderShortcutWindow()
    {
        var dialog = new ShortcutDialog();
        ((System.Windows.Controls.TextBox)dialog.FindName("TxtName")).Text = "DockPad";
        var types = (System.Windows.Controls.ComboBox)dialog.FindName("CmbType");
        types.SelectedItem = types.Items.OfType<System.Windows.Controls.ComboBoxItem>()
            .Where(item => Equals(item.Tag, nameof(ShortcutType.OpenFolder))).Single();
        ((System.Windows.Controls.TextBox)dialog.FindName("TxtCommand")).Text = @"C:\dev\DockPad";
        return dialog;
    }

    internal static void Render(Window window, string outPath, string target, string lang, Action? prepareCapture = null)
    {
        // Résout aussi les déclencheurs de style de Window (hauteur selon l'état) avant la mesure.
        // ShotApp a déjà annulé OnStartup : ce passage ne démarre jamais l'application réelle.
        window.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.DataBind, new Action(() => { }));
        // La largeur vient de la fenêtre ; la hauteur de la mesure, ces fenêtres étant en
        // SizeToContent (leur propriété Height vaut NaN).
        var width = double.IsNaN(window.Width) ? 900 : window.Width;
        var availableHeight = double.IsNaN(window.Height) ? double.PositiveInfinity : window.Height;
        var root = (FrameworkElement)window.Content;

        // Deux passages : certaines géométries se posent au premier LayoutUpdated, donc après la
        // première mesure — un seul passage retiendrait la hauteur d'avant.
        double height = 0;
        for (var pass = 0; pass < 2; pass++)
        {
            root.Measure(new System.Windows.Size(width, availableHeight));
            height = double.IsPositiveInfinity(availableHeight) ? root.DesiredSize.Height : availableHeight;
            root.Arrange(new Rect(0, 0, width, height));
            root.UpdateLayout();
        }

        if (_switchAfterBuild)
        {
            var res = Application.Current.Resources;
            Console.WriteLine($"  avant : Brush.Text = {(res["Brush.Text"] as SolidColorBrush)?.Color}, "
                              + $"{res.MergedDictionaries.Count} dictionnaire(s)");
            DockPad.Services.ThemeService.Apply(dark: true);
            Console.WriteLine($"  apres : Brush.Text = {(res["Brush.Text"] as SolidColorBrush)?.Color}");
            foreach (var d in res.MergedDictionaries)
                Console.WriteLine($"     - {d.Source}");
            root.Measure(new System.Windows.Size(width, availableHeight));
            height = double.IsPositiveInfinity(availableHeight) ? root.DesiredSize.Height : availableHeight;
            root.Arrange(new Rect(0, 0, width, height));
            root.UpdateLayout();
        }

        // Une bascule de thème réévalue l'état souris hors écran. Reposer le survol simulé après elle.
        prepareCapture?.Invoke();
        root.UpdateLayout();
        // PresentationSource.FromVisual est nul ici : l'échelle DPI vient de VisualTreeHelper.
        var dpi = VisualTreeHelper.GetDpi(root);
        var bitmap = new RenderTargetBitmap(
            (int)Math.Ceiling(width * dpi.DpiScaleX), (int)Math.Ceiling(height * dpi.DpiScaleY),
            dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        // Le fond de la FENETRE avant son contenu : on rend l'element de contenu, qui n'a pas de
        // fond a lui, si bien que la capture sortait transparente derriere le texte. Compose sur
        // noir par la visionneuse, un titre clair y paraissait sombre — quatre faux diagnostics
        // pendant la mise au point du theme sombre, tous dus a cette seule transparence.
        if (Backdrop(root) is { } backdrop)
        {
            var canvas = new DrawingVisual();
            using (var dc = canvas.RenderOpen())
                dc.DrawRectangle(backdrop, null, new Rect(0, 0, width, height));
            bitmap.Render(canvas);
        }

        bitmap.Render(root);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
        using var stream = File.Create(outPath);
        encoder.Save(stream);

        Console.WriteLine($"capturé : {outPath} ({target}, {lang}, {width}x{Math.Ceiling(height)})");
    }

    /// <summary>Fond de la fenetre qui porte cet element, ou <c>null</c> s'il n'y en a pas.</summary>
    private static Brush? Backdrop(DependencyObject element) =>
        Window.GetWindow(element)?.Background;

    /// <summary>
    /// Liste de terminaux de démonstration : sans elle, la détection écrirait les chemins de la
    /// machine, nom d'utilisateur compris, dans des captures publiées. Alacritty, absent, montre le
    /// badge « introuvable ».
    /// </summary>
    static void WriteTerminalFixture(string fixture)
    {
        const string folder = "-w \\\"{folder-name}\\\" new-tab --tabColor {color} --startingDirectory \\\"{folder}\\\"";
        const string ps = "-NoExit -Command \\\"Set-Location '{folder}'\\\"";
        File.WriteAllText(Path.Combine(fixture, "terminals.json"), $$"""
            {
              "terminals": [
                { "id": "wt", "name": "Windows Terminal", "detectedName": "Windows Terminal",
                  "exePath": "%LocalAppData%\\Microsoft\\WindowsApps\\wt.exe",
                  "folderArgs": "{{folder}}", "commandArgs": "{{folder}} -- {command}", "order": 0 },
                { "id": "pwsh", "name": "PowerShell 7 (pwsh)", "detectedName": "PowerShell 7 (pwsh)",
                  "exePath": "C:\\Program Files\\PowerShell\\7\\pwsh.exe",
                  "folderArgs": "{{ps}}", "commandArgs": "-NoExit -Command \"Set-Location '{folder}'; {command-ps}\"", "order": 1 },
                { "id": "wezterm", "name": "WezTerm", "detectedName": "WezTerm",
                  "exePath": "C:\\Program Files\\WezTerm\\wezterm-gui.exe",
                  "folderArgs": "start --new-tab --cwd \"{folder}\"", "commandArgs": "start --new-tab --cwd \"{folder}\" -- {command}", "order": 2 },
                { "id": "alacritty", "name": "Alacritty",
                  "exePath": "%LocalAppData%\\Alacritty\\alacritty.exe",
                  "folderArgs": "--working-directory \"{folder}\"", "commandArgs": "--working-directory \"{folder}\" -e {command}", "order": 3 }
              ]
            }
            """);
    }

    /// <summary>
    /// La fenêtre Terminaux, premier terminal sélectionné : sans sélection, la moitié droite est vide.
    /// </summary>
    static Window TerminalsWindow()
    {
        var window = new TerminalConfigDialog();
        if (window.FindName("LstTerminals") is System.Windows.Controls.ListBox list) list.SelectedIndex = 0;
        return window;
    }
}
