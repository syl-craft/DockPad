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
