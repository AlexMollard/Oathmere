// Renders the conversation portrait's generic bust (docs/ui/ember-forge/mockups/RsDialogue.dc.html, its 110x118
// placeholder SVG in the Ember palette) bottom-centred in the 140 unit inner octagon, cut to that octagon on a
// transparent ground, at 3x: game/assets/ui/ember/portrait_bust.png. The game draws its ember backdrop beneath.
// Usage: AETHER_PLAYWRIGHT_MODULE=<playwright module dir> node tools/build_portrait_bust.mjs
import {createRequire} from 'node:module';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
const module=process.env.AETHER_PLAYWRIGHT_MODULE;
if(!module)throw new Error('AETHER_PLAYWRIGHT_MODULE must name the Playwright module directory');
const {chromium}=createRequire(import.meta.url)(module);
const octagon='polygon(29% 0, 71% 0, 100% 29%, 100% 71%, 71% 100%, 29% 100%, 0 71%, 0 29%)';
const svg='<svg width="110" height="118" viewBox="0 0 110 118"><circle cx="55" cy="44" r="24" fill="#c99a78"/><path d="M30 40c0-18 12-28 25-28s25 10 25 28c-6-8-14-12-25-12s-19 4-25 12z" fill="#5a3a24"/><path d="M8 118c0-26 21-42 47-42s47 16 47 42z" fill="#4a423f"/><path d="M40 78l15 14 15-14" fill="none" stroke="#2d2826" stroke-width="3"/></svg>';
const html=`<!doctype html><html><body style="margin:0;background:transparent"><div id="bust" style="width:140px;height:140px;clip-path:${octagon};display:flex;align-items:flex-end;justify-content:center">${svg}</div></body></html>`;
const browser=await chromium.launch({channel:'chrome',headless:true});
try{
 const page=await browser.newPage({viewport:{width:140,height:140},deviceScaleFactor:3});
 await page.setContent(html);
 const out=path.join(root,'game/assets/ui/ember/portrait_bust.png');
 await page.locator('#bust').screenshot({path:out,omitBackground:true});
 console.log(out);
}finally{await browser.close();}
