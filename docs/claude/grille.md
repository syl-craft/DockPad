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
