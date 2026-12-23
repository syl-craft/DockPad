# Captures — création et découverte de DockPad

Références : `Main.dc.html`, `Grille.dc.html` et brief validés du dossier
`DockPad-sdad/creation-et-onboarding`. Captures hors écran avec DialogShot et UsageShot ;
aucun lancement de DockPad. Chaque outil utilise son propre profil temporaire.

| État | Clair | Sombre |
|---|---|---|
| Création vide | [tile-new-light.png](tile-new-light.png) | [tile-new-dark.png](tile-new-dark.png) |
| Dossier valide | [tile-folder-light.png](tile-folder-light.png) | [tile-folder-dark.png](tile-folder-dark.png) |
| Erreur | [tile-error-light.png](tile-error-light.png) | [tile-error-dark.png](tile-error-dark.png) |
| Site, Personnaliser ouvert | [tile-url-light.png](tile-url-light.png) | [tile-url-dark.png](tile-url-dark.png) |
| Terminal | [tile-terminal-light.png](tile-terminal-light.png) | [tile-terminal-dark.png](tile-terminal-dark.png) |
| Basculer | [tile-switch-light.png](tile-switch-light.png) | [tile-switch-dark.png](tile-switch-dark.png) |
| Raccourcis | [grid-shortcuts-light.png](grid-shortcuts-light.png) | [grid-shortcuts-dark.png](grid-shortcuts-dark.png) |
| Favoris | [grid-favorites-light.png](grid-favorites-light.png) | [grid-favorites-dark.png](grid-favorites-dark.png) |
| Découvrir ouvert | [discovery-open-light.png](discovery-open-light.png) | [discovery-open-dark.png](discovery-open-dark.png) |
| Pastille de progression | [discovery-pill-light.png](discovery-pill-light.png) | [discovery-pill-dark.png](discovery-pill-dark.png) |

Cellule libre : [survol](grid-cell-hover.png), [dépôt](grid-cell-drop.png).
Les deux fichiers `grid-shortcuts.png` et `grid-favorites.png` reprennent le thème clair.

Comparaison visuelle effectuée : pictogrammes vectoriels des cinq types, pastilles circulaires,
puce de type bordée, erreurs en ligne, repli Personnaliser, bascule avec étoile dorée, indicateur de
dépôt, étapes cochées en vert et anneau de progression. Contraste sombre de la bascule et alignement
du bandeau Usage IA corrigés après comparaison.

Écarts conservés : barre de titre native Windows (absente du rendu de contenu hors écran), hauteur
adaptée au contenu (319–425 px repliée, 526 px pour le site personnalisé) au lieu du cadre HTML de
680 px ; dimensions de tuiles existantes conservées. La fenêtre avec panneau mesure 1040 px, comme la maquette. La liste défile lorsque les étapes IA sont présentes pour rester
utilisable sur un petit écran. L’édition et les réglages avancés gardent leur fenêtre existante.
Les captures de site utilisent le pictogramme de repli sans réseau ; l’application résout le favicon
automatiquement si le réglage existant l’autorise. Le nom proposé est le domaine ; aucun téléchargement
du titre de la page n’est ajouté au mécanisme existant, qui ne transmet que le domaine pour l’icône.

Validation : `dotnet test DockPad.Tests -m:4` : 2212 réussis ;
`dotnet test DockPad.Tests.Wpf -m:4` : 140 réussis. Builds DialogShot et UsageShot avec `-m:4`.
