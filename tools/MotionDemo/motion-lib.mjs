// Copie du moteur du skill videos-demo : ne pas modifier ici, mettre à jour avec Update-VideoDemo.ps1.
// Réglages et règles communs à render.mjs et verify.mjs, lus dans motion.config.json.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

export const here = path.dirname(fileURLToPath(import.meta.url));
export const FPS = 60;
export const WIDTH = 1920;
export const HEIGHT = 1080;

const defaults = {
  name: 'Projet',
  port: 4173,
  accent: '#4C9AFF',
  themes: ['light', 'dark'],
  langs: [],
  output: { env: null, dir: '../../../media/videos' },
  staticDirs: {},
  allowNetwork: false,
  gif: { width: 960, fps: 20, maxMB: 5, colors: [192, 128, 96], long: null },
  samples: {},
  clips: {},
  // Taille minimale d'un texte visible, mesurée dans le GIF : textes à lire (kit, data-read) et décor d'interface.
  // minGifPx à null désactive le contrôle.
  // read : sélecteurs CSS des textes à lire propres au projet (ses légendes, par exemple).
  text: { minGifPx: 11, ambientMinGifPx: 5, read: [] },
};

export function loadConfig() {
  const file = path.join(here, 'motion.config.json');
  const own = fs.existsSync(file) ? JSON.parse(fs.readFileSync(file, 'utf8')) : {};
  const config = { ...defaults, ...own, output: { ...defaults.output, ...own.output }, gif: { ...defaults.gif, ...own.gif }, text: { ...defaults.text, ...own.text } };
  const fromEnv = config.output.env && process.env[config.output.env];
  config.outputDir = path.resolve(here, fromEnv || config.output.dir);
  return config;
}

/** Remplace %VAR% par la variable d'environnement ; null si une variable manque. */
export function expand(value) {
  let missing = false;
  const text = value.replace(/%([^%]+)%/g, (_, name) => process.env[name] ?? (missing = true, ''));
  return missing ? null : path.resolve(here, text);
}

export function clipNames() {
  return fs.readdirSync(path.join(here, 'clips')).filter(f => f.endsWith('.html')).map(f => f.slice(0, -5)).sort();
}

/**
 * Variantes à produire pour un clip : thèmes, puis langues si le projet ou le clip en déclare.
 * `clips.<nom>.themes` et `clips.<nom>.langs` remplacent les réglages généraux pour ce clip ; une option de la
 * ligne de commande restreint encore la liste.
 */
export function variants(config, clip, themes, langs) {
  const own = config.clips?.[clip] ?? {};
  const allThemes = own.themes ?? config.themes;
  const allLangs = own.langs ?? config.langs;
  const list = [];
  for (const theme of allThemes.filter(t => !themes || themes.includes(t)))
    for (const lang of (allLangs.length ? allLangs.filter(l => !langs || langs.includes(l)) : [null]))
      list.push({ theme, lang });
  return list;
}

export const fileName = (clip, { theme, lang }) => lang ? `${clip}-${theme}-${lang}` : `${clip}-${theme}`;

/** Format du GIF d'un clip : un clip long passe au format réduit seulement si le projet le prévoit. */
export function gifPlan(config, duration) {
  const long = config.gif.long;
  if (long && duration > long.afterSeconds) return { width: long.width, fps: long.fps };
  return { width: config.gif.width, fps: config.gif.fps };
}
