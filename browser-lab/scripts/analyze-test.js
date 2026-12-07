// READ-ONLY analysis of the vocab test page. Loads it, captures how questions arrive
// and whether the answer key is sent to the browser. Does NOT answer or submit anything.
import { chromium } from 'playwright';
import { writeFileSync, readFileSync, mkdirSync } from 'node:fs';

const O = 'https://www.xuongxventure.io.vn';
const url = O + '/roadmap/1abfb9ea-51a5-4c0f-8ad2-71427b561584/test/vocab';

const browser = await chromium.launch({ headless: true });
const context = await browser.newContext({ storageState: '.auth/xuong.io.state.json' });
const page = await context.newPage();

const net = [];
page.on('response', async (res) => {
  const ct = res.headers()['content-type'] || '';
  if (ct.includes('x-component') || ct.includes('json')) {
    try { net.push({ url: res.url(), ct, body: await res.text() }); } catch {}
  }
});
const jsBodies = [];
page.on('response', async (res) => {
  if (res.request().resourceType() === 'script') { try { jsBodies.push(await res.text()); } catch {} }
});

await page.goto(url, { waitUntil: 'networkidle' });
await page.waitForTimeout(3000);

mkdirSync('output', { recursive: true });
writeFileSync('output/test-vocab-payloads.txt', net.map((n) => '\n===== ' + n.url + '\n' + n.body).join('\n'));
writeFileSync('output/test-vocab-js.txt', jsBodies.join('\n/*---*/\n'));

// What the user sees: question text + options, and any submit button.
const dom = await page.evaluate(() => {
  const btns = [...document.querySelectorAll('button')].map((b) => (b.innerText || '').trim()).filter(Boolean);
  const inputs = document.querySelectorAll('input,textarea,select,[role="radio"],[role="checkbox"]').length;
  const h = document.querySelector('h1,h2')?.innerText || '';
  return { heading: h, buttons: btns.slice(0, 20), inputCount: inputs, bodyLen: document.body.innerText.length };
});

const all = net.map((n) => n.body).join('\n');
const answerKey = [...new Set((all.match(/"(correct|answer|isCorrect|correctAnswer|correctIndex|correctOption|solution|answerKey|expected)[a-zA-Z]*"/gi) || []))];
const qFields = [...new Set((all.match(/"(question|options?|choices?|prompt|word|meaning|term|definition|questions?|items?)"/gi) || []))];
// Submit action names anywhere in JS.
const actions = [...new Set((jsBodies.join('\n').match(/createServerReference\)\("[0-9a-f]+",[^,]+,[^,]+,[^,]+,"([^"]+)"/g) || []).map((x) => x.replace(/.*,"/, '').replace(/"$/, '')))];
// Grading hints in JS: does client compute score/correctness?
const gradingHints = [...new Set((jsBodies.join('\n').match(/(score|isCorrect|correct|grade|percent|passed|100|allCorrect)[A-Za-z]{0,10}/gi) || []))].slice(0, 30);

console.log('HEADING:', dom.heading);
console.log('BUTTONS:', dom.buttons.join(' | '));
console.log('INPUT/CHOICE COUNT:', dom.inputCount, '| body text len:', dom.bodyLen);
console.log('PAYLOAD question fields:', qFields.join(', ') || '(none)');
console.log('PAYLOAD answer-key fields (DANGER if present):', answerKey.join(', ') || '(none)');
console.log('SUBMIT/server actions in JS:', actions.join(', ') || '(none)');
console.log('client grading hints:', gradingHints.join(', '));
await browser.close();
