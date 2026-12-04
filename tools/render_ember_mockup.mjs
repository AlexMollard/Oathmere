// Renders a docs/ui/ember-forge/mockups board in its Ember colours to a PNG, as the reference for mockup | in-game sheets.
// Usage: AETHER_PLAYWRIGHT_MODULE=<path to playwright> node tools/render_ember_mockup.mjs RsChat out.png [scale]
import fs from 'node:fs';
import path from 'node:path';
import {createRequire} from 'node:module';

// Colour maths copied from docs/ui/ember-forge/themes.js (a build script, not a module); keep the two in step.
const parse = s => {
	s = s.toLowerCase().replace(/\s/g, '');
	if (s[0] === '#') { if (s.length === 4) s = '#' + s.slice(1).split('').map(c => c + c).join(''); return [1, 3, 5].map(i => parseInt(s.slice(i, i + 2), 16)).concat([1]); }
	const n = s.slice(s.indexOf('(') + 1, -1).split(',').map(Number); return [n[0], n[1], n[2], n.length > 3 ? n[3] : 1];
};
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
const family = c => {
	const [h, , l, d] = hsl(c);
	if (c[3] < 1 && l < 0.12) return 'shadow';
	if (l > 0.97 && d < 0.03) return 'white';
	if (h >= 150 && h <= 195 && d >= 0.05) return 'accent';
	if (d < 0.12) return 'neutral';
	return 'hue';
};
const ember = c => {
	const [h, s, l] = hsl(c), a = c[3], f = family(c);
	if (f === 'neutral') return l > 0.6 ? out(32, 0.22, l, a) : out(18, 0.08, l * 0.82, a);
	if (f === 'accent') return out(24, 0.95, Math.min(0.62, l * 0.92), a);
	if (f === 'shadow') return out(15, 0.3, l * 0.6, a);
	if (h >= 25 && h <= 40 && s > 0.5) return out(42, s, l, a);
	return out(h, s, l, a);
};
const COLOR = /(?<![&\w])#[0-9a-fA-F]{6}\b|(?<![&\w])#[0-9a-fA-F]{3}\b|rgba?\(\s*\d+\s*,\s*\d+\s*,\s*\d+\s*(?:,\s*[\d.]+\s*)?\)/g;
// shortcut: themes every colour, including map/portrait art the canvas leaves alone (themes.js ART list); fine for UI boards.
export const emberize = html => html.replace(COLOR, m => ember(parse(m)));

const [board, outPng, scaleArg] = process.argv.slice(2);
if (!board || !outPng) { console.error('usage: render_ember_mockup.mjs <Board> <out.png> [scale]'); process.exit(2); }
const root = path.resolve(path.dirname(new URL(import.meta.url).pathname.replace(/^\/(\w:)/, '$1')), '..');
const source = fs.readFileSync(path.join(root, 'docs/ui/ember-forge/mockups', board.replace(/\.dc\.html$/, '') + '.dc.html'), 'utf8');
const props = JSON.parse((source.match(/data-props='([^']*)'/) || [, '{}'])[1]).$preview || {width: 1280, height: 720};
// Corner studs and glows sit outside the board, so pad the page instead of clipping them.
const PAD = 12;
// Templated boards ({{ }}) need the design canvas runtime; AETHER_DC_RUNTIME points at a local copy of the canvas's dc-runtime.js.
const runtime = process.env.AETHER_DC_RUNTIME;
const templated = /\{\{/.test(source);
if (templated && !runtime) { console.error(`${board} is templated ({{ }}); set AETHER_DC_RUNTIME to the canvas's dc-runtime.js to render it.`); process.exit(3); }
const font = path.join(root, 'game/assets/fonts/Metamorphous.ttf').replace(/\\/g, '/');
const html = (templated
	? emberize(source).replace(/<script src="\.\/support\.js"><\/script>/, `<script src="file:///${path.resolve(runtime).replace(/\\/g, '/')}"></script>`)
	: emberize(source)
		.replace(/<script src="\.\/support\.js"><\/script>/, '')
		.replace(/<script type="text\/x-dc"[\s\S]*?<\/script>/, ''))
	.replace(/Cinzel/g, 'Metamorphous')
	.replace('</head>', `<style>@font-face{font-family:Metamorphous;src:url("file:///${font}")}x-dc,helmet{display:contents}body{margin:0;padding:${PAD}px;background:#141110}</style></head>`);
const page = path.join(path.dirname(path.resolve(outPng)), board + '.ember.html');
fs.writeFileSync(page, html);
const {chromium} = createRequire(import.meta.url)(process.env.AETHER_PLAYWRIGHT_MODULE);
const browser = await chromium.launch();
const tab = await browser.newPage({viewport: {width: props.width + PAD * 2, height: props.height + PAD * 2}, deviceScaleFactor: Number(scaleArg || 1)});
await tab.goto('file:///' + page.replace(/\\/g, '/'));
tab.on('pageerror', e => console.error('page error:', e.message));
if (templated) await tab.waitForFunction(() => !document.body.innerText.includes('{{') && document.body.innerText.trim().length > 0, null, {timeout: 15000});
await tab.evaluate(() => document.fonts.ready);
await tab.screenshot({path: outPng});
await browser.close();
console.log(`${outPng}: ${board} at ${props.width}x${props.height}`);
