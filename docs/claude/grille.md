# Grille de tuiles

## Création

Le clic et le menu Ajouter d’une cellule libre ouvrent `NewTileDialog`. Un champ unique déduit le type,
le nom et l’icône ; la puce rouvre les cinq cartes. Terminal et Basculer ont des champs dédiés.
Personnaliser replie le nom, les couleurs et l’icône. Avancé ouvre `ShortcutDialog`, conservé pour
l’édition et toutes ses options. Les erreurs sont affichées sous le formulaire à la sortie du champ ;
le bouton reste désactivé tant que la saisie est invalide. `TileCreation` décide sans WPF ni IO,
les faits d’existence étant fournis par l’appelant. Les sites sans protocole sont normalisés en HTTPS.

Captures : `DialogShot tile-new|tile-folder|tile-error fr <png>`, avec `DOCKPAD_SHOT_THEME=dark`
pour le thème sombre. L’hôte de capture utilise son profil temporaire et ne lance pas DockPad.

## Bascule Raccourcis / Favoris

Les deux modes restent visibles dans la barre d’outils. Chaque bouton sélectionne son mode ; la
commande de bascule et ses raccourcis historiques gardent leur fonctionnement. La pastille glisse
en 220 ms si Windows autorise les animations ; l’étoile pleine devient dorée dans Favoris. Le champ
de recherche annonce et affiche le mode filtré. Changer de mode vide la recherche et conserve les
numéros de page propres à chaque grille.

## Cellules libres et dépôt

Une cellule libre affiche « Cliquer ou déposer » au survol et au focus clavier. Le dépôt d’un dossier,
fichier, raccourci Internet `.url` ou lien HTTP(S) est accepté. La cible prend le fond d’accent et
annonce « Déposer · nom ». Sortir de la cible restaure son style ; la création garde l’adresse de
la cellule et de sa sous-case. Une cible occupée conserve la confirmation par l’éditeur avancé.

## Découvrir DockPad

Le panneau fait partie de la fenêtre principale et réserve 300 px à droite (280 px de contenu),
sans recouvrir les six colonnes. Il est ouvert par défaut, repliable en pastille à anneau de
progression et masquable définitivement. Le menu ☰ permet de le rouvrir, même après masquage.
Les gestes O1–O10 sont toujours proposés ; O11 exige un assistant détecté, O12 exige Claude Code.
L’état `discovery` de `settings.json` porte `collapsed`, `dismissed` et les identifiants `completed`.
La lecture accepte une section absente, nulle ou mal typée, ignore les identifiants inconnus et
conserve le reste des réglages. `DiscoveryService` enregistre les transitions sous `ConfigLock.Gate`.

Les coches suivent les gestes réussis : raccourci global, enregistrement, dépôt, lancement par
l’overlay, déplacement, ajout de page, disposition groupée, étoile du navigateur, choix du terminal,
installation d’un prédéfini, affichage Usage IA et premier appel MCP réussi. Les actions avortées ne
cochent pas l’étape. « Montrer » fait pulser la zone visée ; les animations de surbrillance, de coche
et de bascule respectent `SystemParameters.ClientAreaAnimation`. Toutes les étapes cochées : message
court puis repli après deux secondes. Les abonnements et minuteurs sont libérés à la fermeture.

Captures du panneau : `DOCKPAD_SHOT_DISCOVERY=open|pill`, `DOCKPAD_SHOT_LANG=fr` et
`DOCKPAD_SHOT_THEME=light|dark` avec `UsageShot window-unlocked <png>`.
Les captures du dépôt utilisent `DOCKPAD_SHOT_CELL=hover|drop`.

Écarts assumés : hauteur de la création adaptée au contenu (319–425 px repliée, au lieu du cadre
HTML fixe de 680 px), barre de titre native Windows ; édition existante conservée dans l’éditeur
avancé. Les six colonnes et dimensions de tuiles existantes sont conservées ; les marges se resserrent à
16 px et la fenêtre atteint les 1040 px de la maquette lorsque le panneau est ouvert. Les icônes proviennent des applications
et des sites, plutôt que des exemples dessinés de la maquette.

La fenêtre des entrées du menu Windows porte désormais ce nom explicitement, pour la distinguer
des tuiles. Les nouveaux états de capture `tile-url`, `tile-terminal`, `tile-switch` complètent
`tile-new`, `tile-folder`, `tile-error`. Les captures se rangent hors du dépôt, dans
`DockPad-media/captures/creation-tuile/`.
