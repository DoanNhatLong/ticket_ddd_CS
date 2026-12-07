// Opens a visible (headed) Chromium window and keeps it open until the window is closed.
// Usage: node scripts/open-browser.js [url]
import { chromium } from 'playwright';

const url = process.argv[2] ?? 'https://playwright.dev';

const browser = await chromium.launch({ headless: false });
const context = await browser.newContext({ viewport: null });
const page = await context.newPage();

await page.goto(url);
console.log(`Opened: ${await page.title()} (${page.url()})`);
console.log('Close the browser window to end the script.');

// Exit once the user closes the window.
browser.on('disconnected', () => process.exit(0));
page.on('close', () => browser.close());
