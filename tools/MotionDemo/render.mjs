// Copie du moteur du skill videos-demo : ne pas modifier ici, mettre à jour avec Update-VideoDemo.ps1.
// Rendu des clips : chaque page est capturée image par image dans Chromium headless, puis encodée par ffmpeg.
//
//   node render.mjs                                  tous les clips, tous les thèmes (et langues), MP4 + GIF
//   node render.mjs --clip 01-connect,02-keyboard --theme dark --lang fr
//   node render.mjs --clip 01-connect --stills 1,2.5  images clés en PNG dans out/stills, pour relecture
//   node render.mjs --check-text                     contrôle seul de la taille des textes dans le GIF, sans encodage
//   node render.mjs --serve                          aperçu interactif sur le port de motion.config.json
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { chromium } from 'playwright';
import { here, FPS, WIDTH, HEIGHT, loadConfig, expand, clipNames, variants, fileName, gifPlan } from './motion-lib.mjs';

const config = loadConfig();
const args = process.argv.slice(2);
const opt = key => { const i = args.indexOf(`--${key}`); return i < 0 ? null : args[i + 1]; };
const list = key => opt(key)?.split(',').map(x => x.trim()).filter(Boolean) ?? null;

const clips = clipNames();
const selected = list('clip') ?? clips;
const unknown = selected.filter(c => !clips.includes(c));
if (unknown.length) throw Error(`Clip inconnu : ${unknown.join(', ')}`);
const stills = list('stills')?.map(Number);
if (stills?.some(t => !Number.isFinite(t) || t < 0)) throw Error('Instants invalides');

const mime = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.mjs': 'text/javascript; charset=utf-8', '.json': 'application/json', '.css': 'text/css', '.png': 'image/png', '.jpg': 'image/jpeg', '.svg': 'image/svg+xml', '.woff2': 'font/woff2', '.webp': 'image/webp', '.gif': 'image/gif', '.wasm': 'application/wasm', '.glb': 'model/gltf-binary', '.gltf': 'model/gltf+json' };

// Dossiers servis hors du dépôt (logos de produits, icônes extraites) : premier fichier trouvé.
function staticFile(url) {
  for (const [prefix, dirs] of Object.entries(config.staticDirs)) {
    if (!url.startsWith(prefix)) continue;
    // Le reste de l'adresse garde ses sous-dossiers, sans pouvoir sortir du dossier servi.
    const rest = url.slice(prefix.length);
    const inside = (dir, file) => { const rel = path.relative(dir, file); return rel && !rel.startsWith('..') && !path.isAbsolute(rel); };
    const found = dirs.map(expand).filter(Boolean).map(d => [d, path.resolve(d, rest)])
      .find(([d, f]) => inside(d, f) && fs.existsSync(f) && fs.statSync(f).isFile())?.[1];
    if (!found) console.warn(`  fichier absent : ${url}`);
    return found ?? null;
  }
  const file = path.resolve(here, '.' + url);
  const rel = path.relative(here, file);
  return !rel.startsWith('..') && !path.isAbsolute(rel) && fs.existsSync(file) && fs.statSync(file).isFile() ? file : null;
}

const server = http.createServer((req, res) => {
  const file = staticFile(decodeURIComponent(new URL(req.url, 'http://localhost').pathname));
  if (!file) { res.writeHead(404); res.end(); return; }
  res.writeHead(200, { 'Content-Type': mime[path.extname(file).toLowerCase()] || 'application/octet-stream' });
  fs.createReadStream(file).pipe(res);
});
server.listen(args.includes('--serve') ? config.port : 0, '127.0.0.1');
await once(server, 'listening');
const base = `http://127.0.0.1:${server.address().port}`;

function encoder(argv) {
  const p = spawn('ffmpeg', ['-hide_banner', '-loglevel', 'error', '-y', '-threads', '2', ...argv], { stdio: ['pipe', 'inherit', 'inherit'] });
  p.stdin.on('error', () => {});
  const done = new Promise((resolve, reject) => {
    p.on('error', reject);
    p.on('close', code => code === 0 ? resolve() : reject(Error(`ffmpeg : ${code}`)));
  });
  // Évite un rejet non géré si l'encodeur échoue pendant les captures.
  done.catch(() => {});
  return { p, done };
}
async function command(argv) { const e = encoder(argv); e.p.stdin.end(); await e.done; }
const megabytes = file => fs.statSync(file).size / 1e6;

/**
 * Textes trop petits pour le GIF : toutes les 0,25 s, chaque texte visible (opacité cumulée ≥ 0,5, dans le cadre)
 * est mesuré avec les zooms et mises à l'échelle, puis ramené à la largeur du GIF. Les textes à lire (composants
 * du kit, éléments marqués data-read) doivent atteindre text.minGifPx ; le décor d'interface, text.ambientMinGifPx.
 * Les glyphes d'icônes (zone privée Unicode) sont ignorés, comme un texte petit moins de 0,5 s (apparition ou
 * zoom en cours). Renvoie le plus petit relevé par texte sous son seuil.
 */
async function smallTexts(page, duration, clip) {
  // clips.<nom>.text remplace les seuils pour un clip (écran d'appareil miniature, par exemple).
  const text = { ...config.text, ...config.clips?.[clip]?.text };
  const min = text.minGifPx, ambient = text.ambientMinGifPx ?? 0;
  if (!min) return [];
  const ratio = gifPlan(config, duration).width / WIDTH;
  const worst = new Map(), streak = new Map();
  for (let t = 0; t < duration; t += .25) {
    await page.evaluate(x => window.seek(x), t);
    const found = await page.evaluate(({ min, ambient, ratio, readSel }) => {
      const st = document.getElementById('stage'), sr = st.getBoundingClientRect(), out = [];
      const walker = document.createTreeWalker(st, NodeFilter.SHOW_TEXT);
      for (let n; (n = walker.nextNode());) {
        const text = n.textContent.trim(), e = n.parentElement;
        if (!text || !e || !/[\p{L}\p{N}]/u.test(text.replace(/[\uE000-\uF8FF]/g, ''))) continue;
        const read = !!e.closest(readSel);
        const cs = getComputedStyle(e);
        if (cs.visibility !== 'visible') continue;
        let o = 1;
        for (let a = e; a && a !== st.parentElement; a = a.parentElement) o *= +getComputedStyle(a).opacity;
        if (o < .5) continue;
        const range = document.createRange(); range.selectNodeContents(n);
        const r = range.getBoundingClientRect();
        if (!r.width || !r.height || r.right <= sr.left || r.left >= sr.right || r.bottom <= sr.top || r.top >= sr.bottom) continue;
        const scale = e.offsetHeight ? e.getBoundingClientRect().height / e.offsetHeight : 1;
        const px = parseFloat(cs.fontSize) * scale * ratio;
        if (px < (read ? min : ambient)) out.push({ text: text.slice(0, 48), px, read });
      }
      return out;
    }, { min, ambient, ratio, readSel: ['.kit-legend', '.kit-card', '.kit-counter', '.kit-keys', '[data-read]', ...(text.read ?? [])].join(', ') });
    const seen = new Set(found.map(f => f.text));
    for (const key of [...streak.keys()]) if (!seen.has(key)) streak.delete(key);
    for (const f of found) {
      streak.set(f.text, (streak.get(f.text) ?? 0) + 1);
      if (streak.get(f.text) >= 3 && (!worst.has(f.text) || worst.get(f.text).px > f.px)) worst.set(f.text, { ...f, t });
    }
  }
  return [...worst.values()].sort((a, b) => a.px - b.px);
}
const describe = (name, small) => `${name} : ${small.length} texte(s) trop petit(s) dans le GIF (à lire : ${config.text.minGifPx} px, décor : ${config.text.ambientMinGifPx ?? 0} px)\n` +
  small.slice(0, 12).map(s => `  ${s.px.toFixed(1)} px à ${s.t.toFixed(2)} s, ${s.read ? 'à lire' : 'décor'} : « ${s.text} »`).join('\n');

async function render(browser, clip, variant) {
  const page = await browser.newPage({ viewport: { width: WIDTH, height: HEIGHT }, deviceScaleFactor: 1 });
  const errors = [];
  page.on('pageerror', e => errors.push(e.message));
  if (!config.allowNetwork)
    await page.route('**/*', route => route.request().url().startsWith(base + '/') ? route.continue() : route.abort());
  const query = new URLSearchParams({ render: '1', theme: variant.theme, ...(variant.lang ? { lang: variant.lang } : {}) });
  await page.goto(`${base}/clips/${clip}.html?${query}`);
  await page.waitForFunction(() => window.READY === true, null, { timeout: 60000 });
  const duration = await page.evaluate(() => window.DURATION);
  const name = fileName(clip, variant);
  const stage = page.locator('#stage');

  if (stills) {
    const dir = path.join(here, 'out/stills'); fs.mkdirSync(dir, { recursive: true });
    for (const t of stills) {
      if (t >= duration) throw Error(`Instant hors clip : ${t} s (durée ${duration} s)`);
      await page.evaluate(x => window.seek(x), t);
      await stage.screenshot({ path: path.join(dir, `${name}-${t.toFixed(2)}.png`) });
    }
    await page.close();
    if (errors.length) throw Error(errors.join('\n'));
    console.log(`${name} : ${stills.length} images clés dans out/stills`);
    return;
  }

  const small = await smallTexts(page, duration, clip);
  if (args.includes('--check-text')) {
    await page.close();
    if (errors.length) throw Error(errors.join('\n'));
    console.log(small.length ? describe(name, small) : `${name} : textes lisibles dans le GIF`);
    if (small.length) process.exitCode = 1;
    return;
  }
  if (small.length) { await page.close(); throw Error(`${describe(name, small)}\nAgrandir ces textes ou recadrer ; ne baisser les seuils de motion.config.json qu'en le justifiant.`); }

  if (!fs.existsSync(path.dirname(config.outputDir)))
    throw Error(`Dossier de sortie absent : ${path.dirname(config.outputDir)} (cloner le dépôt média à côté, ou définir ${config.output.env ?? 'output.dir'})`);
  fs.mkdirSync(config.outputDir, { recursive: true });
  const mp4 = path.join(config.outputDir, `${name}.mp4`), gif = path.join(config.outputDir, `${name}.gif`);
  const frames = Math.round(duration * FPS), start = Date.now();
  const enc = encoder(['-f', 'image2pipe', '-framerate', String(FPS), '-c:v', 'png', '-i', '-', '-an', '-c:v', 'libx264', '-preset', 'slow', '-crf', '18', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', mp4]);
  try {
    for (let i = 0; i < frames; i++) {
      await page.evaluate(x => window.seek(x), i / FPS);
      const buf = await stage.screenshot({ type: 'png' });
      if (!enc.p.stdin.write(buf)) await Promise.race([once(enc.p.stdin, 'drain'), enc.done.then(() => { throw Error('Encodeur fermé prématurément'); })]);
      if (i && i % 180 === 0) console.log(`${name} : ${i}/${frames}`);
    }
    enc.p.stdin.end(); await enc.done;
  } finally { if (enc.p.exitCode === null) enc.p.kill(); await page.close(); }
  if (errors.length) throw Error(errors.join('\n'));

  // GIF pour le README : palette calculée sur le clip. Pour tenir la limite, on réduit les couleurs, jamais la
  // taille ni la cadence prévues par gifPlan.
  const plan = gifPlan(config, duration);
  for (const colors of config.gif.colors) {
    await command(['-i', mp4, '-filter_complex_threads', '2', '-filter_complex', `fps=${plan.fps},scale=${plan.width}:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=${colors}:stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle`, '-loop', '0', gif]);
    if (megabytes(gif) < config.gif.maxMB) break;
  }
  const warning = megabytes(gif) >= config.gif.maxMB ? ` — ATTENTION GIF ≥ ${config.gif.maxMB} Mo` : '';
  console.log(`${name} : ${duration} s, MP4 ${megabytes(mp4).toFixed(2)} Mo, GIF ${megabytes(gif).toFixed(2)} Mo — ${Math.round((Date.now() - start) / 1000)} s de rendu${warning}`);
}

if (args.includes('--serve')) {
  console.log(`${base}/clips/${selected[0]}.html — Espace : pause, flèches : image suivante/précédente, ?theme=dark${config.langs.length ? ', &lang=' + config.langs[0] : ''}`);
} else {
  let browser;
  try {
    browser = await chromium.launch();
    for (const clip of selected) for (const variant of variants(config, clip, list('theme'), list('lang'))) await render(browser, clip, variant);
  } finally { await browser?.close(); server.close(); }
}
