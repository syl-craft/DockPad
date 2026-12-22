# Grille d’accès rapide

## Recherche

Le champ de la toolbar filtre les noms des raccourcis du mode courant, sur toutes ses pages,
y compris les enfants des groupes. `ShortcutSearch.Filter` renvoie les résultats par nom ;
le filtrage et le remplacement de la liste sont synchrones, sans debounce.

- Chaque recalcul sélectionne le premier résultat, ou retire la sélection si la liste est vide.
- **Entrée** lance la sélection, avec repli sur le premier résultat si la sélection manque.
  Le traitement appartient à `QuickAccessWindow.OnPreviewKeyDown` et reste valable si la popup
  est fermée ou si le focus est passé sur un autre contrôle. La répétition automatique est ignorée.
- **↓** depuis le champ entre dans les résultats. **↑** depuis le premier résultat revient au champ.
- **Échap** depuis les résultats ferme la popup et sélectionne le texte ; depuis le champ, vide la recherche.
  **Retour arrière** depuis les résultats retire un caractère et rend le focus au champ.
- Un clic simple sur un résultat lance l’action ; un double-clic fonctionne dès son premier relâchement.
  Le clic est résolu depuis la ligne réellement touchée, jamais depuis une ancienne sélection.
  Le fond de liste et sa barre de défilement ne lancent rien.
- Un clic dans les résultats laisse la popup ouverte jusqu’à la prise en charge du lancement.
  Un clic ailleurs dans la fenêtre la ferme sans effacer le texte. Une recherche acceptée est vidée
  après capture de l’entrée à lancer.

## Lancement et retour visuel

La recherche, les tuiles, les enfants des groupes, l’overlay clavier et le Stream Dock passent
par le même état `ShortcutLaunchState` de la fenêtre. Une seule demande est acceptée à la fois.
Une demande reçue pendant un lancement est ignorée, sans être mise en attente.

Un bandeau discret en haut de la grille affiche immédiatement **« Lancement de {nom}… »**.
L’interface rend ce message avant de confier le shell et WMI à un thread de travail. Le message
disparaît à la fin de la demande, après au moins 200 ms pour rester perceptible sur un lancement rapide.
Il signifie que DockPad transmet la demande ; il ne garantit pas que l’application cible ait déjà
créé sa fenêtre ou fini de démarrer.

Un échec affiche **« Impossible de lancer {nom} : {raison} »** dans la couleur d’erreur et reste
visible jusqu’au lancement suivant ; l’infobulle contient le détail complet si le texte est tronqué.
Si DockPad est masqué ou réduit, un dialogue sans propriétaire affiche l’erreur.
Le masquage de la fenêtre n’annule pas une demande déjà acceptée.

Les textes passent par `Loc` et les trois RESX ; les brosses utilisent les ressources dynamiques
existantes de `DockPad.Core/Themes/Light.xaml` et `Dark.xaml` (`AccentSoft`, `AccentText`,
`DangerSurface`, `Danger`). Les liaisons de traduction ne sont pas remplacées par une valeur locale,
conformément au principe employé par `ButtonFlash`.

`LogService` trace le début, la fin et la durée de la demande, ou son exception. Les traces de
début et de fin ne contiennent ni commande ni URL : elles identifient le raccourci par son nom et son type.

## Overlay clavier

Hors recherche, les deux modificateurs configurés affichent les indications des moitiés gauche
et droite de la grille. Modificateur + touche lance la case correspondante ; les flèches seules
changent de page. La recherche non vide prend la priorité sur ces raccourcis. Le déplacement
d’une tuile garde la priorité pour son annulation et sa navigation, et suspend les lancements par numéro.

## Types de tuiles

| Type | Action |
| --- | --- |
| `RunCommand` | Lance l’exécutable ou la commande shell. |
| `OpenFolder` | Ouvre le dossier dans l’Explorateur. |
| `OpenUrl` | Confie l’URL au navigateur par défaut. |
| `OpenTerminal` | Ouvre le terminal choisi dans les Options, dans le dossier de la tuile. |
| `SwitchToProcess` | Active une fenêtre correspondante, sinon lance l’exécutable configuré. |

En mode processus, `SwitchToProcess` ignore les processus sans fenêtre principale avant WMI,
puis compare les paramètres sans tenir compte de la casse. Une fenêtre correspondante arrête
la recherche ; sans fenêtre correspondante, le lancement reste possible. Le mode titre énumère
les fenêtres visibles. Une configuration de bascule absente remonte comme erreur. Un refus de
`SetForegroundWindow` n'est **qu'un avertissement journalisé** : Windows le renvoie chaque fois que
DockPad n'a pas le premier plan, donc à chaque touche du Stream Dock, et la fenêtre visée clignote
alors dans la barre des tâches. En faire une erreur ouvrirait un dialogue à chaque appui.
