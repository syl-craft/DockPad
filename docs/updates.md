# Mises à jour Windows — NIN-80

DockPad utilise Velopack **1.2.161**, installé par utilisateur, x64, avec le runtime .NET 8 Desktop. L’installation et l’archive portable Velopack partagent le même flux GitHub Releases public, canal `win`. L’ancien ZIP sans métadonnées Velopack affiche un lien vers la dernière release ; il faut installer ou extraire une première version Velopack pour activer les mises à jour intégrées.

## Comportement

La recherche automatique démarre dans l’instance résidente après 20 secondes, puis au plus une fois toutes les six heures (date persistée). Elle se désactive dans **Mises à jour**. Un bouton apparaît dans la barre d’outils lorsqu’une version est disponible. La fenêtre affiche la version, les notes et la progression. Annuler interrompt le téléchargement ; un échec laisse une possibilité de réessayer. Rien ne s’installe automatiquement au démarrage.

Le clic **Mettre à jour et redémarrer** attend les écritures de favoris et demande de fermer les autres dialogues. Les secrets encore déposés par DockPad dans le presse-papiers sont retirés. Windows Restart Manager et une vérification des exécutables identifient les processus bloquants. La fenêtre indique leur nom, PID et chemin connu ; l’utilisateur choisit lesquels fermer, peut réessayer ou reporter. Une fermeture douce précède toute proposition d’arrêt forcé, avec confirmation distincte. Une erreur de détection interdit l’application de la mise à jour.

Les profils restent dans `%APPDATA%/DockPad` ou `DOCKPAD_PROFILE_DIR`. Un profil situé dans le dossier d’installation est refusé. Les chemins enregistrés pour le démarrage automatique, le navigateur et l’injection utilisent l’exécutable stable à la racine. Les commandes MCP proposées utilisent aussi ce chemin. Un ancien client MCP configuré avec un chemin absolu vers l’ancien ZIP ou vers `current/` doit être reconfiguré une fois ; DockPad ne réécrit pas les fichiers des clients IA.

Le lanceur racine transmet directement les arguments à `current/DockPad.exe`. Les événements d’installation et de redémarrage sont reconnus avant le relais. Le relais courant sort avant l’initialisation Velopack et la construction WPF ; l’entretien des paquets est réservé aux lancements persistants. Pendant l’application de la mise à jour, un marqueur retient les nouveaux lancements à la racine ; leurs arguments restent en mémoire. Les requêtes déjà acceptées mais pas encore traitées sont transférées au lanceur avant la sortie. Le pipe acquitte la prise en charge ; s’il ferme avant l’acquittement, le client utilise son repli. Il s’agit d’une remise au moins une fois, pas d’une transaction garantissant l’absence de doublon dans toute course de fermeture. Le marqueur expire après cinq minutes si l’updater ne revient pas.

## Dossier de travail : rien ne doit rester dans `current\`

Velopack doit renommer `current\` pour remplacer la version installée. Sous Windows, un processus
qui garde ce dossier comme dossier de travail empêche ce renommage (`os error 32`), même si son
exécutable se trouve ailleurs. Ses enfants héritent du même dossier : terminaux, consoles et
programmes ouverts depuis les tuiles ou la recherche peuvent donc bloquer la mise à jour sans
être repérés par leur seul chemin d'exécutable. Mue 0.8.0 détecte aussi ces dossiers courants.

`Program` quitte ce dossier avant tout relais ou démarrage WPF, y compris en mode MCP, URL et
injection : profil utilisateur, puis dossier temporaire si nécessaire, avec échec journalisé par
`LogService`. Les chemins relatifs de l'application sont ancrés à `AppContext.BaseDirectory` ;
les données et le journal passent par `AppPaths`.

Chaque lancement pose `WorkingDirectory` via `LaunchWorkingDirectory.For` : dossier demandé s'il
existe, sinon dossier connu du programme s'il existe, sinon profil utilisateur. L'installation
entière est exclue, même si le dossier a été demandé explicitement. Les plans de terminaux
transmettent aussi le dossier retenu à leurs arguments. Une garde des sources et des tests de
la règle et du démarrage protègent cet invariant, y compris pour `DockPadTerminal` et les relais.
Les processus lancés par une ancienne version gardent leur ancien dossier jusqu'à leur fermeture.

## Bibliothèque Mue 0.9.0

Le moteur et les fenêtres viennent de [Mue](https://github.com/syl-craft/Mue), version **0.9.0** :
`Mue` porte le cœur sans WPF ni Velopack, `Mue.Velopack` le backend **Velopack 1.2.161** et ses
chemins, `Mue.Wpf` les dialogues. DockPad ne référence pas `Mue.Avalonia` : son passage à Avalonia
12.2.2 en 0.7.1 ne le concerne pas. L'option `AutomaticCheck.AtStartup` de 0.7.0 reste inutilisée ;
DockPad conserve la recherche `Periodic` (20 secondes, réveil toutes les 15 minutes, six heures
entre recherches). La présentation animée et le propriétaire de préparation introduits en 0.8.0
restent utilisés.

`Services/UpdateHost` conserve les adaptateurs DockPad : textes, journal, réglages, classification
MCP, `AppInstallation`, `PendingRelays`, préparation et sortie. `DockPadUpdates.CreateDialog()`
fournit le dialogue et les mêmes `UpdatesDialogOptions` que le traitement du lancement, avec
`ApplicationIcon` chargé depuis `DockPad;component/app.ico` (plus grande image du fichier ICO).
Le crédit Mue reste affiché. `ShutdownBehavior` reste `Refuse`, `LatestReleaseOnly` reste faux.

### Nouveautés intégrées et historique hors ligne (0.9.0)

Après une installation réussie, l'écran « Terminé » affiche les nouveautés de la version installée
en diaporama lorsqu'elles portent des images ou GIF HTTPS. Les compteurs cumulent les versions
strictement après l'ancienne, jusqu'à l'installée incluse : **1.35.0 → 1.36.0 = 4 nouveautés et
6 corrections**. « Voir toutes les nouveautés » ouvre `ReleaseNotesDialog`, avec sélection des
versions, dates et Markdown rendu en contrôles WPF natifs. « Voir sur GitHub » conserve le lien
vers la release de la version sélectionnée, via `ReleasePage(version)`.

`CHANGELOG.md` est embarqué intégralement sous le nom de manifeste `DockPad.CHANGELOG.md`, en plus
de sa copie de publication. `ChangelogNotesSource` le lit depuis l'assembly DockPad et le fait
analyser par `UpdateHistory.ParseChangelog`, sans accès réseau ni fichier annexe. Le service
reçoit cette source dans `UpdateServiceOptions.NotesSource` pour les prochains reçus ;
`DockPadUpdateDialogHost.NotesSource` la fournit aussi au redémarrage. Ce second branchement est
indispensable pour le **premier passage depuis Mue 0.8**, dont le reçu ne contient pas l'historique.
Le flux Velopack seul ne garantit pas de conserver toutes les versions. Mue écarte les versions
futures et garde les anciennes consultables.

Le CHANGELOG actuel ne porte pas encore de médias : en production, le succès affiche donc les
nouveautés en texte. La release pourra ajouter `![alt](https://...)` à une puce ou au paragraphe
suivant. `pack.ps1` et `publish.ps1` conservent déjà ces images sans transformation ;
`pwsh -NoProfile -File tools/velopack/test-release-notes.ps1` exécute leurs véritables expressions
d'extraction et leur écriture UTF-8 sur une entrée PNG/GIF, sans empaquetage ni publication.
Le publish interne de `pack.ps1` utilise désormais lui aussi `-m:4`.

Les huit brosses `Brush.Notes{Check,NewText,FixText,FixSurface,Side,Card,Stage,Code}` sont fournies
dans les deux palettes. Les tests vérifient leur présence et le contraste des textes sur leurs
surfaces. Les 17 clés `Notes_*` complètent les trois langues. Le gestionnaire de classe
`Window.Loaded` de `App.ApplyWpfLanguage` couvre déjà `ReleaseNotesDialog`, y compris sa barre
de titre : aucun abonnement particulier à `MueStyles.WindowOpened` n'est nécessaire.
Mue.Wpf ajoute SkiaSharp et ses binaires natifs pour décoder les médias ; les captures vérifient
leur chargement. Les médias HTTPS disponibles sont mis en cache par Mue pour les consultations
suivantes ; embarquer les notes ne rend pas les illustrations distantes disponibles avant leur
premier téléchargement.

### Lancement et reprise après échec

Le démarrage résident remplace la vérification isolée par
`await Mue.Wpf.UpdatesDialog.HandleLaunchAsync(service, dialogHost, mainWindow, options)`.
L'appel est programmé sur le Dispatcher après installation des tubes. Lors d'un démarrage en
arrière-plan par URL ou injection, il attend le premier affichage de la grille : Mue consomme le
marqueur mais n'affiche aucun résultat si la propriétaire est masquée. Aucun appel préalable à
`VerifyLaunch` n'est conservé dans DockPad. Succès et retour arrière sont journalisés avec les versions.

Un lancement ordinaire n'ouvre rien et ne scanne pas les processus. Un redémarrage vérifié montre
la confirmation verte, la durée et les notes téléchargées ; `ShowSuccessWindow` garde sa valeur
vraie. Un retour arrière montre le diagnostic rouge et les programmes bloquants. Réessayer demande
leur fermeture puis reprend recherche, téléchargement, vérification, préparation et application.
Les processus non présélectionnés peuvent être fermés depuis ce diagnostic. Aucun parent n'est
fermé automatiquement ; les relances autorisées sont limitées à trois générations par Mue.

`FileUpdatePendingStore` conserve `AppPaths.UpdatePending` (`update-pending-version` dans le
profil), distinct de `.dockpad-update`. L'extension facultative `IUpdateInstallationStore`, déjà
implémentée par ce magasin, écrit les métadonnées dans le fichier adjacent `.installation.json`.
Les anciens marqueurs restent acceptés, sans durée ni notes si ces informations manquent.
`OnRestarted` et `AppInstallation.EndUpdate` conservent leur rôle.

### Fenêtre animée, consentement et palettes

La nouvelle fenêtre de 720 × 660 présente recherche, groupes de bloqueurs, fermeture, relances,
étapes, succès et échec. La progression d'installation suit des jalons ; le backend n'expose pas
un pourcentage de copie. Seul le lancement vérifié confirme le succès. Les préférences Windows
de réduction des animations restent gérées par Mue.

`CheckAsync` vérifie sans effet de bord. Après résolution des bloqueurs et contrôle final des
identités, `PrepareAsync` attend `PendingWrites`, retire les secrets du presse-papier puis vérifie
encore les fenêtres. Reporter ne prépare pas l'hôte. Le résumé reste nul. **Depuis 0.8.0,
`PrepareAsync` reçoit la fenêtre animée, dont le propriétaire est le dialogue de téléchargement.**
`App.CheckForUpdate` autorise cette chaîne de propriétaires Mue ; toute autre fenêtre ouverte
continue de bloquer. Sans cette adaptation, le parent serait lui-même pris pour un dialogue à fermer.

Les dix nouveaux jetons sont fournis dans `DockPad.Core/Themes/Light.xaml` et `Dark.xaml` :
`Brush.Success`, `Warning`, `WarningSurface`, `GroupRelay`, `GroupDirectory`, `GroupFiles`,
`ProgressTrack`, `Footer`, `ActionForeground` et `DangerForeground` (tous préfixés par `Brush.`).
Ils reprennent les surfaces et le bleu/violet de DockPad, complétés par vert de succès et orange
d'avertissement. Le texte sur l'accent reste blanc aussi en sombre, puisque le bleu DockPad reste
`#0078D4` ; le texte du bouton d'échec sombre est foncé sur le rouge clair. Les ressources dynamiques
suivent la bascule à chaud. DockPad n'appelle ni `AddMissingDefaults` ni `SetTheme` ; sa barre de
titre et sa palette restent gérées par `ThemeService`. Les tests contrôlent la complétude du
contrat de styles et le contraste AA des nouvelles paires dans les deux thèmes.

`LocUpdateTexts` fournit les **169 clés Mue**, dont les chaînes `Update_*`, `Install_*` et les
17 nouvelles `Notes_*`, dans les trois RESX. `{AppName}` devient explicitement `DockPad` dans les textes de
l'hôte : Mue ne substitue ce jeton que dans ses propres ressources. La langue 1337 est régénérée
par `tools/generate-leet-resx.ps1`. Les gardes utilisent `UpdateTextKeys.All` pour reconnaître les
clés externes, et signalent toute nouvelle traduction manquante.

Le scan Windows ajoute les dossiers courants (PEB x64/WOW64) aux images et fichiers ouverts,
avec raisons combinables et contrôle PID/date. L'enrichissement x64 ne fait plus de parcours WMI
global. Les processus illisibles signalés par Restart Manager restent bloquants. Les dossiers
courants ne peuvent jamais être délégués à l'installeur, même avec une autre politique que `Refuse`.
`StartupWorkingDirectory.Initialize()` reste l'unique changement de dossier au démarrage :
`Mue.UpdatePaths.LeaveInstallDirectory()` n'essaie que le profil utilisateur, sans repli Temp ni
journalisation d'échec. `LaunchWorkingDirectory` reste responsable de chaque programme lancé.

### Validation et captures 0.9.0

Validation locale du 23 décembre 2026, commandes avec `-m:4` : build de la solution, de DialogShot
et d'AppAcceptanceHook ; **2 216 tests de cœur et 155 tests WPF réussis**, aucun échec ni test ignoré.
`ChangelogNotesTests` charge la ressource embarquée, retrouve 1.36.0, 1.35.3, 1.35.2, 1.35.1 et
1.35.0, contrôle le cumul 4/6 et simule le premier reçu Mue 0.8. Les tests WPF attendent désormais
le titre « Quoi de neuf dans DockPad » au succès et vérifient le contraste des nouvelles brosses.
Les avertissements existants NU1903 (YamlDotNet et ILCompiler) restent présents.

Captures françaises inspectées dans
`C:\Users\Sylvain\Documents\Perso\Claude\DockPad\DockPad-media\captures\nouveautes-mue09\` :
`termine-{clair,sombre}-fr.png`, `termine-gif-{clair,sombre}-fr.png` (720 × 668) et
`nouveautes-{clair,sombre}-fr.png` (1 000 × 688). Compteurs, versions intermédiaires, pied fixe,
texte, médias et palettes contrôlés. Les illustrations claires fournies restent claires en sombre.

```powershell
dotnet build tools/DialogShot -m:4
$env:DOCKPAD_SHOT_MEDIA = 'C:\Users\Sylvain\Documents\Perso\Claude\DockPad\DockPad-media'
$env:DOCKPAD_SHOT_THEME = 'light' # puis dark
./tools/DialogShot/bin/Debug/net8.0-windows/DialogShot.exe update-news-success fr <sortie.png>
./tools/DialogShot/bin/Debug/net8.0-windows/DialogShot.exe update-news-success fr <sortie-gif.png> gif
./tools/DialogShot/bin/Debug/net8.0-windows/DialogShot.exe update-news-history fr <historique.png>
```

Ces deux cibles utilisent les vraies fenêtres Mue avec le CHANGELOG embarqué, enrichi **en mémoire
pour les captures seulement** de deux URL HTTPS factices, servies par un cache local prérempli :
`captures/creation-tuile/tile-new-light.png` et `videos/12-explorer-drop-light.gif`. Le fichier
CHANGELOG reste intact. Le mouvement réduit stabilise le rendu ; la capture GIF photographie
la trame 90, car sa première trame est un fondu presque blanc. Rendu logiciel réservé à l'outil.
L'outil passe par `ShotApp`, sans démarrage de DockPad, scan de processus ni installateur.

Frictions du contrat : `host.NotesSource` doit être fourni en plus de la source du service pour
la migration initiale ; les ressources de l'hôte doivent remplacer `{AppName}` elles-mêmes ;
l'API interne de capture `ShowSuccess` reçoit maintenant aussi l'historique et le cache (trois
arguments à la réflexion, même si les deux derniers valent `null`). Aucun code de Mue modifié.

### Validation et captures de la migration 0.8.0

```powershell
dotnet build DockPad.sln -m:4
dotnet test DockPad.Tests -m:4
dotnet test DockPad.Tests.Wpf -m:4
dotnet build tools/DialogShot -m:4
dotnet build tools/AppAcceptanceHook -m:4
$env:DOCKPAD_SHOT_THEME = 'dark' # light, dark ou dark-switch
./tools/DialogShot/bin/Debug/net8.0-windows/DialogShot.exe update-install-failed fr artifacts/mue-0.8.0/dark/fr/failed.png
```

Les cibles `update-install-{searching,blockers,closing,relaunched,installing,succeeded,failed}`
utilisent la présentation de Mue avec données et opérations factices, sans démarrage de DockPad,
scan réel ni installation. Les API internes `Preview`/`ShowSuccess` et le mouvement réduit sont
atteints par réflexion uniquement dans l'outil de capture. Sortie locale :
`artifacts/mue-0.8.0/{light,dark,dark-switch}/{fr,en,qps-Ploc}/`, **63 PNG**, sept états × trois
langues × trois modes de thème, ignorés par git. Le mode `dark-switch` remplace la palette après
construction de la fenêtre. Ces images fixes valident les états finaux ; elles ne mesurent pas
la fluidité des animations. Les 21 PNG sombres et leurs équivalents après bascule sont identiques
(fichiers de même empreinte). Deux captures du dialogue d'entrée complètent ces états :
`artifacts/mue-0.8.0/updates-light.png` et `updates-dark.png`. Les tests WPF exercent aussi les
vraies fenêtres de succès/retour arrière, la consommation du marqueur, l'icône, le changement de palette et le refus d'un éditeur
ouvert. Ils montent les ressources via `ShotApp`, sans `App.OnStartup`.

Validation locale du 23 décembre 2026 : **2 175 tests de cœur et 142 tests WPF réussis**, aucun
échec ni test ignoré, commandes avec `-m:4`. Solution, DialogShot et AppAcceptanceHook compilés.
Le hook d'acceptation a été adapté mais n'a pas été exécuté, puisqu'il démarre DockPad. Les
avertissements existants NU1903 (YamlDotNet et ILCompiler) restent hors périmètre de cette migration.

Limites du contrat utiles aux consommateurs : propriétaire visible indispensable à
`HandleLaunchAsync`, absence de repli Temp dans `LeaveInstallDirectory`, changement du propriétaire
de préparation et des contrôles visuels nommés (`Processes` devient `StackPanel`, l'ancienne liste
`RemainingProcesses` disparaît). `ShowBlockers` personnalisé conserve son parcours, mais contourne
la présentation intégrée pendant la préparation. Les pluriels de certains nouveaux textes Mue
restent littéraux (par exemple « 1 programmes à fermer ») ; DockPad reprend ces traductions.
Aucun défaut bloquant du paquet n'a été constaté ; aucune source Mue n'a été modifiée.

Le flux local est `MueFeed` dans `Directory.Build.props`, par défaut
`C:\Users\Sylvain\nuget-local`, surchargeable avec `-p:MueFeed=...`. `MueVersion` vaut `0.9.0` et
se surcharge pour les trois références. Une version publiée ne s'écrase pas (cache NuGet).
Dans `package.yml`, CI extrait Mue au tag `v0.9.0`, empaquette vers un flux temporaire et le passe
aux tests. Ce tag doit exister avant exécution du workflow ; aucune publication n'est effectuée
par cette migration. Pour une préversion, passer `-p:MueFeed=<TMP>/feed -p:MueVersion=0.9.0-bN.M`
aux builds et tests. Ne pas exécuter `test-app.ps1` pour cette validation : il lance DockPad.

## Adaptation native à maintenir

Le moteur de remplacement reste celui de Velopack. Toutefois, la version amont termine de force les processus du dossier d’installation. Cela contredit le consentement demandé pour les sessions MCP/IA. `tools/velopack/no-force-stop.patch` remplace ce comportement par un refus et propage l’erreur avant le remplacement. `stub.rs` évite le détour par `Update.exe` lors de chaque ouverture de lien, attend le marqueur et conserve les flux stdio MCP.

Ces trois binaires (`setup`, `update`, `stub`) sont construits depuis le commit amont `92d6a1c91716729d449034df5c50307dcce39493`. Leur licence MIT est incluse dans les paquets. **Ne pas remplacer seulement le SDK ou vpk par une nouvelle version** : réexaminer le patch et refaire les essais des paquets. Le packaging refuse de fonctionner sans les binaires adaptés. La CRT est liée statiquement. Prérequis de compilation : Rust 1.98.1, outils C++ MSVC x64 et Windows SDK, dans un Developer PowerShell.

```powershell
./tools/velopack/build-native.ps1
./tools/velopack/pack.ps1
./tools/velopack/test-packages.ps1
./tools/velopack/test-app.ps1
```

L’outil `Update.exe` porte les métadonnées **DockPad-Updater 1.25.0** plutôt que
`Velopack 0.0.0-local`. Sa version est indépendante de celle de l’application et configurable
avec `build-native.ps1 -UpdaterVersion`. Le build vérifie le nom, la description et les versions
du fichier produit. Seul l’updater reçoit ce libellé ; les mentions de licence Velopack sont
conservées. Ces métadonnées ne constituent pas une signature numérique.

Le workflow manuel `package.yml` réalise ces opérations et conserve des artefacts **non signés**, sans publier de release. Le script de packaging lit la version du projet ; une branche de feature ne modifie pas cette version. Pour la production, passer `-RequireSigned`, `-CertificateThumbprint` et `-SignTemplate` à `pack.ps1` avec la commande de signature qui reste à finaliser dans NIN-9. Le modèle Velopack remplace `{{file}}` par le fichier à signer. Signer les binaires embarqués et le Setup final, puis calculer les hashes. Les signatures et les hashes sont vérifiés avant que le script annonce une réussite. Voir la [préparation SignPath et ses prérequis externes](code-signing.md).

Publier dans une même release stable GitHub le Setup, le Portable ZIP, les paquets `full`/`delta` et `releases.win.json` produits ensemble. Le feed doit être publié seulement lorsque tous ses fichiers sont disponibles. Pour des deltas, conserver les paquets précédents dans le répertoire de sortie avant le packaging. Le client conserve la vérification des hashes et le repli vers le paquet complet de Velopack.

## Ligne de commande

Pour un script ou un agent IA, `DockPad.exe update` met à jour sans fenêtre (`UpdateCommand` de Mue) : options
`--check`, `--yes`, `--close-blockers`, `--restart`, `--json`, codes de sortie du README de Mue. Le lanceur stable
rend la main sans attendre, sauf en MCP : appeler **`current\DockPad.exe`** pour obtenir le code et la sortie.

```powershell
$dockpad = "$env:LOCALAPPDATA\DockPad\current\DockPad.exe"   # ou le dossier choisi à l'installation
& $dockpad update --check --json | Out-String                  # code 10 si une version attend
& $dockpad update --close-blockers --restart --json | Out-String
```

La commande tourne dans son propre processus (`UpdateCli`, avant le relais d'instance de `Program.cs`), avec
`DockPadCommandHost` : pas de fenêtre à vérifier, profil hors du dossier d'installation exigé. L'instance ouverte
compte parmi les bloqueurs (code 20). Avec `--close-blockers`, `ResidentClosingFinder` lui demande de quitter par le
tube d'affichage. La demande (`StartupRelay.QuitRequest`) nomme le PID vérifié, et aucun argument de lancement ne la
produit. L'instance refuse tant qu'une fenêtre autre que la grille est ouverte, comme la fenêtre de mise à jour, et
attend ses écritures en cours avant de quitter ; seule sa sortie fait foi, pas l'accusé du tube. Les relais MCP sont
arrêtés par le chercheur de Mue, comme dans la fenêtre. Le marqueur `.dockpad-update` n'est posé qu'avec `--restart` :
sans relancement, personne ne le retirerait et le lanceur retiendrait le prochain lancement jusqu'à cinq minutes. Sans
lui, un DockPad lancé pendant la copie fait refuser la mise à jour par l'updater adapté (`no-force-stop.patch`) : la
version installée reste intacte, la commande peut être relancée.

Sortie : redirigée, elle est écrite en UTF-8 ; sinon `AttachConsole` rattache la console du parent (une WinExe n'en a
pas). Ne jamais s'attacher quand la sortie est redirigée : la console remplacerait la redirection.

## Publier une version depuis le PC

Le dépôt est public et sert de flux : la release GitHub porte les fichiers d'installation et de mise à jour. Sur
`master` bumpé (`chore: bump version x.y.z`) **et déjà poussé**, dans PowerShell 7 :

```powershell
pwsh -NoProfile -File tools/velopack/publish.ps1 -DryRun   # tout, sauf l'envoi
pwsh -NoProfile -File tools/velopack/publish.ps1           # publie, en latest
pwsh -NoProfile -File tools/velopack/publish.ps1 -Draft    # s'arrête au brouillon vérifié
```

Le script vérifie, sans rien écrire : version de `DockPad.csproj` et section du `CHANGELOG.md`, paquets Mue de
`MueVersion` dans `nuget-local`, binaires natifs adaptés, `gh` authentifié, `HEAD == origin/master`, tag `vX.Y.Z`
absent en local et sur origin. Il fabrique ensuite **depuis le commit seul** (`git archive`) dans le dossier neuf
`release/publication/X.Y.Z` : les modifications locales et les fichiers non suivis n'entrent jamais dans un paquet.
Il lance `DockPad.Tests` et `DockPad.Tests.Wpf` en Release (`-SkipTests` pour s'en passer), télécharge le paquet
précédent depuis GitHub pour le delta, puis appelle `pack.ps1`. Une erreur de lecture de GitHub arrête tout : elle
ne vaut jamais « première release ».

Fichiers publiés, contrôlés avant tout envoi : `releases.win.json` (qui doit référencer exactement le full et le
delta de la version, tailles et SHA1 compris), `assets.win.json`, `RELEASES`, `DockPad-win-Setup.exe`,
`DockPad-X.Y.Z-win-x64-Setup.exe`, `DockPad-win-Portable.zip`, les paquets full et delta, et `SHA256SUMS.txt`
(format des releases précédentes : `empreinte *nom`, LF). Les notes reprennent la section du CHANGELOG sous le titre
`## DockPad X.Y.Z` ; `-Title` ajoute un sous-titre au nom de la release.

Sans `-DryRun`, le script demande de taper la version, crée le tag annoté sur le commit, pousse **l'objet tag
capturé** et le vérifie avec `ls-remote`, crée la release en **brouillon** avec tous les fichiers, compare la liste
exacte des noms et tailles, puis seulement la passe en latest et vérifie la latest observée. Le flux
`releases.win.json` n'est donc jamais public sans ses paquets. `release/publication/X.Y.Z/publication-state.json`
garde les étapes atteintes ; un dossier existant est refusé : l'examiner (tag distant, brouillon) avant de le
supprimer et de relancer. Le script ne supprime jamais de tag ni de release distants.

`-Version` n'est accepté qu'avec `-DryRun`, pour essayer la chaîne sur une version sans tag ni section de CHANGELOG.
Le workflow `package.yml` reste un contrôle manuel non signé ; il ne publie rien.

## WinGet — NIN-8, NIN-9 et NIN-6

L’identité durable est `packId=DockPad`, titre `DockPad`, éditeur `syl-craft`. L’entrée de désinstallation HKCU utilise `DockPad`, avec une `DisplayVersion` égale à la version du paquet. Une mise à jour intégrée met cette entrée à jour aussi, permettant à WinGet de reconnaître la version installée.

Le même Setup sert à WinGet avec `--silent`, scope utilisateur et `UpgradeBehavior: install`. Une session DockPad/MCP ouverte bloque une mise à niveau silencieuse : fermer les processus puis relancer `winget upgrade`. Le mode silencieux ne tue pas ces processus. Le ZIP portable n’est pas le paquet WinGet ; installer le Setup lors du passage à WinGet évite de supposer qu’une archive extraite est enregistrée dans Windows.

`pack.ps1` conserve aussi le nom immuable `DockPad-X.Y.Z-win-x64-Setup.exe`. Après la signature et la définition de la licence :

```powershell
./tools/velopack/winget.ps1 -Version X.Y.Z -Installer ./release/velopack/DockPad-X.Y.Z-win-x64-Setup.exe -License <identifiant> -LicenseUrl https://github.com/syl-craft/DockPad/blob/vX.Y.Z/LICENSE
winget validate --manifest ./release/winget/s/syl-craft/DockPad/X.Y.Z
```

Le générateur produit les trois manifestes (version, locale, installateur), exige une signature valide et calcule SHA256 sur le fichier final. La licence n’est pas inventée : elle dépend de NIN-6. La publication au dépôt communautaire et la configuration SignPath restent dans NIN-8/NIN-9.

## Vérifications

Les tests unitaires couvrent les états de recherche/téléchargement, annulation, reprise, double clic, échec d’application, chemins stables, profil, PID réutilisé, détection réelle par Restart Manager et transfert des liens en attente. `DialogShot updates` et `DialogShot update-blockers` rendent les fenêtres sans utiliser le profil réel. `test-packages.ps1` construit deux versions d’une application de test isolée, applique la mise à jour, vérifie le redémarrage, le transfert du lien, la conservation d’un fichier de profil et les flux MCP, puis vérifie qu’un MCP actif n’est pas tué par l’updater. Il vérifie aussi un verrou externe, la reprise après libération et l’installation/mise à niveau silencieuse avec la version ARP attendue, suivie de la désinstallation de la fixture.

Mesure locale du 29 septembre 2026, 20 passages après chauffe, application de test et pipe isolés : médiane **102,0 ms** pour runtime + relais direct, **109,7 ms** avec le lanceur stable et relais rapide, contre **151,6 ms** si l’initialisation Velopack est exécutée avant chaque relais. P95 : 123,7 / 153,2 / 183,4 ms respectivement. Cette mesure isole le coût du lanceur et du SDK ; ce n’est pas une mesure de l’ouverture complète du navigateur. Elle se reproduit avec `DockPad.UpdateProbe.exe --benchmark <racine du paquet de test>`.

`test-app.ps1` archive la révision git demandée (HEAD par défaut ; `-WorkingTree` ajoute les différences suivies), remplace uniquement les identifiants des tubes/mutex/clés de registre par ceux de la fixture et compile **DockPad lui-même** en deux versions de test. Un bureau Windows séparé héberge les fenêtres, sans basculer le bureau interactif. `DOCKPAD_PROFILE_DIR` et un raccourci réservé à la fixture isolent le profil. Un hook CLR de test exerce les contrôles WPF dans le processus, via le comportement `OnClick` des boutons et leurs événements routés, sans appeler les gestionnaires privés. Ce n’est pas une simulation de souris physique. Le parcours réussi traverse le vrai dialogue, le backend Velopack et les paquets locaux jusqu’au redémarrage ; il ne contourne plus l’interface pour appeler directement le SDK.

Le banc vérifie l’ouverture par la commande de l’application, la préférence automatique persistée, les états à jour/disponible/erreur, les notes, la progression, les boutons désactivés, l’annulation et la reprise. Des erreurs contrôlées couvrent la recherche, le téléchargement et l’application ; un autre dialogue ouvert doit empêcher l’installation. Des rendus PNG couvrent français/anglais/pseudo-traduction, clair/sombre et dimensions minimales. Un vrai relais MCP est listé comme blocage : absence de sélection, report, refus puis acceptation de la fermeture forcée, maintien d’un second processus non sélectionné, libération normale et bouton Réessayer. La version redémarrée recherche ensuite à nouveau et doit se déclarer à jour.

Avant/après, le banc vérifie l’enregistrement du raccourci et son handler WM_HOTKEY, les commandes de registre HTTP/HTTPS/autostart/injection, l’ouverture effective des fenêtres URL/injection et la lecture MCP. Les hashes des configurations juste avant installation sont comparés après redémarrage (le scénario précédent modifie volontairement la préférence automatique). L’événement Exit confirme la libération du mutex, du raccourci et des quatre tubes **avant la fin du processus**. Les clés de test sont supprimées ensuite. Aucune modification de UserChoice ou des clés DockPad habituelles. `ui-progress.txt`, `ui-passed.json`, les PNG et les preuves Exit restent dans le dossier temporaire annoncé par le script.

Comparaison supplémentaire sur les vrais exécutables DockPad (mêmes sources, seuls les noms du mutex et des tubes sont isolés) : avant **94,6 ms** de médiane, après packaging **115,5 ms**, P95 127,3 / 174,6 ms, 20 passages après chauffe. `tools/RelayAcceptance` reçoit le chemin de l’ancien exécutable et celui du lanceur empaqueté. Un second passage avec `tools/NetworkProbe` dans `DOTNET_STARTUP_HOOKS` a attaché 50 sondes : aucun événement System.Net.Http, NameResolution ou Sockets dans les relais. Le lanceur natif ne contient aucun appel réseau. Ces mesures locales ne représentent pas le temps de démarrage du navigateur.

Avant la première diffusion signée, compléter sur une VM Windows propre : installation du Setup signé, détection puis mise à niveau via le dépôt WinGet réel, choix du navigateur par défaut par Windows et accès à un coffre/client MCP réel. Ces étapes nécessitent les artefacts de NIN-8/NIN-9 ; les tests isolés ne valident pas la confiance Authenticode ni la publication. Le retour à l’ancienne version en cas d’échec de remplacement dépend de Velopack ; aucun rollback automatique après un crash fonctionnel de la nouvelle application n’est promis.

Références : [cycle de vie Velopack](https://docs.velopack.io/integrating/overview), [source amont épinglée](https://github.com/velopack/velopack/tree/92d6a1c91716729d449034df5c50307dcce39493), [manifestes WinGet](https://github.com/microsoft/winget-pkgs/tree/master/doc/manifest/schema/1.10.0).
