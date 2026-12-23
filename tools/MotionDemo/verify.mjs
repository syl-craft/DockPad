// Copie du moteur du skill videos-demo : ne pas modifier ici, mettre à jour avec Update-VideoDemo.ps1.
// Contrôle des fichiers livrés (format, cadence, durée, nombre d'images, poids des GIF) et planches d'images
// extraites DEPUIS les MP4 et GIF encodés, dans out/qa, pour les relire à l'œil.
//
//   node verify.mjs                      tous les clips et variantes de motion.config.json
//   node verify.mjs --clip 01-connect --theme dark --lang fr --out out/essai
import fs from 'node:fs';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { chromium } from 'playwright';
import { here, FPS, WIDTH, HEIGHT, loadConfig, options, plan, startServer, clipNames, fileName, gifPlan } from './motion-lib.mjs';

const { opt, list } = options(process.argv.slice(2));
const config = loadConfig(opt('out'));
const work = plan(config, list('clip') ?? clipNames(), list('theme'), list('lang'));
const out = path.join(here, 'out/qa'); fs.mkdirSync(out, { recursive: true });

function run(exe, argv) {
  const p = spawnSync(exe, argv, { encoding: 'utf8', maxBuffer: 16 * 1024 * 1024 });
  if (p.error) throw p.error;
  if (p.status !== 0) throw Error(p.stderr);
  return p.stdout;
}

// Durée attendue : celle que déclare la page du clip, pas celle du fichier contrôlé (un fichier tronqué passerait).
async function durations() {
  const { server, base } = await startServer(config);
  const browser = await chromium.launch();
  try {
    const page = await browser.newPage();
    if (!config.allowNetwork) await page.route('**/*', r => r.request().url().startsWith(base + '/') ? r.continue() : r.abort());
    const found = {};
    for (const { clip, variants } of work) {
      const v = variants[0]; if (!v) continue;
      const query = new URLSearchParams({ render: '1', theme: v.theme, ...(v.lang ? { lang: v.lang } : {}) });
      await page.goto(`${base}/clips/${clip}.html?${query}`);
      await page.waitForFunction(() => window.READY === true, null, { timeout: 60000 });
      found[clip] = await page.evaluate(() => window.DURATION);
    }
    return found;
  } finally { await browser.close(); server.close(); }
}
const expected = await durations();

const report = [];
const problems = [];
for (const { clip, variants: all } of work) {
  if (!all.length) continue;
  const pictures = { mp4: [], gif: [] };
  const duration = expected[clip];
  // Sans instants déclarés : début, milieu et fin du clip.
  const times = config.samples[clip] ?? [Math.min(1, duration / 4), duration / 2, Math.max(0, duration - 1)].map(t => +t.toFixed(2));
  for (const variant of all) {
    const name = fileName(clip, variant);
    for (const ext of ['mp4', 'gif']) {
      const file = path.join(config.outputDir, `${name}.${ext}`);
      if (!fs.existsSync(file)) { problems.push(`absent : ${file}`); continue; }
      const info = JSON.parse(run('ffprobe', ['-v', 'error', '-count_frames', '-show_streams', '-show_format', '-of', 'json', file]));
      const v = info.streams[0], seconds = +(info.format.duration || v.duration);
      const want = ext === 'mp4' ? { width: WIDTH, fps: FPS } : gifPlan(config, duration);
      const height = Math.round(want.width * HEIGHT / WIDTH);
      const [num, den] = v.r_frame_rate.split('/').map(Number);
      const bytes = fs.statSync(file).size;
      if (v.width !== want.width || Math.abs(v.height - height) > 1 || Math.abs(num / den - want.fps) > .01)
        problems.push(`format inattendu : ${name}.${ext} (${v.width}×${v.height} à ${(num / den).toFixed(2)} i/s, attendu ${want.width}×${height} à ${want.fps})`);
      if (Math.abs(seconds - duration) > 1 / want.fps + .02 || Math.abs(+v.nb_read_frames - Math.round(duration * want.fps)) > 1)
        problems.push(`durée inattendue : ${name}.${ext} (${seconds.toFixed(2)} s, ${v.nb_read_frames} images ; attendu ${duration} s, ${Math.round(duration * want.fps)} images)`);
      if (ext === 'gif' && bytes >= config.gif.maxMB * 1e6) problems.push(`${name}.gif atteint la limite de ${config.gif.maxMB} Mo (${bytes} octets)`);
      report.push({ file: `${name}.${ext}`, format: `${v.width}×${v.height} @ ${(num / den).toFixed(0)}`, seconds: +seconds.toFixed(2), MB: (bytes / 1e6).toFixed(3) });
      for (const t of times) {
        const image = path.join(out, `${name}-${ext}-${t.toFixed(2)}.png`); pictures[ext].push(image);
        run('ffmpeg', ['-hide_banner', '-loglevel', 'error', '-y', '-ss', String(t), '-i', file, '-frames:v', '1', image]);
      }
    }
  }
  for (const ext of ['mp4', 'gif']) {
    if (!pictures[ext].length) continue;
    const listFile = path.join(out, `${clip}-${ext}-frames.txt`);
    fs.writeFileSync(listFile, pictures[ext].map(p => `file '${path.basename(p)}'`).join('\n'));
    run('ffmpeg', ['-hide_banner', '-loglevel', 'error', '-y', '-f', 'concat', '-safe', '0', '-i', listFile, '-vf', `scale=960:540,tile=${times.length}x${pictures[ext].length / times.length}`, '-frames:v', '1', path.join(out, `${clip}-${ext}-planche.png`)]);
  }
}
fs.writeFileSync(path.join(out, 'report.json'), JSON.stringify(report, null, 2) + '\n');
console.table(report);
console.log(`${report.length} fichiers contrôlés ; planches dans ${out}`);
if (problems.length) { console.error(problems.join('\n')); process.exit(1); }
