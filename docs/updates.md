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
apparaître parmi les bloqueurs détectés par leur chemin d'exécutable.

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

## Bibliothèque Mue

Mue 0.4.0 : DockPad conserve `Refuse` et un `Summary` nul, donc ni confirmation ni Ignorer, et n'appelle ni
`AddMissingDefaults` ni `SetTheme` : son thème et sa barre de titre restent les siens. Il fournit tous les textes de Mue
dans ses trois RESX, 1337 comprise ; `UpdateDependencyGuardTests` échoue si Mue ajoute une clé que DockPad n'a pas.
Mue 0.4.1 corrige seulement le cas d'une appli qui n'appelle pas `VelopackApp.Run` ; DockPad l'appelle
(`Program.cs`), rien ne change pour lui.
Mue 0.5.0 ajoute `UpdateCommand`, la mise à jour en ligne de commande, sans changer la fenêtre : voir
« Ligne de commande » ci-dessous.
Mue 0.6.0 affiche en bas de la fenêtre Mises à jour le crédit « Mises à jour par Mue » (plume et lien vers
GitHub) : DockPad le garde (constructeur sans options) et fournit `Update_Credit` dans ses trois RESX. Contraste
de `Brush.TextSubtle` sur son pied : 5,2 à 5,7 en clair, 6,2 à 7,1 en sombre.
Mue 0.6.2 : l'indicateur de version en bas de la grille est la pastille `UpdateBadge` de Mue, avec son style par
défaut (contour au repos, retour au survol). Ses marges verticales de -6 px gardent la hauteur de la barre.

Le moteur, ses contrats et ses tests génériques vivent dans le dépôt
[Mue](https://github.com/syl-craft/Mue), version **0.6.3** : `Mue` porte le cœur sans WPF ni
Velopack, `Mue.Velopack` le backend **Velopack 1.2.161** et ses chemins, `Mue.Wpf` les dialogues.
`Services/Updates` et les deux dialogues locaux n'existent plus dans DockPad.

`Services/UpdateHost` conserve les adaptateurs DockPad : `LocUpdateTexts` configure les
traductions au chargement du module, les clés RESX `Update_*` restent dans DockPad, le journal
et les réglages restent ceux de l'application. La classification MCP, `AppInstallation`,
`PendingRelays`, la préparation et la sortie restent aussi dans l'hôte.
`DockPadUpdates.Service` fournit le moteur ; `DockPadUpdates.CreateDialog()` fournit le dialogue.
Les appelants qui injectent un moteur de fixture peuvent construire `Mue.Wpf.UpdatesDialog`
avec leurs dépendances explicites.

Les contrats sont `IUpdateTexts`, `IUpdateLog`, `IUpdateSchedule`, `IUpdateBackend`,
`IUpdateBlockerClassifier`, `IUpdateBlockerFinder` et `IUpdateDialogHost` (propriétaire `object`,
sans type WPF). `UpdateServiceOptions` injecte `CanSearch` et `TimeProvider` ; les délais
restent 20 secondes, 15 minutes et six heures entre recherches.
`WindowsUpdateBlockerFinder` conserve Restart Manager, WMI et le contrôle PID/date avant
fermeture. `UpdateBlockers` conserve les opérations pures de sélection et d'identité.

Les dialogues `Mue.Wpf` utilisent les mêmes ressources de style de l'application. Leur extension
`{mue:T}` suit `UpdateTexts.LanguageChanged` ; le convertisseur booléen appartient à la fenêtre.
`ShutdownBehavior` vaut `Refuse` pour les binaires adaptés de DockPad. Le backend standard
choisit `Kill` sur Windows et `AskToQuit` sur macOS. `LatestReleaseOnly` reste désactivé dans DockPad. `UpdateDependencyGuardTests` interdit la réintroduction des sources
extraites dans DockPad ; la garde des traductions reconnaît les clés `Update_*` fournies à Mue.

`CheckAsync` contrôle le profil et les fenêtres ouvertes sans préparer l'application.
`PrepareAsync`, appelé une seule fois après résolution et contrôle final des bloqueurs,
attend `PendingWrites`, retire les secrets du presse-papier puis contrôle de nouveau les fenêtres.
Reporter ne vide donc plus le presse-papier. Le résumé facultatif de vérification est nul dans
DockPad : les deux dialogues gardent leur géométrie.

`FileUpdatePendingStore` utilise `AppPaths.UpdatePending` (`update-pending-version` dans le
profil), distinct du marqueur d'installation `.dockpad-update`. Le démarrage résident appelle
`VerifyLaunch` et journalise succès ou retour arrière avec les versions attendue et courante.
`OnRestarted` et `AppInstallation.EndUpdate` conservent leur rôle.

La détection lit chemin et date de démarrage avec un accès Windows limité. Un processus illisible
signalé par Restart Manager reste bloquant, avec la mention « informations indisponibles » et son PID.
Le classifieur conserve les exclusions du lanceur stable hors de tous les chemins de la requête.

`LocUpdateTexts.TryGet` permet le repli vers les textes fr/en de Mue pour les clés absentes de DockPad.
`MueStyleKeys.Missing` est vérifié avec les deux thèmes ; DockPad n'ajoute pas les styles par défaut.
Le bouton `TxtVersion` reste local : le nouveau `UpdateBadge` impose une cible de 40 px et une
pastille de 26 px, contrairement à la géométrie actuelle, et son intégration n'a pas de référence
complète sans mise à jour permettant de garantir l'identité pixel.

Le flux local est défini par `MueFeed` dans `Directory.Build.props`, par défaut
`C:\Users\Sylvain\nuget-local`, surchargeable avec `-p:MueFeed=...`. `MueVersion` vaut `0.6.3` par défaut et se surcharge avec
`-p:MueVersion=0.6.3-bN.M` pour les trois références. Le script `pack.ps1` du
dépôt Mue compile, teste et publie les trois paquets. Une version publiée ne s'écrase pas :
augmenter la version pour éviter un ancien paquet dans le cache NuGet.

Dans `package.yml`, CI extrait `syl-craft/Mue` au tag `v0.6.3`, empaquette vers un dossier
temporaire du runner et passe ce flux aux tests. La variable `MueFeed` reste disponible pour
le packaging et les bancs suivants. Les sources Mue temporaires sont retirées avant le build
DockPad pour ne pas être prises par ses globs. Le dépôt distant et le tag doivent exister
avant l'exécution de ce workflow.

### Flux de validation des préversions

Dans Mue : `dotnet build Mue.sln -m:4`, puis `dotnet test Mue.sln -m:4 --filter "Category!=RealMachine"`,
puis `./pack.ps1 -Feed <TMP>/feed -Version 0.6.3-bN.M -SkipTests`. Chaque nouvel empaquetage
utilise un nouveau numéro, sans écrire dans le flux de production.

Dans DockPad, passer `-p:MueFeed=<TMP>/feed -p:MueVersion=0.6.3-bN.M` au build et aux tests ciblés
Update/LocKey/Translation/Leet/Resx/Style, puis aux tests WPF Update et à la compilation de DialogShot
et AppAcceptanceHook. Les tests `RealMachine` restent exécutables hors bac à sable.
Les 108 captures DialogShot fr/en/qps-Ploc × clair/sombre/bascule sont comparées pixel par pixel
aux références. `update-blockers-incomplete` est une fixture supplémentaire, hors comparaison.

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
