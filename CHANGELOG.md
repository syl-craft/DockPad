# Changelog

## [1.36.3] — 2026-12-29

### Corrections

- **Les pages tiennent dans le pied de fenêtre.** Plus de barre de défilement sous les numéros de page : ils utilisent toute la largeur libre, le bouton « + » reste visible, et au-delà on fait défiler les pages à la molette.
- **Des icônes plus douces** : gris anthracite au lieu du noir, en clair comme en sombre.
- **Barre Usage IA** : le picto de remise à zéro des quotas a de l'air autour de lui, aligné sur l'heure.
- **Recherche** : le curseur ne chevauche plus le texte « Rechercher dans les raccourcis ».

## [1.36.2] — 2026-12-25

### Corrections

- **La fenêtre reprend sa largeur** quand on masque ou replie le panneau « Découvrir DockPad », même s'il était ouvert au démarrage.
- **Des icônes nettes partout.** Les pictogrammes dessinés avec des caractères (menu, verrou, réduire, mise à jour, ajouts, flèches…) sont remplacés par des icônes Font Awesome, en clair comme en sombre. La bascule Raccourcis montre une vraie grille.
- **Des textes lisibles en thème sombre** : adresse du sélecteur de navigateur, « Autre couleur… », aides et avertissements.
- **La pastille « Découvrir DockPad »** se range dans le pied de page, à côté du raccourci clavier, sans recouvrir les pages.
- **Barre Usage IA** : légendes plus grandes et pourcentages affichés, dans les quatre styles.
- **Gestionnaire de menu contextuel** : les colonnes occupent toute la largeur ; un texte coupé se lit en entier au survol.
- **Des boutons et des questions explicites** : « Relancer en administrateur » remplace « Élever », chaque confirmation dit ce qu'elle demande, et l'icône rouge est réservée aux suppressions.
- **Finitions** : alignements de la création de tuile, réglages Usage IA, injection de secrets, paramètres et serveur MCP.

## [1.36.1] — 2026-12-23

### Nouveautés

- **Les nouveautés s'affichent dans DockPad.** À la fin d'une mise à jour, l'écran « Terminé » fait défiler en images ce qui change, GIF animés compris. « Toutes les nouveautés » ouvre une fenêtre qui liste, mise en forme, chaque version publiée depuis la vôtre, même hors ligne ; le lien vers la page GitHub reste.

### Corrections

- **Découvrir DockPad : chaque étape se coche à la main**, et se décoche. « Montrer » assombrit la fenêtre, entoure la zone concernée et explique quoi faire dans une bulle, avec « J'ai compris » et « Marquer comme fait ».
- **La fenêtre reprend sa largeur** une fois le panneau Découvrir masqué.
- **Le cadre de survol d'une cellule libre** n'est plus coupé quand le panneau est ouvert.
- **Raccourcis et Favoris en icônes seules**, dans la bascule de la barre d'outils.
- **Arrondis harmonisés** dans la création de tuile et la découverte, alignés sur le reste de l'application.

![Raccourcis et Favoris](https://raw.githubusercontent.com/syl-craft/DockPad-media/main/releases/1.36/grid-shortcuts-light.png)

![Découvrir DockPad](https://raw.githubusercontent.com/syl-craft/DockPad-media/main/releases/1.36/discovery-open-light.png)

## [1.36.0] — 2026-12-23

### Nouveautés

- **Créer une tuile en une saisie.** Un clic sur une cellule libre ouvre la fenêtre « Nouvelle tuile » : collez un chemin, un programme ou une adresse, DockPad reconnaît le type, propose le nom et l'icône, et montre l'aperçu de la tuile. « Personnaliser » règle le nom, les couleurs et l'icône ; « Avancé » ouvre l'éditeur complet. Les erreurs s'affichent sous le champ, et une adresse sans protocole passe en HTTPS.
- **Raccourcis et Favoris côte à côte.** Les deux modes sont visibles dans la barre d'outils, en bascule : un clic choisit le mode, la recherche indique celui qu'elle filtre, et chaque grille garde sa page.
- **Déposer dans une cellule libre.** Au survol, une cellule libre affiche « Cliquer ou déposer ». Un dossier, un fichier, un raccourci Internet ou un lien déposé dessus crée la tuile à cet endroit.
- **Découvrir DockPad.** Un panneau à droite de la grille liste les gestes utiles (raccourci global, dépôt, overlay clavier, pages, Usage IA, MCP…) et les coche à mesure que vous les faites ; « Montrer » désigne la zone concernée. Il se replie en pastille, se masque, et se rouvre depuis le menu ☰.

![Créer une tuile en une saisie](https://raw.githubusercontent.com/syl-craft/DockPad-media/main/releases/1.36/tile-new-light.png)

![Déposer depuis l'Explorateur](https://raw.githubusercontent.com/syl-craft/DockPad-media/main/videos/12-explorer-drop-light.gif)

## [1.35.3] — 2026-12-23

### Corrections

- **Les mises à jour s'installent à nouveau.** Depuis la 1.35.0, l'installation revenait en arrière sans rien dire : les programmes lancés depuis DockPad (terminaux, DockPad Terminal Control…) gardaient son dossier d'installation ouvert. DockPad et tout ce qu'il lance travaillent maintenant hors de ce dossier. Pour passer à cette version, fermez une dernière fois les programmes lancés par l'ancienne.
- **La mise à jour montre ce qui la bloque.** Une fenêtre animée regroupe les programmes à fermer, suit leur fermeture une à une, ferme de nouveau ceux qui se relancent (relais MCP des sessions IA), puis déroule les étapes de l'installation. Si elle échoue quand même, DockPad explique au redémarrage ce qui l'a empêchée et propose de fermer le programme fautif puis de réessayer.

## [1.35.2] — 2026-12-22

### Corrections

- **Lancer depuis la recherche marche à tous les coups.** Après une recherche, Entrée, le clic ou le double-clic sur un résultat ne lançaient parfois rien : le clic fermait la liste avant le lancement, et Entrée était ignorée quand la liste était fermée ou qu'aucune ligne n'était sélectionnée. Entrée lance maintenant le résultat sélectionné, ou le premier, et un clic lance la ligne touchée.
- **Un bandeau confirme chaque lancement.** « Lancement de {nom}… » s'affiche en haut de la grille pendant le démarrage ; en cas d'échec, il passe en rouge avec la raison. Un second lancement est ignoré tant que le premier n'a pas rendu la main.
- **Le bouton Parcourir est visible.** Dans les fenêtres de création de tuile et d'entrée du menu contextuel, le bouton « … » se réduisait à un point sans bord : il est maintenant encadré, lisible et porte l'infobulle « Parcourir… ».

## [1.35.1] — 2026-12-21

### Corrections

- **Les serveurs MCP de DockPad s'arrêtent avec la session Claude qui les a lancés.** Quand Claude Code se fermait sans refermer proprement la connexion, son serveur `DockPad.exe --mcp` restait en mémoire, environ 20 Mo chacun : des dizaines pouvaient s'accumuler au fil des jours. Chaque serveur surveille maintenant le programme qui l'a lancé et s'arrête à sa disparition.

## [1.35.0] — 2026-11-13

### Nouveautés

- **Barre Usage IA : carte de détail au survol des jauges.** Dans les quatre styles de la barre de droite et dans le bandeau du bas, survoler une jauge de quota ouvre une carte à la place de l'infobulle texte : l'IA et la fenêtre (session ou semaine), le pourcentage consommé en grand et le restant, l'heure de remise à zéro et le temps qu'il reste avant (« dans 38 min »), l'autre fenêtre de la même IA, et la mention d'un relevé ancien ou d'une alerte. La carte reste ouverte quand la souris passe dessus : son lien **Ouvrir la page de consommation ↗** mène à la page de l'IA, sans changer l'IA mise en avant. Au clavier, Tab atteint le lien et Échap ferme la carte. Le processeur et la mémoire gardent leur infobulle.

### Corrections

- **DockPad ne consomme plus de processeur en continu.** Chaque minute, la barre Usage IA relisait en entier les journaux de Claude Code et de Codex depuis le début du mois, plusieurs Go sur un poste très utilisé : jusqu'à un cœur et demi occupé en permanence, et des menus qui se figeaient par moments. DockPad ne lit plus que ce qui a été ajouté depuis la minute précédente ; les totaux affichés sont les mêmes.
- **Le menu clic droit d'une tuile dossier s'ouvre sans attendre.** Ses entrées et leurs icônes sont préparées à l'avance, et suivent toujours les changements faits dans le gestionnaire de menu contextuel.
- **Dans le bandeau du bas, une jauge dont le relevé est ancien passe en gris**, comme dans la barre de droite.

## [1.34.3] — 2026-11-07

### Corrections

- **Pastille de version lisible au clic.** Quand DockPad est à jour, un clic sur la pastille en bas à gauche lui donnait un fond trop proche de son texte, illisible en contraste élevé : elle garde maintenant un fond clair et prend un contour bleu pendant l'appui.

## [1.34.2] — 2026-11-07

### Nouveautés

- **Indicateur de version plus lisible.** En bas à gauche de la fenêtre principale, la version s'affiche dans une pastille à contour fin, dans la police de l'interface, même quand DockPad est à jour ; elle réagit au survol et ouvre toujours la fenêtre Mises à jour. Quand une nouvelle version attend, la pastille bleue « v1.34.1 → 1.34.2 » garde ses couleurs. La barre du bas garde sa hauteur.

## [1.34.1] — 2026-11-07

### Nouveautés

- **Crédit « Mises à jour par Mue » dans la fenêtre Mises à jour.** En bas à gauche, une petite plume et un lien mènent au projet [Mue](https://github.com/syl-craft/Mue), la bibliothèque qui gère désormais les mises à jour de DockPad. La fenêtre garde sa taille : la zone des notes de version raccourcit d'une ligne.

## [1.34.0] — 2026-11-07

### Nouveautés

- **Mise à jour en ligne de commande, pour un script ou un agent IA.** `current\DockPad.exe update` cherche, télécharge et installe la nouvelle version sans aucune fenêtre ; `--check` se contente de chercher, `--json` répond par un seul objet JSON, `--restart` relance DockPad après l'installation. Si DockPad est ouvert, la commande s'arrête et liste ce qui bloque ; avec `--close-blockers`, elle lui demande de quitter (il refuse tant qu'une fenêtre autre que la grille est ouverte) et arrête les relais MCP, comme la fenêtre Mises à jour. Le code de sortie dit ce qui s'est passé : 0 à jour ou installé, 10 nouvelle version disponible, 20 bloqué, 22 installation manuelle sans mises à jour, 1 erreur.
- **Moteur de mise à jour partagé.** La recherche, le téléchargement, la détection des programmes qui bloquent et la fenêtre Mises à jour viennent désormais de [Mue](https://github.com/syl-craft/Mue), une bibliothèque commune à DockPad et à d'autres applications. La fenêtre et son comportement ne changent pas.

## [1.33.1] — 2026-11-03

### Corrections

- **Barre Usage IA : le quota Codex ne disparaît plus pendant une session Codex.** Quand Codex travaillait, sa colonne et son point d'alerte pouvaient s'effacer d'un coup jusqu'au relevé suivant : un relevé écrit par Codex pendant la lecture était écarté comme s'il venait du futur.

## [1.33.0] — 2026-11-01

### Nouveautés

- **Mises à jour : fenêtre refaite.** Le titre, le bandeau et les boutons suivent l'état (à jour, nouvelle version, téléchargement, prête, échec). Les pastilles « version installée → nouvelle version » mènent à la release GitHub, et les notes s'affichent mises en forme, sans `#` ni `**`. Le pied de fenêtre donne l'heure de la dernière recherche automatique.
- **Nouvelle version en bas de la fenêtre principale** : quand une mise à jour est détectée, le numéro de version en bas à gauche devient un bouton « v1.32.0 → 1.33.0 » qui ouvre la fenêtre Mises à jour. Le bouton ↻ du haut disparaît.
- **Programmes qui bloquent la mise à jour** : regroupés par programme, avec le nom du programme qui a lancé chaque relais MCP de DockPad (Claude Code, Claude Desktop…). Les relais, cochés par défaut, s'arrêtent sans fenêtre à fermer. Si un programme refuse de se fermer, la même fenêtre propose « Forcer l'arrêt et installer », sans seconde boîte de dialogue.
- **Barre Usage IA, styles Réservoir et Anneaux : jauges cliquables.** Un clic sur une petite jauge l'affiche en grand : une fenêtre de quota, le processeur ou la mémoire. Le choix tient jusqu'au prochain changement d'IA mise en avant et suspend le mode Auto. Dans le style Anneaux, un clic sur le double anneau du bas affiche le processeur, puis la mémoire, puis revient à la fenêtre la plus consommée. Un clic sur le logo de la grande jauge ouvre la page de consommation de l'IA, quand elle en a une (Claude, Codex).
- **Couleur de bande des tuiles.** Une nouvelle tuile dossier prend automatiquement la couleur de l'onglet de son terminal, tirée du nom du dossier : le même dossier a la même couleur sur sa tuile et dans son onglet Windows Terminal. La fenêtre de la tuile permet de choisir une autre couleur ou de revenir à celle du type. Les outils MCP `dockpad_shortcut_add` et `dockpad_shortcut_update` acceptent `color` (`#RRGGBB`), et `dockpad_grid_get` la renvoie.

## [1.32.0] — 2026-11-01

### Nouveautés

- **Usage IA : barre verticale à droite de la grille**, comme la colonne latérale du Stream Dock. Dans **☰ → Paramètres → 📊 Usage IA**, la nouvelle option **Position** choisit entre **En bas**, le bandeau habituel, et **À droite** : une barre de la largeur d'une tuile, qui s'arrête au bas de la grille. La fenêtre s'élargit juste assez pour la loger.
  - Quatre styles au choix par vignettes : **Colonnes** (par défaut), **Héros**, **Anneaux** et **Réservoir**. Les logos des IA restent en haut de la barre.
  - **IA mise en avant** : en **choix manuel**, un clic sur un logo, la molette ou Ctrl + Tab change d'IA ; en **Auto**, la barre bascule seule sur l'IA la plus proche de sa limite.
  - **Charge du PC** : le processeur et la mémoire s'affichent dans la barre, avec en option la courbe des 60 dernières secondes dans le style Héros.
  - Un texte raccourci dans la barre donne son texte complet en infobulle.

## [1.31.1] — 2026-10-28

### Nouveautés

- **Stream Dock : styles des touches Néon et Aplat**, pensés pour le petit écran du dock. **Néon**, désormais par défaut : fond gris anthracite, icône en grand, nom blanc et un trait de la couleur de l'icône. **Aplat** : la couleur de l'icône en aplat sur toute la touche. Le style **Classique** reste disponible : **Options → Stream Dock → Style des touches**, trois vignettes dessinées avec vos premières tuiles ; un clic l'affiche aussitôt sur le dock, Enregistrer le garde, Annuler remet l'ancien.
- **Stream Dock : image de démarrage** aux couleurs de DockPad, affichée environ 2 s à la mise sous tension du dock. **Options → Stream Dock → Image de démarrage** : aperçu, « Choisir une image… » pour la vôtre (exactement 854 × 480 px, une autre taille est refusée), « Image DockPad » pour revenir à celle de DockPad, et « Appliquer au dock », seul bouton qui l'écrit dans la mémoire du dock ; le dock la montre alors 3 s, puis revient sur la page affichée.

### Corrections

- **Stream Dock en veille** : le dock s'éteint quand l'ordinateur se met en veille ou que la session est verrouillée, et se rallume au réveil ou au déverrouillage.

## [1.31.0] — 2026-10-27

### Nouveautés

- **Stream Dock 293S V3** : pilotage depuis l'onglet dédié **Options → Stream Dock**, avec synchronisation facultative des pages Raccourcis dans les deux sens. La colonne latérale continue affiche les quotas IA, le processeur et la mémoire, avec quatre rendus au choix par vignettes : **Colonnes** (par défaut), **Pile héro**, **Anneaux** et **Réservoir** ; un clic sur une vignette l'affiche aussitôt sur le dock. Dans le rendu Colonnes, le logo de chaque IA couvre ses fenêtres de quota. L'IA choisie dans les onglets du bandeau Usage IA passe en tête de la colonne (grande jauge de Pile héro et du Réservoir, premier cadran des Anneaux, premières barres des Colonnes). Le rendu Réservoir indique le temps restant avant la remise à zéro des fenêtres 5 h (arrondi au-dessus : en heures, puis en minutes sous l'heure). La colonne conserve le processeur et la mémoire lorsque le bandeau Usage IA est désactivé. Les réglages s'appliquent à la sauvegarde sans redémarrage ; Annuler conserve les valeurs précédentes. Les deux cases sont désactivées par défaut. Fermer le logiciel du fabricant avant activation ; le dock continue de fonctionner fenêtre cachée et reprend après la veille Windows.

### Corrections

- **Icônes plus nettes** : une icône plus grande que sa case garde ses traits fins une fois réduite, dans la grille comme dans les fenêtres de DockPad.

### Documentation

- README, en anglais et en français : vidéo de présentation du Stream Dock (30 s).

## [1.30.1] — 2026-10-13

### Corrections

- **Sécurité : un nom de dossier ne peut plus ajouter de commande au lancement d'un terminal.** Un dossier au nom piégé — `p'; commande; #`, ou un `;` pour Windows Terminal — pouvait faire exécuter une commande au clic droit « Ouvrir un terminal… » ou par une tuile Terminal. Le dossier est désormais échappé selon le programme lancé : Windows Terminal, PowerShell 7 et Windows PowerShell. Les raccourcis prédéfinis installés **avant la 1.29** inscrivent encore l'ancienne commande : les réinstaller depuis **☰ → Raccourcis prédéfinis**.
- **Le raccourci « Ouvrir un agent local (Ollama) » porte le logo d'Ollama** : l'exécutable n'embarque aucune icône, le logo de l'installateur est recopié dans le profil. Réappliquer le raccourci depuis **☰ → Raccourcis prédéfinis** pour mettre à jour l'icône.

## [1.30.0] — 2026-10-13

### Nouveautés

- **Agent IA local avec Ollama** : la fenêtre **☰ → Paramètres → 📊 Usage IA** gagne une section **Agent local (Ollama)**, avec deux champs, **Harness** (`claude`, `codex`, `opencode`…) et **Modèle** (`ministral-3:3b`…). Une fois les deux remplis, et si Ollama est installé, le raccourci prédéfini **« Ouvrir un agent local (Ollama) »** apparaît dans **☰ → Raccourcis prédéfinis** : un clic droit sur un dossier y lance `ollama launch <harness> --model <modèle>`, dans le terminal par défaut.
  - Les deux champs n'acceptent que lettres, chiffres et `. _ : / -` : rien de ce qui pourrait glisser une autre commande dans la ligne lancée n'est enregistré.
  - Changer de modèle fait passer le raccourci installé à « mise à jour disponible ».

### Documentation

- README, en anglais et en français : l'agent local dans la liste des raccourcis prédéfinis.

## [1.29.0] — 2026-10-12

### Nouveautés

- **Terminal par défaut** : **☰ Menu → Options → Intégrations → Terminal par défaut** choisit le terminal de toutes les tuiles Terminal et des raccourcis prédéfinis Claude, Codex, Antigravity et PowerShell — Automatique, ou un terminal de la nouvelle fenêtre Terminaux. La commande finale s'affiche, et **Tester** la lance.
- **Fenêtre Terminaux** (**☰ → Paramètres → 💻 Terminaux**), construite comme celle des navigateurs : les terminaux détectés — Windows Terminal, PowerShell 7, Windows PowerShell, WezTerm —, une case pour en masquer un, **↻ Redétecter**, l'ordre, et **➕** pour ajouter n'importe quel autre programme. La liste vit dans `terminals.json`, inclus dans la sauvegarde de configuration.
  - Chaque terminal est un programme et deux modèles d'arguments — ouvrir un dossier, ou y lancer une commande — avec les variables `{folder}`, `{folder-name}`, `{name}`, `{color}`, `{command}` et `{command-ps}`. Le chemin du programme accepte `%LocalAppData%` et les autres variables d'environnement.
- **Une fenêtre Windows Terminal par projet** : les onglets d'un même dossier, tuile ou clic droit, s'ouvrent dans la même fenêtre (`-w "{folder-name}"`), avec une couleur d'onglet.
- **Couleur d'onglet par tuile** : la fenêtre d'une tuile Terminal propose un champ et une palette ; sans choix, une couleur stable tirée du nom du dossier.
- **Clic droit plus rapide et sans réinstallation** : les raccourcis terminal du clic droit passent par un petit lanceur natif, `DockPadTerminal.exe`, qui transmet le dossier à DockPad en une cinquantaine de millisecondes. Changer de terminal ne demande plus de les réinstaller ; il faut les réinstaller **une fois** depuis **☰ → Raccourcis prédéfinis** après cette mise à jour.
- **Raccourci prédéfini « Ouvrir un terminal Antigravity »**, et le logo d'Antigravity dans le bandeau Usage IA.
- **Fenêtres de configuration sur deux colonnes** — Options, Navigateurs, Serveur MCP, Usage IA, Prédéfinis — et plus hautes, pour ne plus défiler.

### Corrections

- Un clic droit à la racine d'un lecteur (`D:\`) ouvre de nouveau le terminal dans ce dossier.

### Documentation

- README, en anglais et en français : section Terminaux, avec sa démonstration animée.

## [1.28.0] — 2026-10-10

### Nouveautés

- **Pièces jointes Vaultwarden et propriété JSON** : un marqueur peut désigner une pièce jointe d'un item, `{{ bw:item:@fichier.json }}`, et en extraire une seule propriété avec `|json:chemin` — par exemple la `private_key` d'une clé de compte de service Google, sans la recopier dans les notes.
  - Le sélecteur vaut aussi pour un champ ou les notes qui contiennent du JSON, avec un chemin pointé et des index de tableau : `config|json:servers.0.host`.
  - Dans un docker-compose, l'annotation `x-bw` accepte `attachment:` à la place de `field:`, et `select:` pour le chemin.
  - Seules les pièces jointes citées sont téléchargées, et jamais écrites sur le disque. Une pièce jointe absente, en double, binaire, de plus de 4 Mo ou de taille inconnue, un JSON invalide ou une propriété sans valeur font échouer le marqueur en le nommant, sans jamais afficher un morceau du contenu.

### Documentation

- README, en anglais et en français : la syntaxe des pièces jointes et du sélecteur JSON.

## [1.27.0] — 2026-10-09

### Nouveautés

- **Secrets et variables GitHub depuis Vaultwarden** : un fichier `.vault` liste les secrets — ou les variables — d'un environnement GitHub Actions, avec pour chacun une référence au coffre et jamais une valeur. Clic droit → **Injecter les secrets…** : DockPad compare l'inventaire à GitHub, déverrouille le coffre, puis envoie les valeurs par la CLI GitHub.
  - L'en-tête `# github-secrets repo=… environment=…` (ou `# github-variables`) nomme la cible ; sans `environment=`, ce sont les secrets du dépôt lui-même.
  - Des variables `@nom = valeur`, citées par `${nom}`, évitent de répéter le dépôt ou le nom d'item. Ce sont des littéraux, jamais envoyés à GitHub.
  - Avant le mot de passe maître, la fenêtre montre ce qui sera créé, ce qui sera écrasé — avec son âge, pour voir venir une clé qui expire — et ce qui n'existe que sur GitHub, signalé et jamais supprimé.
  - Tout ou rien : un seul marqueur non résolu, et rien ne part. Chaque valeur passe par l'entrée standard de `gh`, jamais par une ligne de commande.
  - Un fichier `.vault` est toujours traité comme un inventaire : mal formé, il est refusé avec le motif, jamais rendu dans le presse-papier.
- **CLI GitHub dans les Options** : onglet **Secrets**, champ **CLI GitHub** avec un bouton **Détecter**. Vide, DockPad cherche `gh.exe` dans le `PATH` puis dans le dossier d'installation de GitHub CLI.

### Documentation

- Nouvelle section du README, en anglais et en français, avec une démonstration animée de la synchronisation.

## [1.26.1] — 2026-10-01

### Corrections

- **Mises à jour** : après **Mettre à jour et redémarrer**, la fenêtre affiche « Préparation de la mise à jour… » avec une barre animée, puis « Fermeture de DockPad… », au lieu de paraître figée pendant la recherche des applications bloquantes. Reporter ou abandonner la remet sur « Mise à jour téléchargée ».
- **Applications bloquantes** : une case **Tout sélectionner** coche ou décoche toute la liste, et affiche un tiret quand une partie seulement est cochée. Rien n'est coché par défaut.
- **Quota Codex** : le 1er du mois, la jauge hebdomadaire disparaissait derrière « Quota Codex indisponible » jusqu'à la première session Codex du mois, alors que la semaine courait encore. Le relevé du mois précédent est de nouveau lu ; les jetons du mois ne sont pas touchés.

## [1.26.0] — 2026-10-01

### Nouveautés

- **Quotas Usage IA via le serveur MCP** : nouvel outil `dockpad_usage_get`, le quinzième. Claude Code, Claude Desktop, Codex ou tout autre client MCP lit les quotas de session et de semaine de chaque assistant qui en expose un — aujourd'hui Claude et Codex : pourcentage consommé et restant, heure de remise à zéro, minutes restantes. Chaque entrée porte l'identifiant de son fournisseur ; un relevé ancien est signalé comme tel, un quota momentanément illisible revient avec la notice du bandeau. `provider` lit un seul assistant, même masqué. DockPad relit à chaque appel par les mêmes fournisseurs que le bandeau : l'API de quota d'Anthropic reste appelée au plus une fois toutes les cinq minutes.

### Documentation

- **README en anglais**, version française dans `README.fr.md`, chacun avec un lien vers l'autre.
- **Douze démonstrations animées** dans les README, en thème clair et sombre selon celui du lecteur : lancement, sélecteur de navigateur, bandeau Usage IA, injection de secrets, overlay clavier, tuiles composées, serveur MCP, favoris, thème et langues, mises à jour, menu contextuel, glisser-déposer depuis l'Explorateur. Les vidéos sont hébergées dans le dépôt `syl-craft/DockPad-media`.
- Les captures fixes qui doublaient une démonstration ont été retirées des README.

## [1.25.2] — 2026-09-29

### Corrections

- L’outil de mise à jour se présente comme **DockPad-Updater 1.25.0**, avec un nom, une description et des versions de fichier cohérents, au lieu de **Velopack 0.0.0-local**. Sa version est indépendante de celle de DockPad. La signature numérique reste en préparation.

## [1.25.1] — 2026-09-29

### Interface

- L’entrée **Mises à jour** du menu principal se trouve désormais juste au-dessus de **Quitter l’application**.

## [1.25.0] — 2026-09-29

### Nouveautés

- **Mises à jour intégrées avec Velopack** : menu **Mises à jour**, recherche automatique désactivable, notes de version et progression. Le bouton **Mettre à jour et redémarrer** télécharge puis installe la version disponible. L'annulation et les erreurs permettent de reprendre.
- **Gestion des applications bloquantes** : nom, PID et chemin des processus utilisant les fichiers de DockPad ; sélection explicite, fermeture douce, confirmation distincte avant un arrêt forcé, possibilité de reporter ou de réessayer. Les sessions MCP ne sont pas arrêtées sans consentement.
- **Installation et portable Velopack** : lanceur stable, raccourci global, ouverture de liens, démarrage automatique et commandes MCP conservés après une mise à jour. Le profil reste en dehors du dossier de l'application.
- **Licence MIT** ajoutée au dépôt et aux paquets. La signature SignPath et la publication WinGet restent en préparation ; cette release est non signée.

### Corrections

- Le lien vers l'usage Codex ouvre désormais la page Analytics fonctionnelle.
- Les chemins longs des applications bloquantes restent lisibles à la taille minimale de la fenêtre.

### Migration

- Depuis un ancien ZIP, fermer DockPad puis installer le Setup ou extraire le nouveau portable dans un dossier vide. Cette première migration est manuelle ; les mises à jour suivantes passent par l'application. Les paramètres du profil sont conservés.

## [1.24.0] — 2026-09-27

### Nouveautés

- **Créer les secrets absents pendant l'injection** : quand un fichier demande un item ou un champ que le coffre Vaultwarden n'a pas, un formulaire propose de le créer — un champ de saisie par valeur manquante, groupés par item, avec le même mot de passe maître. DockPad écrit dans le coffre, le relit, puis produit le rendu. *Continuer sans créer* garde le comportement d'avant.
- **Placement des champs** : `password`, `username`, `notes` et `totp` vont dans les champs standards d'un item Identifiant ; tout autre nom devient un champ personnalisé masqué. Un item existant est complété sans rien perdre de sa fiche.
- **Collection par défaut** : nouveau réglage dans Options → Secrets, pour ranger les items créés dans une organisation. La liste du formulaire part de ce réglage et reste modifiable.

### Sécurité

- Les valeurs saisies passent à la CLI Bitwarden par l'entrée standard, jamais en ligne de commande ; une nouvelle garde de test le vérifie. La clé de session ne survit pas à l'injection, y compris en cas d'échec, d'annulation ou de fermeture de la fenêtre.

## [1.23.1] — 2026-09-26

### Corrections

- **Quota Codex** : un relevé de plus de 15 minutes reste affiché tant que sa fenêtre court, daté (« 27 % semaine · il y a 1 h »), au lieu de disparaître derrière « Quota Codex indisponible ». Codex n'expose pas d'API de quota : le relevé local ne se renouvelle qu'en utilisant Codex, et la jauge était donc masquée la plupart du temps. La notice ne s'affiche plus que pour une fenêtre expirée ou en l'absence de tout relevé.
- **Modèle Codex** : la colonne Modèle du bandeau Usage IA affiche le modèle réellement utilisé, lu au début de chaque tour ; elle restait vide. Sans activité sur la période, elle affiche le modèle configuré dans `config.toml`.
- **Icône des tuiles dossier** : une tuile `OpenFolder` créée sans icône — par le serveur MCP ou par la fenêtre d'ajout — reçoit l'icône dossier par défaut, comme celles déposées depuis l'Explorateur.

## [1.23.0] — 2026-09-24

### Nouveautés

- **Tuiles groupées pilotables par le serveur MCP** : le nouvel outil `dockpad_group_set` crée un groupe 2 × 2 ou 2 + 4 sur une case vide ou autour d'une tuile existante, change sa disposition, son nom ou sa couleur. Les sous-cases se remplissent avec `dockpad_shortcut_add` et un `slot` ; `shortcut_update`, `shortcut_delete` et `shortcut_move` visent une sous-case avec `slot`, et `shortcut_move` range une tuile dans une sous-case libre avec `toSlot`. `dockpad_grid_get` expose la couleur des groupes et leurs sous-cases libres.

### Corrections

- **Icônes à l'ajout par MCP** : elles sont posées sur les tuiles réellement créées, et non plus sur les dernières de la liste.

## [1.22.0] — 2026-09-17

### Nouveautés

- **Menus contextuels** : le nom du raccourci ou du groupe apparaît en tête du menu au clic droit.
- **Nom et couleur des groupes** : libellé compact en bas de carte, nom et couleur modifiables au clic droit. Une seule bande colorée identifie le groupe entier, violette par défaut. Glisser le nom déplace le groupe entier ; le curseur de déplacement apparaît uniquement quand le cadenas est déverrouillé. Le dépôt sur une autre carte échange les groupes sans déplacer leurs enfants séparément.
- **Tuiles composées** : dispositions simple, 2 × 2 et 2 + 4, avec une icône et une action par sous-case, dans les raccourcis et les favoris.
- **Réorganisation des groupes** : déplacement par clic ou glisser-déposer, échanges entre raccourcis et déplacement d'un groupe entier. Les changements de disposition sont bloqués si trop de raccourcis restent dans le groupe.
- **Recherche et clavier** : les raccourcis des groupes sont recherchables ; la touche d'une tuile composée ouvre le choix de son raccourci.
- **Logos des fournisseurs** : le bandeau Usage IA affiche les logos vectoriels de Claude et de Codex à la place de la pastille colorée, et ses onglets prennent un fond de carte avec un état sélectionné explicite. Les fournisseurs sans logo gardent leur pastille.
- **Fournisseur « Claude »** : le libellé par défaut « Claude Code » est raccourci en « Claude ». Un nom personnalisé n'est jamais écrasé.
- **Relevé Codex sans fenêtre exploitable** : une notice donne la date du dernier relevé local et la marche à suivre pour le rafraîchir, au lieu de laisser la place des jauges vide.

## [1.21.0] — 2026-09-10

### Nouveautés

- **Mode Favoris** : une seconde grille avec ses propres pages, alimentée depuis l’étoile de la popup de choix du navigateur. Le menu contextuel permet de déplacer une tuile entre les raccourcis et les favoris.
- **Raccourci prédéfini Codex** : détection de l’exécutable installé, lancement par son chemin absolu et icône ChatGPT.
- **Quotas Codex dans Usage IA** : lecture du dernier relevé local, jauges de session et de semaine selon les fenêtres disponibles, et lien vers la page web des usages Codex. Une jauge seule occupe toute la largeur disponible.
- **Quotas périmés signalés** : une fenêtre expirée ou un relevé Codex de plus de 15 minutes est masqué ; une notice explique l’absence de jauges. Aucun accès aux identifiants ni appel réseau supplémentaire.

### Corrections

- **Configurations JSON** : sauvegardes atomiques et protection contre l’écrasement d’un fichier illisible ou invalide.
- **Communications entre processus et MCP** : lectures et écritures annulables, délais bornés et meilleure disponibilité face aux clients bloqués.
- **Fichiers de secrets** : validation des noms et des doublons avant écriture, protection du fichier `.gitignore` et fichiers temporaires uniques.
- **Ouverture des liens** : transmission à l’instance active avant l’initialisation WPF pour réduire le délai de lancement.
- **Navigation des grilles** : corrections du routage des actions, des pages et des sauvegardes pour les favoris.

### Documentation et validation

- README enrichi avec les quotas Codex, le lien de téléchargement et de nouvelles captures du bandeau Usage IA.
- 804 tests réussis ; captures produites avec des données de démonstration.

## [1.20.0] — 2026-08-30

> Les versions 1.14.0 à 1.19.0 n'ont jamais été publiées : elles ont vu la même fonctionnalité
> changer de forme plusieurs fois. Leurs notes sont réunies ici, dans l'état qui part réellement.

### Nouveautés utilisateur

#### Injection de secrets depuis Vaultwarden

Clic droit sur **n'importe quel fichier** → *Afficher plus d'options* → **« Injecter les secrets… »**.
DockPad demande le mot de passe maître du coffre, puis produit ce que le fichier réclame — **le
fichier dit lui-même ce qu'on fait de lui**, il n'y a rien à choisir au moment du clic.

- **Des marqueurs `{{ bw:item:champ }}`** → le fichier rendu dans le **presse-papier**, prêt à coller
- **Des annotations `x-bw:` sous `secrets:`** → les **fichiers de secrets** écrits dans un
  sous-dossier `secrets/`, à côté du compose. Sans saut de ligne final : `containerboot` lit
  `TS_AUTHKEY` sans rien rogner, un caractère de trop y casse l'authentification Tailscale
- **Les deux à la fois** → les deux, en un seul déverrouillage du coffre, avec un écran pour choisir
  ce qu'on veut produire — posé **avant** le mot de passe maître
- **Un antislash échappe un marqueur** : `\{{ bw:item:champ }}` s'écrit tel quel, sans son antislash, et
  n'est jamais cherché dans le coffre. Un fichier qui *documente* la syntaxe — un `CLAUDE.md`, un
  README — passait jusqu'ici pour un fichier à secrets

**Une annotation peut désigner un modèle plutôt qu'une valeur** :
`template: templates/ntfy-config/server.yml` fait rendre ce fichier avec les valeurs du coffre et
écrire le résultat sous le nom de `file:`. C'est la forme des fichiers de **structure** dont seules
quelques valeurs sont sensibles : le modèle reste versionné à sa place, et `secrets/` ne contient que
du produit — il s'ignore lui-même par un `.gitignore` posé automatiquement.

**Une clé absente du coffre n'annule pas le reste.** Les secrets présents sont écrits, le rendu est
produit, et un écran **ambre** liste ce qui manque, sélectionnable pour aller créer la clé. Trois
garde-fous tiennent la garantie à sa place :

- un marqueur non résolu **reste littéral** — il est sa propre trace, visible dans ce qu'on colle ;
- un fichier de secret n'est **jamais** écrit vide ni à moitié rendu : un conteneur partirait avec
  une valeur fausse et échouerait bien plus loin ;
- n'avoir **rien** résolu du tout reste un échec.

**Les fichiers dont la clé a disparu du coffre sont signalés, jamais supprimés d'office** : un coffre
temporairement inaccessible ne doit pas détruire un déploiement qui marche. Leur suppression demande
un clic.

**Le presse-papier attend un clic quand des fichiers l'accompagnent.** Le décompte courait pendant
qu'on copiait les fichiers sur le NAS, et le rendu était effacé avant d'avoir été collé. Trois
commandes l'accompagnent : *Arrêter le décompte* — qui ne désarme pas le filet, le presse-papier est
toujours vidé à la fermeture de DockPad —, *Vider le presse-papier*, et *Supprimer les fichiers
générés*. Quand le presse-papier est la seule sortie, rien n'attend : c'est toujours zéro clic.

**Une case « Synchroniser le coffre avant d'injecter », cochée par défaut.** La CLI Bitwarden lit un
cache local : sans elle, un item qu'on vient de modifier n'est pas encore visible, et c'est une
valeur périmée qui part sur le NAS. Une synchronisation qui échoue ne bloque pas, mais le
compte-rendu le dit.

**Le presse-papier est marqué confidentiel** : le rendu n'entre ni dans l'historique `Win+V`, ni dans
la synchronisation entre appareils. Il s'efface après 90 s, et **seulement s'il porte encore ce que
DockPad y a mis** — si tu as copié autre chose entre-temps, rien n'est touché. Aucune clé de session
n'est conservée : le mot de passe maître est redemandé à chaque injection.

**Onglet Secrets** dans les Options — chemin de la CLI Bitwarden (détection automatique),
organisation Vaultwarden, délai d'effacement, entrée de menu contextuel, et un bouton *Synchroniser
le coffre* avec la date du dernier cache. Section **Secrets** dans le menu ☰ : réglages, et
synchronisation.

### Corrections

- **Le texte des Options redevient lisible en thème sombre.** « Langue », « Thème » et les libellés
  voisins s'affichaient en noir sur fond sombre
- **Relancer DockPad remonte la fenêtre existante** au lieu de ne rien faire. Le défaut ne se voyait
  pas tant que l'application avait une fenêtre — mais une instance démarrée par un clic sur un lien
  tourne en arrière-plan, sans fenêtre : double-cliquer l'exécutable ne produisait alors plus rien
- **Un fichier de secret tenu par un antivirus ne fait plus échouer l'injection.** Un antivirus, un
  indexeur ou un client de synchronisation tiennent brièvement un fichier fraîchement écrit ; DockPad
  retente pendant deux secondes au lieu d'abandonner

### Notes

- Le code interne se répartit entre `DockPad` et une bibliothèque `DockPad.Core` (langues, thème,
  journal, chemins, réglages), et le code qui parle au coffre passe derrière une frontière nommée
  (`ISecretSource`), en préparation d'une éventuelle seconde source. **Aucun changement visible** :
  vérifié par comparaison pixel des fenêtres
- Les symboles de débogage voyagent **dans** les assemblys au lieu de fichiers `.pdb` à côté, et les
  traces ne publient plus l'arborescence du poste de développement — `C:\dev\DockPad\Services\…` devient
  `./Services/…`
- La barre de recherche note dans le journal ce qui se passe quand on valide par `Entrée`. Sonde
  temporaire, posée pour identifier un défaut intermittent qui ne laissait aucune trace ; elle sera
  retirée une fois la cause connue

## [1.13.0] — 2026-08-29

### Nouveautés utilisateur

#### Une troisième langue : « 1337 »
- ☰ → Paramètres → **Langue** → `1337`. Du français aux glyphes substitués : *Raccourcis prédéfinis* devient *R4cc0urc15 pr3d3f1n15*
- Bascule immédiate comme les deux autres, et les nombres, heures et pluriels restent ceux du français — c'est du français, seulement écrit autrement
- **Elle révèle les oublis** : tout ce qui ne s'affiche pas en leet est soit une de vos données (le nom d'une tuile), soit une chaîne restée en dur dans le code

### Notes
- La langue « 1337 » n'est pas écrite à la main mais **engendrée** depuis le français, et se régénère d'une commande. Une chaîne ajoutée à l'application ne peut donc pas y être oubliée
- Les gardes de traduction — parité des clés, placeholders identiques, gabarits valides — s'appliquent aux trois langues

## [1.12.0] — 2026-08-27

### Nouveautés utilisateur

#### Thème clair et sombre
- DockPad a un **thème sombre**. Le choix se fait dans ☰ → Paramètres → **Thème** : `Automatique (Windows)`, `Clair` ou `Sombre`
- **Automatique suit Windows en direct** : basculer Windows en sombre change DockPad sur le champ, sans redémarrer. Un choix explicite, lui, ne bouge plus — c'est le tien
- La **barre de titre** des fenêtres devient sombre elle aussi ; Windows ne la peint pas tout seul
- Bascule immédiate, toutes fenêtres ouvertes comprises

#### Icône automatique des tuiles web
- À l'enregistrement d'une tuile **web sans icône**, DockPad va chercher celle du site — même geste que l'icône d'un `.exe` pour les autres types, qui existait déjà
- **Seul le domaine quitte ta machine.** Ni le chemin ni les paramètres de l'adresse ne sont envoyés : un identifiant de projet ou un numéro de client dans une URL interne reste chez toi
- Réglable dans ☰ → Paramètres → **Réseau**, coché par défaut. Décoché, aucune requête ne part
- Hors ligne, site injoignable, proxy d'entreprise : la tuile garde l'icône du navigateur, comme avant. Une icône manquante n'est pas une erreur et ne s'affiche pas comme telle

#### Les options rejoignent le dossier de configuration
- Langue, thème, raccourci clavier, modificateurs des tuiles et arguments Claude vivaient dans le registre Windows. Ils sont maintenant dans `%APPDATA%\DockPad\settings.json`, avec les autres configs — donc **inclus dans 💾 Sauvegarder la configuration**, et emportés par un profil portable (`DOCKPAD_PROFILE_DIR`), ce que le registre ne permettait pas
- **La reprise est automatique et ne perd rien** : au premier démarrage, tes réglages sont relus du registre et écrits dans le fichier. **Le registre n'est pas effacé** — revenir à une version antérieure les retrouve
- Le **démarrage avec Windows** y reste, et c'est la seule exception : cette clé est lue par Windows, pas par DockPad

### Corrections
- **Consommation Copilot décalée de deux heures.** Les horodatages de sa base sont en UTC sans le dire, et étaient lus comme de l'heure locale : sur un poste à UTC+2, les appels de fin de journée basculaient au lendemain. Le seul test qui le voyait ne pouvait échouer qu'entre minuit et 2 h du matin

### Notes
- **Les cases à cocher et les listes déroulantes changent d'aspect, aussi en thème clair.** Elles passent de l'habillage Windows au plat, qui est déjà celui de tout le reste de l'application — boutons, onglets, menus, tuiles — dont elles étaient les deux seules exceptions. C'était le prix pour qu'elles suivent le thème : leur habillage d'origine ignore les couleurs qu'on leur donne
- Le reste du thème clair est **inchangé au pixel près**, vérifié fenêtre par fenêtre

## [1.11.1] — 2026-08-25

### Corrections
- **Sauvegarder la configuration deux fois dans la même seconde** ne lève plus d'erreur. Les copies portaient un horodatage à la seconde et se refusaient à s'écraser : le second clic échouait **en plein milieu**, après avoir copié `shortcuts.json` et avant les autres — une sauvegarde partielle, annoncée comme une erreur. Les copies suivantes prennent maintenant un suffixe (`_2`, `_3`…)

### Performance
- **Le changement de page est nettement plus rapide**, surtout sur une page chargée en tuiles de dossier : mesuré sur une page pleine, `194,6 ms → 22,3 ms`. Le menu contextuel de chaque tuile de dossier lisait le registre Windows à chaque affichage de la grille — donc aussi à chaque changement de langue. Il n'est construit que sur la tuile dont on ouvre le menu. Une page de tuiles de commande passe de `38,0 ms` à `24,7 ms`

### Notes
- Cette version est surtout un **remaniement interne** de la fenêtre d'accès rapide : la logique en est sortie vers des services testés, ses actions sont devenues des commandes, et la grille est décrite en XAML au lieu d'être fabriquée en code. **Rien ne devait changer à l'écran** — les dix fenêtres de l'application ont été comparées au pixel avant et après pour le vérifier
- La suite de tests passe de 406 à **447 tests**, sur de la logique qui n'en avait aucune : lancement d'une tuile, correspondance touche → case de l'overlay, filtre de la recherche, dépôts depuis l'Explorateur, sauvegarde de configuration, et les quatorze actions du menu ☰

## [1.11.0] — 2026-08-24

### Nouveautés utilisateur

#### Français et anglais
- DockPad parle **français et anglais**. Le choix se fait dans ☰ → Paramètres → **Options**, tout en haut : `Automatique (Windows)`, `Français` ou `English`
- **Bascule immédiate**, sans redémarrer : les fenêtres ouvertes se retraduisent sous les yeux, y compris la grille derrière et son bandeau
- Par défaut, DockPad suit la **langue de Windows** et retombe sur l'anglais si elle n'est pas traduite
- **Les nombres et les heures suivent aussi** : `12,4k` et `11h54` en français, `12.4k` et `11:54` en anglais. Les milliards s'écrivent `2,7 Md` ou `2.7B` selon la langue
- **Les pluriels sont justes**, y compris là où les deux langues ne basculent pas au même endroit : « 0 règle » mais « 0 rules »
- **Les libellés des prédéfinis sont traduits.** Les entrées déjà posées dans le menu clic droit de Windows gardent l'ancien libellé jusqu'à ce que tu cliques sur *Installer / Mettre à jour* dans la fenêtre Prédéfinis — elles y apparaissent maintenant comme « Mise à jour disponible »

#### Verrou du déplacement des tuiles
- Un bouton dans la toolbar, à gauche de **─** : **🔒** verrouillé, **✓** bleu quand le déplacement est ouvert. Un clic manqué de quelques pixels ne déplace plus la tuile qu'on voulait lancer
- Le verrou **ne ferme qu'une porte** : le glissement d'une tuile vers une autre. Le clic simple lance l'action dans les deux états, et les gestes délibérés restent ouverts — dépôt d'un dossier depuis l'Explorateur, « ↗ Déplacer vers la page », réorganisation des pages
- **Ranger la fenêtre repose le verrou** : on ne peut pas oublier de le refermer

### Corrections
- **Quota IA indisponible : la place des jauges dit pourquoi.** Elles disparaissaient sans un mot dès que l'API de quota refusait de répondre, et la raison n'existait que dans le fichier de log. Un texte l'annonce désormais, avec la cause technique au survol et le délai avant la prochaine tentative
- Une lecture de quota **annulée** — masquer puis réafficher la fenêtre — ne consomme plus le créneau de cinq minutes : elle laissait sinon cinq minutes de jauges vides sans aucune trace
- Le journal signale **chaque changement** de cause d'indisponibilité, et le retour à la normale, au lieu d'une seule fois par session
- L'aperçu du raccourci clavier, la liste des touches et le badge de la fenêtre principale affichent tous les trois le même nom de touche

### Notes
- Les messages renvoyés au serveur MCP et ceux du journal restent en **français** : leurs lecteurs sont un modèle et le développeur, pas l'interface
- Les listes de **Prédéfinis** et du **gestionnaire de menu contextuel** ne se retraduisent pas à chaud ; sans conséquence en pratique, la fenêtre Options étant modale
- Les noms que tu as personnalisés — navigateurs, profils, fournisseurs — ne changent jamais de langue : ils t'appartiennent

### Interne
- 58 tests ajoutés (370 au total), dont **quatre gardes de cohérence** vérifiées par mutation : aucun texte littéral dans un XAML, aucun texte français d'interface en dur dans le C#, toute clé citée existe, aucune clé du magasin n'est orpheline
- Magasin RESX (anglais neutre + satellite français) derrière un service `Loc` sans dépendance WPF, ce qui garde services et ViewModels testables sans interface. La bascule à chaud tient à une notification d'indexeur
- `SmartFormat` (cœur seul) pour le pluriel CLDR et les conjonctions de listes
- `tools/DialogShot` capture n'importe quelle fenêtre dans une langue donnée, hors process DockPad

## [1.10.0] — 2026-08-21

### Nouveautés utilisateur

#### Bandeau Usage IA
- Un bandeau sous la grille affiche la **consommation de jetons** de tes assistants de code, lue dans leurs journaux locaux : session, jour, mois, nombre de requêtes, modèle courant
- **Quatre assistants détectés** : Claude Code, Codex, Gemini CLI et Copilot CLI. Un onglet par assistant, avec sa pastille de couleur ; un seul détecté, il n'y a pas d'onglet du tout
- **Deux jauges pour Claude Code** — fenêtre de session (5 h) et fenêtre hebdomadaire — avec le pourcentage consommé et l'heure de remise à zéro. La barre se vide à mesure que tu consommes, comme une jauge de carburant, et passe à l'orange puis au rouge sous le seuil d'alerte
- **Coût estimé** du mois pour Claude Code, dans la devise de la source (dollars, sans conversion). Les trois autres n'exposent aucun tarif public fiable : la colonne affiche un tiret plutôt qu'un montant inventé
- **La pastille à droite ouvre la page d'usage officielle** de l'assistant affiché
- Un **sablier** remplace la pastille pendant la lecture : parcourir les transcripts prend un instant, et les valeurs précédentes restent affichées
- Un assistant **installé mais non utilisé sur la période garde son onglet**, à zéro. Disparaître du bandeau veut dire « pas installé », et rien d'autre
- Une valeur inconnue s'affiche `—`, jamais `0` : une session à zéro veut dire « aucun bloc actif », pas « rien consommé ». Un quota indisponible masque la jauge entière au lieu d'annoncer 0 %

#### Fenêtre « Usage IA »
- ☰ → Paramètres → **📊 Usage IA** : afficher ou masquer le bandeau, seuil d'alerte, afficher le coût, assistant affiché à l'ouverture
- **↻ Redétecter** liste les assistants installés avec leur chemin de données ; chaque ligne se masque sans être perdue. Un assistant masqué n'est **pas interrogé du tout**
- Bandeau désactivé = **au repos** : aucun fichier lu, aucun appel réseau, et le bandeau ne laisse aucun espace vide sous la grille

### Corrections
- La fenêtre d'accès rapide prend désormais la hauteur de son contenu : plus de barre de défilement quand la pagination grandit

### Notes
- Le quota officiel de Claude Code est lu sur un endpoint non documenté, qui cassera un jour : toute panne — jeton absent, expiré, refus, réseau coupé — masque les jauges et conserve les compteurs de jetons, sans jamais afficher d'erreur
- Le jeton d'accès est lu depuis `%USERPROFILE%\.claude\.credentials.json`, gardé en mémoire, et n'est jamais journalisé, recopié dans une config, ni envoyé ailleurs que sur `api.anthropic.com`
- Codex : une session dérivée d'une autre (fork) peut être comptée deux fois, ses événements ne portant aucun identifiant permettant de dédupliquer entre fichiers

### Interne
- 207 tests ajoutés (312 au total) : formatage, tarifs, quota, fusion des fournisseurs, ViewModel, et les quatre lecteurs sur dossiers temporaires et base SQLite de fixture
- `IUsageProvider` porte la détection **et** la lecture : un assistant = un fichier, et `UsageProviderRegistry` est le seul point d'enregistrement. L'arrivée de Codex, Gemini et Copilot n'a touché ni le bandeau ni la fenêtre de réglages
- Déduplication des transcripts Claude sur `(message.id, requestId)` : mesuré 49 % de lignes en double sur 407 fichiers réels, sans quoi tous les totaux sont à peu près doublés
- Quota appelé au plus toutes les 5 minutes, dernière valeur conservée 15 : le bandeau se rafraîchissant chaque minute, il se faisait refuser par l'API (HTTP 429) pour des fenêtres qui durent 5 h et 7 jours
- Nouvelle config `%APPDATA%\DockPad\usage.json`, incluse dans 💾 Sauvegarder la configuration
- Nouvel outil `tools/UsageShot` : capture le bandeau et sa fenêtre de réglages sur des fournisseurs de démonstration — aucune donnée de consommation réelle dans la documentation
- Dépendance `Microsoft.Data.Sqlite` (base de Copilot CLI), alignée sur .NET 8 ; les binaires natifs des plateformes non Windows sont écartés de la publication

---



## [1.9.0] — 2026-08-13

### Nouveautés utilisateur

#### Profils de navigateurs dans la popup de choix
- La popup « Ouvrir avec… » propose désormais les **profils** des navigateurs Chromium (Chrome, Edge, Brave, Vivaldi…) : chaque profil est une ligne indentée sous son navigateur, avec son nom et son image de profil
- Détection par **↻ Redétecter** dans ☰ → Paramètres → 🌐 Navigateurs, en lisant les profils déclarés par le navigateur lui-même. Un navigateur qui n'a **qu'un seul** profil reste une ligne unique : son comportement par défaut suffit
- Le navigateur reste choisissable — il ouvre le dernier profil utilisé — et sert de titre à son groupe. Le masquer en gardant ses profils le réduit à un simple titre
- Chaque profil se masque, se renomme et se réordonne ; ↑/↓ déplacent un navigateur avec tous ses profils, ou un profil au sein de son groupe
- Une **règle de domaine peut viser un profil** : « Toujours pour ce domaine » retient exactement la ligne choisie, et l'onglet Règles libelle les profils `Chrome › Boulot`
- Un profil renommé dans DockPad garde son nom aux redétections suivantes ; renommé dans le navigateur, le nouveau nom remonte
- Un profil supprimé côté navigateur n'est jamais retiré automatiquement (ses règles de domaine seraient perdues) — la suppression reste manuelle
- Firefox n'est pas concerné : seuls les navigateurs Chromium

#### Profil DockPad déplaçable
- La variable d'environnement `DOCKPAD_PROFILE_DIR` choisit le dossier des données (raccourcis, pages, navigateurs, icônes, logs) à la place de `%APPDATA%\DockPad` — profil portable sur clé USB, ou plusieurs configurations de test côte à côte

### Interne
- 62 tests ajoutés (105 au total) : détection et fusion des profils, mise en page des groupes, construction de la ligne de commande de lancement, résolution du dossier de profil
- `dockpad_browser_list` expose `parentId` et `profileDirectory` ; `order` d'un profil se compte parmi les profils de son navigateur
- Nouvel outil `tools/BrowserShot` : capture la popup et la fenêtre Navigateurs pour la documentation, sur un profil de fixture — les captures ne contiennent aucune donnée personnelle et sont reproductibles

---

## [1.8.1] — 2026-08-07

### Corrections

#### Fenêtres de config uniformisées
- **Serveur MCP** : le bas de l'onglet Options était coupé (hauteur fixe trop petite) — hauteur revue, contenu scrollable, et footer ajouté (version + Fermer)
- **Navigateurs** : la fenêtre (760 px) pouvait déborder d'un écran 768p — hauteur désormais plafonnée à la zone de travail
- **Options** : la fenêtre s'ouvrait à une taille arbitraire (aucune taille définie) — elle s'ajuste maintenant à son contenu
- Les quatre fenêtres de config (Options, Navigateurs, Serveur MCP, Prédéfinis) partagent le même pied de page : version de l'application à gauche, boutons à droite

---

## [1.8.0] — 2026-08-07

### Nouveautés utilisateur

#### Serveur MCP — Claude peut gérer DockPad
- DockPad expose un serveur MCP : Claude Code et Claude Desktop peuvent lire la grille, ajouter des raccourcis (unitairement ou en lot), créer/réorganiser des pages et gérer les navigateurs et règles de domaine — la grille se rafraîchit en direct
- **13 outils** `dockpad_<domaine>_<action>` (grid_get, shortcut_add/update/move/delete, page_add/update/delete, browser_list/update, rule_list/add/delete), positions 0-based, erreurs explicites (case occupée → occupant + cases libres)
- Nouvelle fenêtre **☰ → Paramètres → 🔌 Serveur MCP** : activation, autorisation de suppression (désactivée par défaut — Claude peut construire, pas détruire), commandes d'enregistrement prêtes à copier (portée projet ou `-s user`, commande de mise à jour du chemin), et **onglet Journal** listant chaque action MCP (✅ exécutée / 🚫 refusée / ❌ erreur)
- Configuration dans `%APPDATA%\DockPad\mcp.json`, incluse dans 💾 Sauvegarder la configuration ; chaque action est aussi tracée dans les logs
- Enregistrement : `claude mcp add dockpad -- "C:\DockPad\DockPad.exe" --mcp` (DockPad doit être lancé pour que les outils répondent)

#### Corrections
- La duplication d'une tuile `SwitchToProcess` perdait le mode de recherche (`SearchMode`) : une tuile « fenêtre par titre » dupliquée redevenait silencieusement « par nom de processus »

### Interne
- La logique des actions (tuiles, pages, navigateurs, règles) est extraite dans des services partagés UI ↔ MCP, sérialisés par un verrou global (plus d'écrasement possible entre l'app et Claude)
- Nouveau projet de tests `DockPad.Tests` (xUnit, 48 tests) ; `IconCacheService` renommé `IconStoreService` (le dossier `icons\` est un store de référence, pas un cache)

---

## [1.7.0] — 2026-08-06

### Nouveautés utilisateur

#### Journal des erreurs
- Toutes les erreurs sont désormais tracées dans `%APPDATA%\DockPad\logs\dockpad-AAAAMMJJ.log` (un fichier par jour, 14 jours conservés) : exceptions inattendues, erreurs affichées à l'écran (stack trace complète dans le log), et erreurs silencieuses jusqu'ici invisibles (config JSON corrompue, icône illisible, pipe interrompu…)
- Remplace l'ancien `%APPDATA%\DockPad\error.log` (qui n'est plus alimenté)

---

## [1.6.2] — 2026-08-05

### Nouveautés utilisateur

#### Règles de domaine sensibles au port
- Nouvelle capacité : les règles de domaine peuvent maintenant inclure un port (ex : `localhost:44351` et `localhost:44307` sont traités comme distincts) ; la case « Toujours pour ce domaine » inclut le port s'il est non-défaut
- Changement de comportement : une règle sans port ne matche plus une URL à port explicite non-défaut (ex : la règle `github.com` ne matche plus `github.com:8080`)

---

## [1.6.1] — 2026-08-04

### Nouveautés utilisateur

#### Ouverture automatique dans le sélecteur de navigateur
- Nouveau réglage **« Ouverture automatique »** (🌐 Navigateurs, 0 = désactivé, défaut 2 s) : si aucun choix n'est fait au bout de N secondes, l'URL s'ouvre avec le navigateur n°1
- Décompte affiché sur le badge du navigateur n°1 (bleu, « Ns ») + ligne « Ouverture automatique dans N s »
- Toute interaction avec la popup (touche, clic, molette) annule le décompte

#### Corrections
- **Crash à la fermeture de la popup** (Échap/perte de focus) : le handler `Deactivated` rappelait `Close()` pendant la fermeture → exception non gérée, l'application quittait entièrement (plus de raccourci global). Corrigé + filet de sécurité global (`DispatcherUnhandledException`, log dans `%APPDATA%\DockPad\error.log`)
- Boutons ▲ ▼ 🗑 ➕ et « … » du dialog Navigateurs illisibles (réduits à 2 px par le padding hérité)
- Badges de touche de la popup alignés sur le style de l'overlay clavier de la grille
- Icône de Chrome Canary : l'index de la valeur registre `DefaultIcon` (`chrome.exe,4`) est désormais respecté → icône jaune

---

## [1.6.0] — 2026-08-04

### Nouveautés utilisateur

#### Sélecteur de navigateur
- DockPad peut être défini comme navigateur par défaut ; au clic sur une URL, une popup propose le choix du navigateur (Chrome, Canary, Edge…)
- Popup : URL sélectionnable + bouton copier, touches 1-9 / flèches / Échap, case « Toujours pour ce domaine » (ouverture directe ensuite, sous-domaines inclus)
- Configuration ☰ → Paramètres → 🌐 Navigateurs : auto-détection, édition (arguments, profils, navigation privée), masquage, réordonnancement, règles de domaine, enregistrement Windows (per-user, sans admin)
- `browsers.json` inclus dans la sauvegarde de configuration

---

## [1.5.8] — 2026-07-20

### Nouveautés utilisateur

#### Modificateurs des raccourcis de tuiles configurables
- Nouvelle section **« Raccourcis des tuiles »** dans Options : choix du modificateur de chaque moitié de la grille (ex : **Alt + touche** à gauche, **Shift + touche** à droite)
- Choix possibles : Auto (selon le raccourci global, comportement historique), Ctrl, Alt, Shift
- Les deux moitiés doivent utiliser des modificateurs différents ; si une seule est configurée, le mode Auto s'applique

---

## [1.5.7] — 2026-07-20

### Nouveautés utilisateur

#### Overlay clavier — ligne du bas complète
- Les 2 cases restantes de la ligne du bas sont désormais accessibles : **Ctrl + ↑ / ↓** (côté gauche) et **Shift + ↑ / ↓** (côté droit), en plus du **0** existant
- L'overlay affiche les badges `0`, `↑`, `↓` sur la ligne du bas — les 12 tuiles de chaque moitié sont maintenant toutes exécutables au clavier

#### Navigation de page au clavier
- **→** seule : page suivante ; **←** seule : page précédente (sans bouclage aux extrémités)

#### Pavé numérique
- Les raccourcis chiffres fonctionnent désormais aussi avec le **pavé numérique**, y compris avec Shift (qui annule temporairement NumLock sous Windows) ou NumLock éteint
- Les vraies touches fléchées restent distinctes des flèches du pavé numérique

---

## [1.5.6] — 2026-07-20

### Corrections

#### Prédéfini « Ouvrir dans GitHub Desktop »
- La commande référence désormais `%LocalAppData%\GitHubDesktop\GitHubDesktop.exe` (écrit en `REG_EXPAND_SZ`, résolu au clic) au lieu d'un chemin absolu figé : l'entrée fonctionne pour chaque compte Windows, y compris quand l'installation est faite depuis un compte admin élevé différent
- Le prédéfini n'est **proposé que si GitHub Desktop est installé** (version ≥ 3.4.14, requise pour `--cli-open`) — plus de commande morte `GitHubDesktop.exe` écrite dans le registre quand l'application est absente
- Le suffixe `\.` dans `--cli-open="%V\."` corrige l'ouverture depuis la **racine d'un lecteur** (ex : `D:\`), dont le backslash final cassait l'argument transmis
- Le statut du prédéfini converge désormais (plus de « Mise à jour disponible » permanent) : la comparaison lit le registre sans expansion des variables d'environnement

---

## [1.5.5] — 2026-06-22

### Nouveautés utilisateur

#### Nouveau prédéfini « Ouvrir dans GitHub Desktop »
- Nouvelle entrée de menu contextuel sur le fond de dossier : ajoute **et** ouvre le dépôt dans GitHub Desktop
- Utilise le flag interne `GitHubDesktop.exe --cli-open="%V"` — la même commande que le shim `github` (`bin\github.bat` → `cli.js`) finit par exécuter, mais appelée directement
- Aucune **fenêtre console** ne reste ouverte au premier lancement (pas de passage par la chaîne `cmd`/`.bat` du shim, qui bloquait pendant le démarrage à froid)

---

## [1.5.4] — 2026-04-04

### Nouveautés utilisateur

#### Basculer vers un processus — recherche par titre de fenêtre
- Nouveau mode de recherche dans le type de tuile **"Basculer vers un processus"** : **Par titre de fenêtre**
- Permet de cibler des applications dont le nom de processus est difficile à connaître (ex : Calculatrice Windows, apps UWP)
- Exemple : saisir `Calculatrice` pour retrouver et mettre au premier plan la Calculatrice Windows
- La recherche est insensible à la casse et cherche le texte saisi dans le titre de la fenêtre (correspondance partielle)
- Si aucune fenêtre correspondante n'est trouvée, l'exécutable est lancé normalement
- Le champ **Paramètres** reste disponible dans les deux modes (utilisé au lancement si la fenêtre/processus est absent)

---

## [1.5.3] — 2026-03-30

### Nouveautés utilisateur

#### Version affichée dans la fenêtre principale
- Le numéro de version (ex: `v1.5.3`) est affiché en bas à gauche de la fenêtre des raccourcis rapides
- Police `Consolas`, même style que le badge du raccourci clavier

---

## [1.5.2] — 2026-03-29

### Nouveautés utilisateur

#### Drag & drop depuis l'Explorateur Windows
- Glisser-déposer un **dossier** depuis l'Explorateur sur une tuile → crée automatiquement un raccourci "Ouvrir un dossier"
  - Icône dossier par défaut incluse avec le programme (jaune, style Windows)
  - Si la case est vide : raccourci créé immédiatement
  - Si la case est occupée : dialog pré-rempli pour confirmer ou modifier
- Glisser-déposer un **fichier .url** (raccourci Internet) → crée un raccourci "Ouvrir dans le navigateur"
  - L'URL et le titre sont extraits automatiquement du fichier
  - L'icône du navigateur par défaut est détectée et utilisée automatiquement

---

## [1.5.1] — 2026-03-26

### Nouveautés utilisateur

#### Arguments Claude Code configurables
- Champ texte libre dans **Options** (section "Claude Code") pour passer des arguments supplémentaires à Claude Code
- Exemple : `--enable-auto-mode`
- Les arguments sont appliqués au prédéfini "Ouvrir un terminal Claude" (Windows Terminal et PowerShell)
- Stocké dans `HKCU\Software\DockPad\Settings\ClaudeArgs`

---

## [1.5.0] — 2026-03-20

### Nouveautés utilisateur

#### Nouveau type de tuile : Basculer vers un processus
- Si un processus avec les mêmes paramètres est déjà en cours d'exécution, sa fenêtre est mise au premier plan (restaurée si réduite)
- Sinon, le programme est lancé
- Configuration : nom du processus (ex: `devenv.exe`), chemin de l'exécutable, paramètres optionnels
- Le nom du processus est auto-rempli depuis le chemin de l'exécutable
- Bande colorée rouge pastel

#### Icône automatique depuis l'exécutable
- À la création ou modification d'un raccourci, si aucune icône n'est spécifiée, l'icône est extraite automatiquement depuis l'exécutable associé
- Fonctionne pour les types : `RunCommand`, `SwitchToProcess`, `OpenTerminal`

---

## [1.4.0] — 2026-03-20

### Nouveautés utilisateur

#### Barre de recherche globale
- Champ de recherche dans la toolbar : filtre les raccourcis par nom sur toutes les pages
- Résultats dans un popup avec icône, nom et type coloré
- Navigation clavier : **↓** pour entrer dans la liste, **Entrée** pour exécuter, **Échap** pour fermer
- **Retour arrière** depuis la liste remet le focus sur le champ de saisie

#### Raccourcis clavier par chiffre (overlay)
- Depuis la fenêtre principale : appuyer sur **Ctrl** seul affiche un overlay numéroté sur les 3×3 tuiles gauches, **Shift** seul sur les 3×3 tuiles droites
- Maintenir **Ctrl + 1-9** ou **Shift + 1-9** exécute directement la tuile correspondante
- L'overlay se masque à la désactivation de la fenêtre ou à la frappe Escape
- Les modificateurs trigger s'adaptent automatiquement au raccourci global configuré

#### Cache d'icônes (profil portable)
- Les icônes sont automatiquement copiées dans `%APPDATA%\DockPad\icons\` lors de la sauvegarde d'un raccourci ou d'une icône de page
- Les icônes `.exe`/`.dll` sont extraites et sauvegardées en `.png`
- Déduplication par hash SHA1 : pas de doublon dans le cache
- Si le fichier source d'icône n'existe plus, le cache profil est utilisé en fallback
- Bouton **↻ Actualiser** : synchronise le cache profil pour toutes les entrées existantes

---

## [1.3.0] — 2026-03-20

### Nouveautés utilisateur

#### Toolbar
- Ajout d'un bouton *─* pour réduire la fenêtre
- Le bouton *✕* masque désormais la fenêtre dans la barre système (au lieu de quitter)

#### Raccourci clavier
- Le raccourci clavier configuré est affiché en permanence en bas à droite de la fenêtre

#### Menu ☰
- Le menu est organisé en trois sections :
  - *Menu contextuel* : Gestion, Raccourcis prédéfinis
  - *Paramètres* : Options
  - *Configuration* : Actualiser, Modifier, Sauvegarder, Voir le dossier
  - Quitter l'application

#### Menu configuration
- Nouvelle action *Voir le dossier* ouvre directement %APPDATA%\DockPad\ dans l'Explorateur
- Nouvelle action *Sauvegarder*

#### Paramètres
- La version de l'application est affichée dans le footer du dialog Paramètres
- 

---

---

# Changelog technique (Architecture)

## [1.5.8]

- `Services/SettingsService.cs` — `LoadTriggerMods`/`SaveTriggerMods` (`TriggerFirst`/`TriggerSecond`, `""` = auto)
- `Views/QuickAccessWindow.xaml.cs` — `UpdateTriggerMods` : config explicite prioritaire (`ParseTriggerMod`), sinon auto selon le hotkey global
- `Dialogs/SettingsDialog.xaml/.cs` — section « Raccourcis des tuiles » : deux ComboBox (Auto/Ctrl/Alt/Shift), validation `ValidateTriggers` (différents, paire complète sinon auto)

## [1.5.7]

- `Views/QuickAccessWindow.xaml.cs` — `GetHintDigit` → `GetHintKey` (0-9, ↑=10, ↓=11) avec remap des touches de navigation non-étendues du pavé numérique ; flag étendu (bit 24 du lParam) lu sur le message en cours via `ComponentDispatcher.CurrentKeyboardMessage` ; `HintKeyToCell` étendu (row 3 : 0/↑/↓) ; `ShowHintOverlay` badge la ligne du bas complète ; `GoToAdjacentPage` (←/→ seules) ; touche effective via `SystemKey` (trigger Alt / fenêtre sans focus clavier)

## [1.5.6]

- `Services/PresetService.cs` — `GetPresets()` filtre les prédéfinis `null` (non disponibles) ; `BuildGitHubDesktop()` retourne `null` si l'exe est absent ou < 3.4.14 (`FileVersionInfo`), commande/icône en `%LocalAppData%` littéral ; nouveau helper `BuildFolderPreset` factorise `BuildVSCode`/`BuildSSMS`
- `Services/RegistryService.cs` — `Save` écrit commande/icône en `REG_EXPAND_SZ` quand la valeur contient `%Var%` (`GetValueKind`) ; `GetValues` lit avec `RegistryValueOptions.DoNotExpandEnvironmentNames` pour que la comparaison des prédéfinis porte sur les valeurs brutes (`LoadForTarget` reste expansé : affichage + exécution)

## [1.5.0]

- `Models/ProcessSwitchConfig.cs` — nouveau modèle : `ProcessName`, `Executable`, `Parameters`
- `Models/ShortcutEntry.cs` — ajout `SwitchToProcess` dans l'enum + champ `ProcessSwitch`
- `Services/ProcessSwitchService.cs` — `SwitchOrLaunch` : recherche via WMI (`Win32_Process.CommandLine`), `SetForegroundWindow` + `ShowWindow(SW_RESTORE)` si minimisé, sinon lance l'exe
- `Dialogs/ShortcutDialog.xaml` — nouveau `ComboBoxItem` + `PanelProcessSwitch` (exe, processName, paramètres)
- `Dialogs/ShortcutDialog.xaml.cs` — gestion du panel, auto-fill `ProcessName` depuis l'exe, `TryAutoFillIcon` (icône auto depuis l'exe si aucune icône spécifiée), `ParseExe`
- `Views/QuickAccessWindow.xaml.cs` — bande rouge pastel `BandSwitchToProcess`, label "Processus", exécution via `ProcessSwitchService`, copie `ProcessSwitch` dans `EditTile` et `DuplicateTile`
- `DockPad.csproj` — ajout `System.Management 8.0.0`

## [1.4.0]

- `Services/IconCacheService.cs` — nouveau service : `CopyToProfile` (copie avec dédup SHA1), `ResolveProfilePath`, `SyncAll`, `SyncAllPages` ; extraction .exe/.dll → .png via `System.Drawing`
- `Models/ShortcutEntry.cs` — ajout `IconProfilePath` (`[JsonIgnore(WhenWritingNull)]`)
- `Models/PageConfig.cs` — ajout `IconProfilePath` + `using System.Text.Json.Serialization`
- `Dialogs/ShortcutDialog.xaml.cs` — copie `IconProfilePath` depuis `existing` ; affichage du chemin profil si IconPath manquant ; `GetIconInitialDir` ; sauvegarde via `IconCacheService.CopyToProfile`
- `Views/QuickAccessWindow.xaml.cs` — overlay hints (`ShowHintOverlay`, `HideHintOverlay`, `_hintElements`, `_hintIsCtrl`) ; `UpdateTriggerMods` (adapte Ctrl/Shift selon hotkey) ; `OnPreviewKeyDown/Up` pour exécution par chiffre ; chargement icônes via `IconCacheService.ResolveProfilePath` partout ; `Refresh_Click` avec `SyncAll`/`SyncAllPages` ; `ClearPageIcon` remplace `SetPageIcon("")`

## [1.3.0]

- `App.xaml` — styles globaux `ContextMenu`, `MenuItem`, `Separator` : fond blanc, `CornerRadius=6`, `DropShadowEffect`, hover `#EEF6FC`, en-têtes de groupe grisés
- `QuickAccessWindow.xaml` — toolbar simplifiée : boutons `─` (réduire) et `⬇` (masquer systray) ; barre de pagination convertie en `Grid` pour le badge hotkey ; menu ☰ inline avec trois sections
- `QuickAccessWindow.xaml.cs` — ajout de `Minimize_Click`, `HideToSystray_Click`, `UpdateHotkeyDisplay()`, `BackupConfig_Click`, `OpenConfigFolder_Click`, `OpenContextMenuManager_Click`, `Menu_Click` ; appel de `UpdateHotkeyDisplay()` au chargement et après sauvegarde des paramètres
- Sauvegarde : copie horodatée (`yyyyMMdd_HHmmss`) de `shortcuts.json` et `pages.json` dans `%APPDATA%\DockPad\.backup\`
- `SettingsDialog.xaml` — footer converti en `Grid` avec `TextBlock` version à gauche et boutons à droite
- `SettingsDialog.xaml.cs` — version lue via `Assembly.GetExecutingAssembly().GetName().Version`
- `ContextMenuManagerWindow.xaml` — `Icon="app.ico"` → `Icon="pack://application:,,,/app.ico"` (fix résolution depuis sous-dossier `Views/`)
- `DockPad.csproj` — `<Version>1.3.0</Version>` ; target MSBuild `ZipAfterPublish` : crée `release\DockPad-{version}.zip` puis supprime `publish\` via `<RemoveDir>`
- `Properties/PublishProfiles/FolderProfile.pubxml` — profil publish framework-dependent, `PublishDir` à la racine dans `publish\`
