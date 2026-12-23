# Vidéos de démonstration de DockPad

Clips HTML déterministes rendus par le skill commun `videos-demo` (Chromium headless + ffmpeg : MP4 1920 × 1080
à 60 i/s, GIF pour le README). `render.mjs`, `verify.mjs`, `motion-lib.mjs`, `shared/engine.js`, `shared/kit.js` et
`shared/kit.css` sont des copies du moteur du skill : les mettre à jour avec son `Update-VideoDemo.ps1`, jamais
les modifier ici. Réglages du projet (sortie, port, accent, dossiers servis, seuils de lisibilité) :
`motion.config.json`.

```
npm install
npx playwright install chromium
node render.mjs --serve                      aperçu interactif
node render.mjs --clip <clip> --stills 1,3   images clés dans out/stills
node render.mjs --check-text                 taille des textes dans le GIF
node render.mjs                              tous les clips, clair et sombre
node verify.mjs                              format, poids, planches dans out/qa
```

Les icônes d'applications servies sous `/icons/` viennent de `DOCKPAD_DEMO_ICONS`, `C:\dev\Dock-icons` ou
`%TEMP%\dockpad-motion-icons`. Ce dernier dossier se remplit avec `powershell.exe -File extract-icons.ps1`
(Windows PowerShell 5.1 : le script utilise System.Drawing). Sans elles, le rendu signale « fichier absent ».
`15-stream-dock` existe en sombre seulement, en anglais et en français.
