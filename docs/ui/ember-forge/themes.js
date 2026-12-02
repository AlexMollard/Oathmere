// Regenerates themed screens: design/pristine/*.dc.html (the Runestone originals) -> design/project/.
// Every UI colour becomes var(--c-…, original) and every Cinzel heading var(--f-head, Cinzel), so Runestone
// renders exactly as before and the other themes only redefine the variables (in RsTheme.dc.html).
// Edit screens in design/pristine, then run: node themes.js
const fs = require('fs'), path = require('path');
const SRC = path.join(__dirname, 'design/pristine'), OUT = path.join(__dirname, 'design/project');
const THEMES = ['runestone', 'wildwood', 'ember', 'parchment'];
const ART = /^Rs(Appearance|Characters|Atlas|Minimap[A-Za-z]*|Party|Dialogue|Journal)\.dc\.html$/; // avatar, map and portrait art lives here
const COLOR = /(?<![&\w])#[0-9a-fA-F]{6}\b|(?<![&\w])#[0-9a-fA-F]{3}\b|rgba?\(\s*\d+\s*,\s*\d+\s*,\s*\d+\s*(?:,\s*[\d.]+\s*)?\)/g;

const parse = s => {
  s = s.toLowerCase().replace(/\s/g, '');
  if (s[0] === '#') { if (s.length === 4) s = '#' + s.slice(1).split('').map(c => c + c).join(''); return [1, 3, 5].map(i => parseInt(s.slice(i, i + 2), 16)).concat([1]); }
  const n = s.slice(s.indexOf('(') + 1, -1).split(',').map(Number); return [n[0], n[1], n[2], n.length > 3 ? n[3] : 1];
};
const key = c => 'c-' + c.slice(0, 3).map(n => n.toString(16).padStart(2, '0')).join('') + (c[3] < 1 ? '-' + Math.round(c[3] * 100) : '');
const hsl = ([r, g, b]) => {
  r /= 255; g /= 255; b /= 255; const mx = Math.max(r, g, b), mn = Math.min(r, g, b), l = (mx + mn) / 2, d = mx - mn;
  if (!d) return [0, 0, l, 0];
  const s = d / (1 - Math.abs(2 * l - 1)); let h = mx === r ? ((g - b) / d) % 6 : mx === g ? (b - r) / d + 2 : (r - g) / d + 4;
  return [(h * 60 + 360) % 360, s, l, d];
};
const out = (h, s, l, a) => {
  s = Math.max(0, Math.min(1, s)); l = Math.max(0, Math.min(1, l));
  const c = (1 - Math.abs(2 * l - 1)) * s, x = c * (1 - Math.abs((h / 60) % 2 - 1)), m = l - c / 2;
  const [r, g, b] = h < 60 ? [c, x, 0] : h < 120 ? [x, c, 0] : h < 180 ? [0, c, x] : h < 240 ? [0, x, c] : h < 300 ? [x, 0, c] : [c, 0, x];
  const v = [r, g, b].map(t => Math.round((t + m) * 255));
  return a < 1 ? `rgba(${v.join(',')},${Math.round(a * 1000) / 1000})` : '#' + v.map(t => t.toString(16).padStart(2, '0')).join('');
};
const family = (c) => {
  const [h, , l, d] = hsl(c);
  if (c[3] < 1 && l < 0.12) return 'shadow';
  if (l > 0.97 && d < 0.03) return 'white';
  if (h >= 150 && h <= 195 && d >= 0.05) return 'accent';
  if (d < 0.12) return 'neutral';
  return 'hue';
};
// One function per theme: Runestone colour in, themed colour out. Same lightness structure, new material.
const MAP = {
  wildwood(c) { // dark oak, moss glow, brass and cream
    const [h, s, l] = hsl(c), a = c[3], f = family(c);
    if (f === 'neutral') return l > 0.6 ? out(40, 0.42, l * 0.99, a) : out(28, 0.3, l * 1.02, a);
    if (f === 'accent') return out(92, Math.min(0.7, s * 0.95), l * 0.96, a);
    if (f === 'shadow') return out(25, 0.4, l, a);
    return out(h, s, l, a);
  },
  ember(c) { // blackened iron, ember orange, ash text
    const [h, s, l] = hsl(c), a = c[3], f = family(c);
    if (f === 'neutral') return l > 0.6 ? out(32, 0.22, l, a) : out(18, 0.08, l * 0.82, a);
    if (f === 'accent') return out(24, 0.95, Math.min(0.62, l * 0.92), a);
    if (f === 'shadow') return out(15, 0.3, l * 0.6, a);
    if (h >= 25 && h <= 40 && s > 0.5) return out(42, s, l, a); // keep copper apart from the ember accent
    return out(h, s, l, a);
  },
  parchment(c) { // vellum, brown ink, red wax
    const [h, s, l] = hsl(c), a = c[3], f = family(c);
    const inv = 0.95 - l * 0.8;
    if (f === 'white') return out(40, 0.5, 0.99, a);
    if (f === 'shadow') return out(25, 0.35, 0.12, a * 0.5);
    if (f === 'neutral') { if (l < 0.06 && a === 1) return out(25, 0.35, 0.24, a); return out(inv > 0.6 ? 40 : 28, inv > 0.6 ? 0.48 : 0.32, inv, a); }
    if (f === 'accent') return l < 0.4 ? out(355, 0.3, inv, a) : out(355, 0.62, 0.4, a);
    return l < 0.35 ? out(h, s * 0.6, inv, a) : out(h, Math.min(1, s * 1.05), 0.34 + (l - 0.5) * 0.15, a);
  }
};
const FONTS = { wildwood: "'Alegreya SC'", ember: 'Metamorphous', parchment: "'IM Fell English SC'" };
const noise = (freq, oct, extra) => "url(\"data:image/svg+xml," + encodeURIComponent(
  `<svg xmlns='http://www.w3.org/2000/svg' width='320' height='320'><filter id='n'><feTurbulence type='fractalNoise' baseFrequency='${freq}' numOctaves='${oct}' seed='7' stitchTiles='stitch'/><feColorMatrix values='0 0 0 0 0.5  0 0 0 0 0.5  0 0 0 0 0.5  0 0 0 1.4 -0.35'/></filter><rect width='100%' height='100%' filter='url(%23n)'/>${extra || ''}</svg>`).replace(/%2523/g, '%23') + "\")";
const TEXTURE = {
  wildwood: { img: noise('0.006 0.22', 4), blend: 'overlay', op: 0.7 },
  ember: { img: noise('0.9', 2), blend: 'overlay', op: 0.45 },
  parchment: { img: noise('0.035', 5), blend: 'multiply', op: 0.35 }
};

// ---- Collect colours and decide which are UI (themed) and which are art (left alone)
const files = fs.readdirSync(SRC).filter(f => /^(Rs|Xl).*\.dc\.html$/.test(f));
const seen = {}, baseCount = {};
for (const f of files) for (const lit of fs.readFileSync(path.join(SRC, f), 'utf8').match(COLOR) || []) {
  const c = parse(lit), k = key(c), b = key(c.slice(0, 3).concat([1]));
  (seen[k] = seen[k] || { c, n: 0, files: new Set() }); seen[k].n++; seen[k].files.add(f);
  if (!ART.test(f)) baseCount[b] = (baseCount[b] || 0) + 1; // art repeated across map files must not count as UI
}
const isUi = k => { const v = seen[k]; if (family(v.c) === 'accent' || baseCount[key(v.c.slice(0, 3).concat([1]))] >= 5) return true; return ![...v.files].every(f => ART.test(f)); };
const ui = Object.keys(seen).filter(isUi).sort();

// ---- Shared theme stylesheet, mounted once per screen through RsTheme
const css = ['[data-theme]{--f-head:Cinzel}'];
for (const t of THEMES.slice(1)) {
  css.push(`[data-theme=${t}]{--f-head:${FONTS[t]};` + ui.map(k => `--${k}:${MAP[t](seen[k].c)}`).join(';') + '}');
  const x = TEXTURE[t], p = `[data-theme=${t}] [style*="170deg"]`;
  css.push(`${p}{isolation:isolate}${p}:not([style*="position"]){position:relative}${p}::before{content:"";position:absolute;inset:0;border-radius:inherit;pointer-events:none;z-index:-1;background:${x.img};mix-blend-mode:${x.blend};opacity:${x.op}}`);
}
const themeFile = `<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<title>Runestone themes</title>
<script src="./support.js"></script>
</head>
<body>
<x-dc>
<helmet>
<link href="https://fonts.googleapis.com/css2?family=Alegreya+SC:wght@700&amp;family=IM+Fell+English+SC&amp;family=Metamorphous&amp;display=swap" rel="stylesheet">
<style>
${css.join('\n')}
</style>
</helmet>
<div aria-hidden="true" style="display: none"></div>
</x-dc>
<script type="text/x-dc" data-dc-script data-props='{"$preview":{"width":10,"height":10}}'>
class Component extends DCLogic {
  // Generated by themes.js: Wildwood, Ember forge and Parchment redefine the Runestone colour tokens.
  renderVals() { return {}; }
}
</script>
</body>
</html>
`;
fs.writeFileSync(path.join(OUT, 'RsTheme.dc.html'), themeFile);

// ---- Rewrite each screen
const SVG_TAGS = /<(svg|path|circle|rect|line|polyline|polygon|ellipse|g|stop|text|tspan|use)\b([^>]*?)(\/?)>/g;
const PRESENT = /\s(fill|stroke|stop-color|font-family)="([^"]*)"/g;
const DEFAULT = 'ember'; // Alex's pick; the other themes stay one property switch away
const THEME_PROP = `"theme":{"editor":"enum","options":["ember","runestone","wildwood","parchment"],"default":"${DEFAULT}"}`;
let changed = 0;
for (const f of files) {
  let s = fs.readFileSync(path.join(SRC, f), 'utf8');
  // SVG presentation attributes can't take var(), so they move into the style attribute.
  s = s.replace(SVG_TAGS, (all, tag, attrs, close) => {
    const props = []; attrs = attrs.replace(PRESENT, (m, k, v) => { props.push(`${k}: ${v}`); return ''; });
    if (!props.length) return all;
    if (/\sstyle="/.test(attrs)) attrs = attrs.replace(/\sstyle="/, ` style="${props.join('; ')}; `);
    else attrs += ` style="${props.join('; ')}"`;
    return `<${tag}${attrs}${close}>`;
  });
  s = s.replace(COLOR, lit => { const k = key(parse(lit)); return ui.includes(k) ? `var(--${k}, ${lit})` : lit; });
  s = s.replace(/(?<!family=)Cinzel, serif/g, 'var(--f-head, Cinzel), serif');
  // The screen's root element carries the theme and mounts the shared stylesheet.
  const screen = /var v = this\.screenVals\(\);/.test(s), xl = /^Xl/.test(f);
  if (screen || xl) {
    s = s.replace(/(<\/helmet>\s*(?:<!--[\s\S]*?-->\s*)*)<div\b/, `$1<div data-theme="{{ theme }}"`);
    s = s.replace(/(<div data-theme="\{\{ theme \}\}"[^>]*>)/, '$1\n  <div style="display: none"><dc-import name="RsTheme" hint-size="0px,0px"></dc-import></div>');
    s = s.replace(/data-props='\{/, `data-props='{${THEME_PROP},`);
    if (screen) s = s.replace('var v = this.screenVals();', `var v = this.screenVals(); v.theme = this.props.theme || '${DEFAULT}';`);
    else s = s.replace('renderVals() { return {}; }', `renderVals() { return { theme: this.props.theme || '${DEFAULT}' }; }`);
    if (!/data-theme="\{\{ theme \}\}"/.test(s) || !/v\.theme|theme: this\.props/.test(s)) throw new Error('theme root not placed in ' + f);
    if (xl) s = s.replace(/(<dc-import name="Rs(?!Theme")\w+")/, '$1 theme="{{ theme }}"');
  }
  fs.writeFileSync(path.join(OUT, f), s); changed++;
}

// ---- Sample rows: each theme's key screens
const SAMPLES = ['Play', 'Inventory', 'Gear', 'Bank', 'Dialogue', 'Atlas', 'Login', 'Death'];
const NAMES = { runestone: 'Runestone', wildwood: 'Wildwood', ember: 'Ember', parchment: 'Parchment' };
const made = [];
for (const t of THEMES.filter(x => x !== DEFAULT)) for (const sc of SAMPLES) {
  const id = NAMES[t] + sc + '.dc.html';
  fs.writeFileSync(path.join(OUT, id), `<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<title>${NAMES[t]} ${sc.toLowerCase()}</title>
<script src="./support.js"></script>
</head>
<body>
<x-dc>
<helmet><style>body{margin:0}</style></helmet>
<div data-theme="${t}" style="width: 1280px; height: 720px; overflow: hidden">
  <dc-import name="Rs${sc}" theme="${t}" hint-size="1280px,720px"></dc-import>
</div>
</x-dc>
<script type="text/x-dc" data-dc-script data-props='{"$preview":{"width":1280,"height":720}}'>
class Component extends DCLogic {
  renderVals() { return {}; }
}
</script>
</body>
</html>
`);
  made.push({ id, t, sc });
}
fs.writeFileSync(path.join(__dirname, 'theme-samples.json'), JSON.stringify(made));
console.log(`themed ${changed} files · ${ui.length} UI colours (${Object.keys(seen).length - ui.length} art colours left alone) · ${made.length} sample boards · RsTheme ${Math.round(themeFile.length / 1024)} KB`);
