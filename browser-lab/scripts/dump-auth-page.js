// Loads an authenticated page using saved storage state and dumps full HTML + all JS,
// then searches for the Supabase anon key / URL and other secrets exposed to the browser.
// Usage: node scripts/dump-auth-page.js <siteKey> <path>
import { chromium } from 'playwright';
import { writeFileSync, mkdirSync } from 'node:fs';

const siteKey = process.argv[2] ?? 'xuong.io';
const path = process.argv[3] ?? '/pets';
const origin = 'https://www.xuongxventure.io.vn';

const browser = await chromium.launch({ headless: true });
const context = await browser.newContext({ storageState: `.auth/${siteKey}.state.json` });
const page = await context.newPage();

const jsBodies = [];
page.on('response', async (res) => {
  if (res.request().resourceType() === 'script') {
    try { jsBodies.push(await res.text()); } catch {}
  }
});

await page.goto(origin + path, { waitUntil: 'networkidle' });
const html = await page.content();
const all = html + '\n' + jsBodies.join('\n');

mkdirSync('output', { recursive: true });
writeFileSync('output/auth-page-all.txt', all);

const jwts = [...new Set(all.match(/eyJ[A-Za-z0-9_-]{10,}\.eyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{5,}/g) || [])];
const sbUrls = [...new Set(all.match(/https?:\/\/[a-z0-9]+\.supabase\.co/g) || [])];
console.log('SUPABASE URLS:', sbUrls.join(', ') || 'none');
console.log('JWTs found in browser payload:', jwts.length);
for (const t of jwts) {
  try {
    const p = JSON.parse(Buffer.from(t.split('.')[1], 'base64').toString());
    console.log('  role=' + p.role, 'ref=' + (p.ref || p.iss || ''), 'len=' + t.length);
  } catch { console.log('  (unparsed)', t.slice(0, 40)); }
}
// Write the anon key (role=anon) to a file for the next step, if present.
for (const t of jwts) {
  try { const p = JSON.parse(Buffer.from(t.split('.')[1], 'base64').toString());
    if (p.role === 'anon') writeFileSync('output/anon-key.txt', t);
    if (p.role === 'service_role') writeFileSync('output/SERVICE-ROLE-LEAK.txt', t);
  } catch {}
}
await browser.close();
