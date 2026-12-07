// Logs in to a site using stored credentials, records all network traffic during and
// after login, saves the authenticated storage state, and dumps a report for security review.
// Usage: node scripts/login-inspect.js <siteKey> [waitMs]
import { chromium } from 'playwright';
import { mkdirSync, writeFileSync, readFileSync } from 'node:fs';

const siteKey = process.argv[2] ?? 'xuong.io';
const waitMs = Number(process.argv[3] ?? 6000);

const creds = JSON.parse(readFileSync('.auth/credentials.local.json', 'utf8'))[siteKey];
if (!creds) {
  console.error(`No credentials for "${siteKey}"`);
  process.exit(1);
}

const requests = [];
const browser = await chromium.launch({ headless: false });
const context = await browser.newContext({ viewport: null });
const page = await context.newPage();

async function record(res) {
  const req = res.request();
  const h = res.headers();
  const entry = {
    method: req.method(),
    url: req.url(),
    type: req.resourceType(),
    status: res.status(),
    contentType: (h['content-type'] ?? '').split(';')[0],
    setCookie: h['set-cookie'] ? '<present>' : '',
    cors: h['access-control-allow-origin'] ?? '',
  };
  if (['xhr', 'fetch'].includes(entry.type) || entry.contentType.includes('json')) {
    try { entry.postData = req.postData()?.slice(0, 400) ?? null; } catch {}
    try { entry.bodyPreview = (await res.text()).slice(0, 2000); } catch { entry.bodyPreview = '<unavailable>'; }
  }
  requests.push(entry);
}
page.on('response', (res) => record(res).catch(() => {}));

// 1. Load login page.
await page.goto(creds.url, { waitUntil: 'domcontentloaded' });
await page.waitForTimeout(1500);

// 2. Fill and submit.
await page.fill('input[name="email"], input[type="email"]', creds.username);
await page.fill('input[name="password"], input[type="password"]', creds.password);
const beforeLoginCount = requests.length;
await Promise.all([
  page.waitForLoadState('networkidle').catch(() => {}),
  page.click('button[type="submit"]'),
]);
await page.waitForTimeout(waitMs);

const afterUrl = page.url();
const loggedIn = !/\/login/.test(afterUrl);
console.log(`After submit: ${afterUrl} -> loggedIn=${loggedIn}`);

// 3. If logged in, browse a bit to trigger data-loading requests.
if (loggedIn) {
  await page.evaluate(async () => {
    for (let y = 0; y < document.body.scrollHeight; y += 700) { window.scrollTo(0, y); await new Promise((r) => setTimeout(r, 250)); }
  });
  await page.waitForTimeout(3000);
}

// 4. Collect cookies / storage for security review.
const cookies = await context.cookies();
const storage = await page.evaluate(() => ({
  localStorage: Object.fromEntries(Object.entries(localStorage)),
  sessionStorage: Object.fromEntries(Object.entries(sessionStorage)),
}));

mkdirSync('.auth', { recursive: true });
await context.storageState({ path: `.auth/${siteKey}.state.json` });

mkdirSync('output', { recursive: true });
const apiCalls = requests.filter((r) => ['xhr', 'fetch'].includes(r.type) || r.contentType.includes('json'));
const report = {
  siteKey,
  loginUrl: creds.url,
  landedAfterLogin: afterUrl,
  loggedIn,
  hosts: [...new Set(requests.map((r) => { try { return new URL(r.url).host; } catch { return r.url; } }))],
  cookies: cookies.map((c) => ({ name: c.name, domain: c.domain, httpOnly: c.httpOnly, secure: c.secure, sameSite: c.sameSite, expires: c.expires })),
  storageKeys: { localStorage: Object.keys(storage.localStorage), sessionStorage: Object.keys(storage.sessionStorage) },
  storageValues: storage,
  apiCallCount: apiCalls.length,
  apiCalls,
  allRequests: requests,
};
writeFileSync(`output/login-${siteKey}.json`, JSON.stringify(report, null, 2));
await page.screenshot({ path: `output/login-${siteKey}.png`, fullPage: false });
console.log(`Report: output/login-${siteKey}.json  (${requests.length} requests, ${apiCalls.length} api)`);

await browser.close();
