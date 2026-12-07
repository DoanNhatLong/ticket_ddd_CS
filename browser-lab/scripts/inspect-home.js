// Loads the authenticated home page, screenshots it, and dumps the RSC/HTML payload
// so we can see how the "joinable lessons" list and its lock state are delivered.
// Usage: node scripts/inspect-home.js
import { chromium } from 'playwright';
import { writeFileSync, mkdirSync } from 'node:fs';

const O = 'https://www.xuongxventure.io.vn';
const browser = await chromium.launch({ headless: false });
const context = await browser.newContext({ storageState: '.auth/xuong.io.state.json', viewport: { width: 1280, height: 1600 } });
const page = await context.newPage();

// Capture RSC / fetch payloads that carry data.
const payloads = [];
page.on('response', async (res) => {
  const ct = (res.headers()['content-type'] || '');
  if (ct.includes('x-component') || ct.includes('json')) {
    try { payloads.push({ url: res.url(), body: await res.text() }); } catch {}
  }
});

await page.goto(O + '/', { waitUntil: 'networkidle' });
await page.waitForTimeout(2500);

mkdirSync('output', { recursive: true });
await page.screenshot({ path: 'output/home.png', fullPage: true });

const html = await page.content();
writeFileSync('output/home-html.txt', html);
writeFileSync('output/home-payloads.txt', payloads.map((p) => '\n===== ' + p.url + '\n' + p.body).join('\n'));

// Pull visible text of anything that looks like a lesson/session card.
const cards = await page.evaluate(() => {
  const out = [];
  const nodes = document.querySelectorAll('[class*="lesson"],[class*="session"],[class*="card"],[class*="commission"],[class*="dive"],li,article,button');
  for (const n of nodes) {
    const t = (n.innerText || '').trim();
    if (t && t.length < 240 && /(bu[oổ]i|lesson|session|dive|unlock|kho[áa]|join|tham gia|\b[12]\b)/i.test(t)) {
      out.push({ tag: n.tagName, cls: n.className?.toString().slice(0, 60), aria: n.getAttribute('aria-disabled'), disabled: n.disabled ?? null, text: t.replace(/\s+/g, ' ').slice(0, 160) });
    }
  }
  return out.slice(0, 40);
});
writeFileSync('output/home-cards.json', JSON.stringify(cards, null, 2));
console.log('Saved home.png, home-html.txt, home-payloads.txt, home-cards.json');
console.log('Cards found:', cards.length);
await browser.close();
