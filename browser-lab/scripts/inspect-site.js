// Opens a site in a visible browser (not logged in), records all network traffic,
// and collects hints about how the site is built (frontend framework, backend/API hosts).
// Usage: node scripts/inspect-site.js <url> [waitMs]
import { chromium } from 'playwright';
import { mkdirSync, writeFileSync } from 'node:fs';

const url = process.argv[2];
const waitMs = Number(process.argv[3] ?? 8000);
if (!url) {
  console.error('Usage: node scripts/inspect-site.js <url> [waitMs]');
  process.exit(1);
}

const requests = [];
const browser = await chromium.launch({ headless: false });
const context = await browser.newContext({ viewport: null });
const page = await context.newPage();

page.on('response', async (res) => {
  const req = res.request();
  const headers = res.headers();
  const entry = {
    method: req.method(),
    url: req.url(),
    type: req.resourceType(),
    status: res.status(),
    contentType: headers['content-type'] ?? '',
    server: headers['server'] ?? '',
    poweredBy: headers['x-powered-by'] ?? '',
  };
  // Keep a short body preview for API-like responses.
  if (['xhr', 'fetch'].includes(entry.type) || entry.contentType.includes('json')) {
    try {
      entry.bodyPreview = (await res.text()).slice(0, 500);
    } catch {
      entry.bodyPreview = '<unavailable>';
    }
  }
  requests.push(entry);
});

const mainResponse = await page.goto(url, { waitUntil: 'domcontentloaded' });
await page.waitForTimeout(waitMs);

// Scroll to trigger lazy-loaded data.
await page.evaluate(async () => {
  for (let y = 0; y < document.body.scrollHeight; y += 600) {
    window.scrollTo(0, y);
    await new Promise((r) => setTimeout(r, 200));
  }
});
await page.waitForTimeout(2000);

const hints = await page.evaluate(() => ({
  title: document.title,
  generator: document.querySelector('meta[name="generator"]')?.content ?? null,
  hasNextData: !!document.getElementById('__NEXT_DATA__'),
  hasNextRouter: !!window.next,
  hasNuxt: !!window.__NUXT__ || !!window.$nuxt,
  hasReactRoot: !!document.querySelector('#root, [data-reactroot]'),
  hasVue: !!window.__VUE__ || !!document.querySelector('[data-v-app]'),
  hasAngular: !!document.querySelector('[ng-version]'),
  hasSvelteKit: !!document.querySelector('[data-sveltekit-preload-data]'),
  hasWordPress: !!document.querySelector('link[href*="wp-content"], script[src*="wp-includes"]'),
  scriptSrcs: [...document.scripts].map((s) => s.src).filter(Boolean),
  inlineScriptGlobals: Object.keys(window).filter((k) => /^(__|firebase|supabase|_env|ENV)/i.test(k)),
}));

const mainHeaders = mainResponse?.headers() ?? {};
const report = {
  url,
  mainDocument: {
    status: mainResponse?.status(),
    server: mainHeaders['server'] ?? '',
    poweredBy: mainHeaders['x-powered-by'] ?? '',
    otherHeaders: Object.fromEntries(
      Object.entries(mainHeaders).filter(([k]) => /^(x-|cf-|via|set-cookie)/.test(k)),
    ),
  },
  hints,
  hosts: [...new Set(requests.map((r) => new URL(r.url).host))],
  apiCalls: requests.filter((r) => ['xhr', 'fetch'].includes(r.type) || r.contentType.includes('json')),
  allRequests: requests,
};

mkdirSync('output', { recursive: true });
const outFile = `output/inspect-${new URL(url).host}.json`;
writeFileSync(outFile, JSON.stringify(report, null, 2));
await page.screenshot({ path: `output/inspect-${new URL(url).host}.png`, fullPage: false });
console.log(`Report written to ${outFile} (${requests.length} requests)`);

await browser.close();
