// Probes a list of paths with an authenticated student session vs. no session,
// to detect vertical privilege escalation (student reaching admin/teacher routes).
// Usage: node scripts/probe-roles.js
import { chromium } from 'playwright';
import { readFileSync } from 'node:fs';

const origin = 'https://www.xuongxventure.io.vn';
const adminNav = ['overview','students','classes','reviews','assignments','archive','commissions','settings','redemptions','store','crew','flashcards','deep','mail','tests','speaking','fullTests','roadmaps','live'];
const prefixes = ['/admin', '/teacher', '/staff', '/bridge', '/dashboard', ''];
const paths = new Set(['/admin','/teacher','/staff','/dashboard','/bridge','/admin/overview','/admin/students','/admin/settings','/admin/classes','/admin/reviews','/admin/redemptions','/teacher/reviews','/teacher/students']);
for (const p of prefixes) for (const n of adminNav) paths.add(`${p}/${n}`.replace('//','/'));

const browser = await chromium.launch({ headless: true });

// Authenticated-as-student context.
const ctxStudent = await browser.newContext({ storageState: '.auth/xuong.io.state.json' });
const stu = await ctxStudent.newPage();
// Anonymous context.
const ctxAnon = await browser.newContext();
const anon = await ctxAnon.newPage();

async function probe(page, path) {
  try {
    const res = await page.goto(origin + path, { waitUntil: 'domcontentloaded', timeout: 15000 });
    const status = res.status();
    const finalUrl = page.url();
    const title = await page.title().catch(() => '');
    return { status, finalUrl, title };
  } catch (e) { return { status: 'ERR', finalUrl: '', title: String(e).slice(0,40) }; }
}

const results = [];
for (const path of [...paths].sort()) {
  const s = await probe(stu, path);
  results.push({ path, status: s.status, landed: s.finalUrl.replace(origin,''), title: s.title });
}

console.log('PATH'.padEnd(26), 'STUD_STATUS', 'LANDED_ON', 'TITLE');
for (const r of results) {
  // Flag anything a student can actually open (not bounced to /login or /pets).
  const bounced = /\/login/.test(r.landed) || r.landed === '/pets' || r.landed === '/';
  const flag = (r.status === 200 && !bounced) ? '  <<< STUDENT CAN OPEN' : '';
  console.log(r.path.padEnd(26), String(r.status).padEnd(11), (r.landed||'-').padEnd(22), (r.title||'').slice(0,30) + flag);
}
await browser.close();
