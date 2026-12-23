// Copie du moteur du skill videos-demo : ne pas modifier ici, mettre à jour avec Update-VideoDemo.ps1.
// Contrôle des fichiers livrés (format, cadence, nombre d'images, poids des GIF) et planches d'images extraites
// DEPUIS les MP4 et GIF encodés, dans out/qa, pour les relire à l'œil.
//
//   node verify.mjs                      tous les clips et variantes de motion.config.json
//   node verify.mjs --clip 01-connect
import fs from 'node:fs';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { here, FPS, WIDTH, HEIGHT, loadConfig, clipNames, variants, fileName, gifPlan } from './motion-lib.mjs';

const config = loadConfig();
const args = process.argv.slice(2);
const i = args.indexOf('--clip');
const clips = i < 0 ? clipNames() : args[i + 1].split(',');
const out = path.join(here, 'out/qa'); fs.mkdirSync(out, { recursive: true });

function run(exe, argv) {
  const p = spawnSync(exe, argv, { encoding: 'utf8', maxBuffer: 16 * 1024 * 1024 });
  if (p.error) throw p.error;
  if (p.status !== 0) throw Error(p.stderr);
  return p.stdout;
}

const report = [];
const problems = [];
for (const clip of clips) {
  const pictures = { mp4: [], gif: [] };
  let times = config.samples[clip];
  const all = variants(config, clip);
  for (const variant of all) {
    const name = fileName(clip, variant);
    for (const ext of ['mp4', 'gif']) {
      const file = path.join(config.outputDir, `${name}.${ext}`);
      if (!fs.existsSync(file)) { problems.push(`absent : ${file}`); continue; }
      const info = JSON.parse(run('ffprobe', ['-v', 'error', '-count_frames', '-show_streams', '-show_format', '-of', 'json', file]));
      const v = info.streams[0], duration = +(info.format.duration || v.duration);
      const plan = ext === 'mp4' ? { width: WIDTH, fps: FPS } : gifPlan(config, duration);
      const height = Math.round(plan.width * HEIGHT / WIDTH);
      const [num, den] = v.r_frame_rate.split('/').map(Number);
      const bytes = fs.statSync(file).size;
      if (v.width !== plan.width || Math.abs(v.height - height) > 1 || Math.abs(num / den - plan.fps) > .01 || Math.abs(+v.nb_read_frames - Math.round(duration * plan.fps)) > 1)
        problems.push(`format inattendu : ${name}.${ext} (${v.width}×${v.height} à ${(num / den).toFixed(2)} i/s, ${v.nb_read_frames} images)`);
      if (ext === 'gif' && bytes >= config.gif.maxMB * 1e6) problems.push(`${name}.gif atteint la limite de ${config.gif.maxMB} Mo (${bytes} octets)`);
      report.push({ file: `${name}.${ext}`, format: `${v.width}×${v.height} @ ${plan.fps}`, seconds: +duration.toFixed(2), MB: (bytes / 1e6).toFixed(3) });
      // Sans instants déclarés : début, milieu et fin du clip.
      times ??= [Math.min(1, duration / 4), duration / 2, Math.max(0, duration - 1)].map(t => +t.toFixed(2));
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
    run('ffmpeg', ['-hide_banner', '-loglevel', 'error', '-y', '-f', 'concat', '-safe', '0', '-i', listFile, '-vf', `scale=960:540,tile=${times.length}x${all.length}`, '-frames:v', '1', path.join(out, `${clip}-${ext}-planche.png`)]);
  }
}
fs.writeFileSync(path.join(out, 'report.json'), JSON.stringify(report, null, 2) + '\n');
console.table(report);
console.log(`${report.length} fichiers contrôlés ; planches dans ${out}`);
if (problems.length) { console.error(problems.join('\n')); process.exit(1); }
