// Copie du kit du skill videos-demo : ne pas modifier ici, mettre à jour avec Update-VideoDemo.ps1.
// Composants de mise en scène communs à tous les projets. Chaque fonction de rendu est pure : elle ne lit que t
// et les paramètres, comme render(t) du moteur. Styles : kit.css, à charger après le thème du projet.
import { E, clamp, lerp, prog, env, press, el, style, track } from './engine.js';

/** Langue du clip : ?lang=fr|en, anglais par défaut. */
export const lang = new URLSearchParams(location.search).get('lang') || 'en';

/** Texte dans la langue du clip : tr({ en: 'Save', fr: 'Sauvegarder' }) ; une chaîne simple passe telle quelle. */
export const tr = text => (text == null || typeof text === 'string' ? text : text[lang] ?? text.en ?? Object.values(text)[0]);

/** Scène et caméra : tout ce qui doit zoomer va dans camera, les légendes et cartes restent dans st. */
export function stage() {
  const st = document.getElementById('stage');
  const camera = el('<div class="kit-camera"></div>');
  st.appendChild(camera);
  return { st, camera };
}

/** Zoom de z : le point (fx, fy) de la scène vient se placer en (tx, ty) à l'écran. */
export function setCamera(camera, z, fx, fy, tx = fx, ty = fy) {
  camera.style.transform = `translate(${tx}px, ${ty}px) scale(${z}) translate(${-fx}px, ${-fy}px)`;
}

/**
 * Zoom sur une zone nommée : p = 0 montre toute la scène, p = 1 cadre rect ({ x, y, w, h } en coordonnées de
 * scène) avec une marge, sans dépasser maxZoom.
 */
export function zoomTo(camera, rect, p, { margin = 80, maxZoom = 2.5 } = {}) {
  const z1 = Math.min(maxZoom, 1920 / (rect.w + margin * 2), 1080 / (rect.h + margin * 2));
  const cx = rect.x + rect.w / 2, cy = rect.y + rect.h / 2;
  const z = lerp(1, z1, p);
  setCamera(camera, z, lerp(960, cx, p), lerp(540, cy, p), 960, 540);
}

/**
 * Zone d'un élément dans la scène, à appeler dans build() avant tout zoom. Un élément dont le texte change
 * (bouton « Export » → « Exported ») doit avoir une largeur fixe, sinon projecteur et zoom visent l'ancienne zone.
 */
export function rectOf(node) {
  const r = node.getBoundingClientRect(), s = document.getElementById('stage').getBoundingClientRect();
  return { x: r.left - s.left, y: r.top - s.top, w: r.width, h: r.height, cx: r.left - s.left + r.width / 2, cy: r.top - s.top + r.height / 2 };
}

const CURSOR_SVG = `<svg viewBox="0 0 30 44" width="30" height="44"><path d="M3 3 L3 33 L10.5 26 L15.5 38 L20.5 36 L15.5 24.5 L25.5 24.5 Z" fill="#fff" stroke="#111" stroke-width="2" stroke-linejoin="round"/></svg>`;

/** Curseur et onde de clic, à placer dans la caméra pour qu'ils suivent le zoom. */
export function cursor(layer) {
  const c = el(`<div class="kit-cursor">${CURSOR_SVG}</div>`);
  const r = el('<div class="kit-ripple"></div>');
  layer.append(r, c);
  return { c, r };
}

/** path = [[t, x, y], ...] en coordonnées de scène, clicks = [t, ...], visible = [a, b]. */
export function renderCursor(cur, t, path, clicks = [], visible = [0, 1e9]) {
  const [x, y] = track(t, path.map(([tt, px, py]) => [tt, [px, py]]));
  let down = 0;
  for (const tc of clicks) down = Math.max(down, press(t, tc, .08));
  const op = env(t, visible[0], visible[1], .2);
  style(cur.c, { transform: `translate(${x - 3}px, ${y - 3}px) scale(${1 - down * .14})`, opacity: op });
  let rp = null;
  for (const tc of clicks) if (t >= tc && t < tc + .45) rp = (t - tc) / .45;
  if (rp == null) cur.r.style.opacity = 0;
  else style(cur.r, { left: `${x}px`, top: `${y}px`, opacity: (1 - rp) * .8 * op, transform: `scale(${.3 + rp * .9})` });
  return { x, y };
}

/** Touches affichées en bas à droite : items = [[a, b, ['Ctrl', 'C']], ...]. */
export function keycaps(st) {
  const box = el('<div class="kit-keys"></div>');
  st.appendChild(box);
  let shown = null;
  return (t, items) => {
    const it = items.find(([a, b]) => t >= a && t < b);
    if (!it) { box.style.opacity = 0; return; }
    const [a, b, keys] = it;
    if (shown !== it) { box.replaceChildren(...keys.map(k => el(`<kbd>${tr(k)}</kbd>`))); shown = it; }
    const o = env(t, a, b, .2);
    style(box, { opacity: o, transform: `translateY(${(1 - o) * 12}px) scale(${1 - press(t, a + .25, .1) * .06})` });
  };
}

/**
 * Légende en bas de l'écran : une idée, une demi-phrase. items = [[a, b, texte], ...], texte simple ou
 * { en, fr }. icon : SVG ou <img> facultatif, en tête de la pastille.
 */
export function legend(st, { icon = '' } = {}) {
  const box = el(`<div class="kit-legend"><span>${icon}<b></b></span></div>`);
  st.appendChild(box);
  const txt = box.querySelector('b');
  return (t, items) => {
    const it = items.find(([a, b]) => t >= a && t < b);
    if (!it) { box.style.opacity = 0; return; }
    const [a, b, text] = it;
    const o = env(t, a, b, .3);
    txt.textContent = tr(text);
    style(box, { opacity: o, transform: `translateY(${(1 - o) * 16}px)` });
  };
}

/** Durée minimale d'affichage d'une légende : 1,2 s + 0,3 s par mot. */
export const readTime = text => 1.2 + .3 * tr(text).trim().split(/\s+/).length;

/** Apparition d'une fenêtre ou d'un bloc : échelle from → 1 et fondu, puis fermeture. */
export function pop(node, t, open, close = [1e9, 1e9], from = .96) {
  const o = prog(t, open[0], open[1], E.out) * (1 - prog(t, close[0], close[1], E.in));
  style(node, { opacity: o, transform: `scale(${from + (1 - from) * o})`, visibility: o > .001 ? 'visible' : 'hidden' });
  return o;
}

/**
 * Projecteur : assombrit toute la scène sauf rect ({ x, y, w, h }), avec un contour à la couleur d'accent.
 * Rendu dans la caméra pour suivre le zoom, ou dans st pour un cadre fixe.
 */
export function spotlight(layer) {
  const hole = el('<div class="kit-spot"></div>');
  layer.appendChild(hole);
  return (t, a, b, rect, { pad = 16, dim = .62 } = {}) => {
    const o = env(t, a, b, .35);
    style(hole, { left: `${rect.x - pad}px`, top: `${rect.y - pad}px`, width: `${rect.w + pad * 2}px`, height: `${rect.h + pad * 2}px`,
      opacity: o, boxShadow: `0 0 0 4px var(--accent), 0 0 0 9999px rgba(0,0,0,${dim})` });
  };
}

/** Carte de titre : surtitre, nom ou promesse, sous-titre. Textes simples ou { en, fr }. */
export function titleCard(st, { logo = '', kicker = '', title, subtitle = '' }) {
  const card = el(`<div class="kit-card kit-title">${logo ? `<div class="kit-logo">${logo}</div>` : ''}
    ${kicker ? `<div class="kit-kicker">${tr(kicker)}</div>` : ''}<h1>${tr(title)}</h1>${subtitle ? `<p>${tr(subtitle)}</p>` : ''}</div>`);
  st.appendChild(card);
  const parts = [...card.children];
  return (t, a, b) => {
    const o = env(t, a, b, .45);
    style(card, { opacity: o, visibility: o > .001 ? 'visible' : 'hidden' });
    parts.forEach((p, i) => { const q = prog(t, a + .1 + i * .12, a + .6 + i * .12, E.out); style(p, { opacity: q, transform: `translateY(${(1 - q) * 24}px)` }); });
  };
}

/** Carte de fin : logo, nom, slogan court, lien ou mention. Textes simples ou { en, fr }. */
export function endCard(st, { logo = '', name, slogan = '', link = '' }) {
  const card = el(`<div class="kit-card kit-end">${logo ? `<div class="kit-logo">${logo}</div>` : ''}<h1>${tr(name)}</h1>
    ${slogan ? `<p class="kit-slogan">${tr(slogan)}</p>` : ''}${link ? `<p class="kit-link">${tr(link)}</p>` : ''}</div>`);
  st.appendChild(card);
  const parts = [...card.children];
  return (t, a, b = 1e9) => {
    const o = env(t, a, b, .5);
    style(card, { opacity: o, visibility: o > .001 ? 'visible' : 'hidden' });
    parts.forEach((p, i) => { const q = prog(t, a + .15 + i * .15, a + .75 + i * .15, E.out); style(p, { opacity: q, transform: `scale(${.94 + .06 * q})` }); });
  };
}

/** Chiffre clé : compte de from à to entre a et a + 1,2 s, avec un libellé. format(n) met en forme le nombre. */
export function counter(st, { x, y, label = '', format = n => Math.round(n).toLocaleString(lang) }) {
  const box = el(`<div class="kit-counter" style="left:${x}px;top:${y}px"><b></b><span>${tr(label)}</span></div>`);
  st.appendChild(box);
  const num = box.querySelector('b');
  return (t, a, b, from, to) => {
    const o = env(t, a, b, .3);
    num.textContent = format(lerp(from, to, prog(t, a, a + 1.2, E.out)));
    style(box, { opacity: o, transform: `translate(-50%, -50%) scale(${.9 + .1 * o})` });
  };
}

export { clamp, lerp };
