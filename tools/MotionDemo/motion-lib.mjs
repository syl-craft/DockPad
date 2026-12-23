// Copie du moteur du skill videos-demo : ne pas modifier ici, mettre à jour avec Update-VideoDemo.ps1.
// Réglages et règles communs à render.mjs et verify.mjs, lus dans motion.config.json.
import fs from 'node:fs';
import http from 'node:http';
import path from 'node:path';
import { once } from 'node:events';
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

/**
 * Réglages du projet. Sortie, par priorité : out (option --out), variable output.env, output.dir. Les deux premiers
 * se lisent depuis le dossier courant, output.dir depuis le dossier de l'outil.
 */
export function loadConfig(out = null) {
  const file = path.join(here, 'motion.config.json');
  const own = fs.existsSync(file) ? JSON.parse(fs.readFileSync(file, 'utf8')) : {};
  const config = { ...defaults, ...own, output: { ...defaults.output, ...own.output }, gif: { ...defaults.gif, ...own.gif }, text: { ...defaults.text, ...own.text } };
  const fromEnv = config.output.env && process.env[config.output.env];
  config.outputDir = out || fromEnv ? path.resolve(process.cwd(), out || fromEnv) : path.resolve(here, config.output.dir);
  return config;
}

/** Lit les options --clé valeur de la ligne de commande. */
export function options(args) {
  const opt = key => { const i = args.indexOf(`--${key}`); return i < 0 ? null : args[i + 1]; };
  const list = key => opt(key)?.split(',').map(x => x.trim()).filter(Boolean) ?? null;
  return { opt, list, has: key => args.includes(`--${key}`) };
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
 * ligne de commande restreint la liste, et donne les langues d'un clip qui n'en déclare pas.
 */
export function variants(config, clip, themes, langs) {
  const own = config.clips?.[clip] ?? {};
  const allThemes = own.themes ?? config.themes;
  const allLangs = own.langs ?? config.langs;
  const useLangs = allLangs.length ? allLangs.filter(l => !langs || langs.includes(l)) : langs?.length ? langs : [null];
  const list = [];
  for (const theme of allThemes.filter(t => !themes || themes.includes(t)))
    for (const lang of useLangs) list.push({ theme, lang });
  return list;
}

/**
 * Travail d'une commande : chaque clip avec ses variantes. Refuse un clip inconnu, un thème ou une langue
 * qu'aucun clip choisi ne propose, et une sélection vide.
 */
export function plan(config, clips, themes, langs) {
  const all = clipNames();
  const unknown = clips.filter(c => !all.includes(c));
  if (unknown.length) throw Error(`Clip inconnu : ${unknown.join(', ')}`);
  const work = clips.map(clip => ({ clip, variants: variants(config, clip, themes, langs) }));
  const offered = key => new Set(clips.flatMap(c => variants(config, c)).map(v => v[key]));
  const badThemes = (themes ?? []).filter(t => !offered('theme').has(t));
  if (badThemes.length) throw Error(`Thème inconnu : ${badThemes.join(', ')}`);
  const declared = offered('lang');
  const badLangs = declared.has(null) ? [] : (langs ?? []).filter(l => !declared.has(l));
  if (badLangs.length) throw Error(`Langue non déclarée : ${badLangs.join(', ')}`);
  if (!work.some(w => w.variants.length)) throw Error('Aucune variante à traiter pour cette sélection');
  return work;
}

export const fileName = (clip, { theme, lang }) => lang ? `${clip}-${theme}-${lang}` : `${clip}-${theme}`;

const mime = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.mjs': 'text/javascript; charset=utf-8', '.json': 'application/json', '.css': 'text/css', '.png': 'image/png', '.jpg': 'image/jpeg', '.svg': 'image/svg+xml', '.woff2': 'font/woff2', '.webp': 'image/webp', '.gif': 'image/gif', '.wasm': 'application/wasm', '.glb': 'model/gltf-binary', '.gltf': 'model/gltf+json' };

/** Fichier rest de root, chemins réels comparés : ni « .. » ni lien ou jonction ne sortent de root. */
function servable(root, rest) {
  let realRoot, file;
  try { realRoot = fs.realpathSync(root); file = fs.realpathSync(path.resolve(root, rest)); } catch { return null; }
  const rel = path.relative(realRoot, file);
  return rel && !rel.startsWith('..') && !path.isAbsolute(rel) && fs.statSync(file).isFile() ? file : null;
}

/** Fichier d'une adresse : dossiers staticDirs (premier trouvé, sous-dossiers compris), sinon le dossier de l'outil. */
function staticFile(config, url) {
  for (const [prefix, dirs] of Object.entries(config.staticDirs)) {
    if (!url.startsWith(prefix)) continue;
    const found = dirs.map(expand).filter(Boolean).map(d => servable(d, url.slice(prefix.length))).find(Boolean);
    if (!found) console.warn(`  fichier absent : ${url}`);
    return found ?? null;
  }
  return servable(here, '.' + url);
}

/** Serveur local des clips, sur 127.0.0.1 ; port 0 : un port libre. */
export async function startServer(config, port = 0) {
  const server = http.createServer((req, res) => {
    let url;
    try { url = decodeURIComponent(new URL(req.url, 'http://localhost').pathname); } catch { res.writeHead(400); res.end(); return; }
    const file = staticFile(config, url);
    if (!file) { res.writeHead(404); res.end(); return; }
    const stream = fs.createReadStream(file);
    stream.on('open', () => { res.writeHead(200, { 'Content-Type': mime[path.extname(file).toLowerCase()] || 'application/octet-stream' }); stream.pipe(res); });
    stream.on('error', () => { if (!res.headersSent) res.writeHead(500); res.end(); });
  });
  server.listen(port, '127.0.0.1');
  await once(server, 'listening');
  return { server, base: `http://127.0.0.1:${server.address().port}` };
}

/** Format du GIF d'un clip : un clip long passe au format réduit seulement si le projet le prévoit. */
export function gifPlan(config, duration) {
  const long = config.gif.long;
  if (long && duration > long.afterSeconds) return { width: long.width, fps: long.fps };
  return { width: config.gif.width, fps: config.gif.fps };
}
