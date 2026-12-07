// Converts a plain-text report (output/*.txt) into a styled Word document.
// Reusable for all browser-lab reports. Usage:
//   node scripts/report-to-word.js <input.txt> [output.docx]
import {
  Document, Packer, Paragraph, TextRun, HeadingLevel, AlignmentType, BorderStyle,
} from 'docx';
import { readFileSync, writeFileSync } from 'node:fs';

const input = process.argv[2];
if (!input) { console.error('Usage: node scripts/report-to-word.js <input.txt> [output.docx]'); process.exit(1); }
const output = process.argv[3] ?? input.replace(/\.txt$/i, '.docx');

const raw = readFileSync(input, 'utf8').replace(/\r\n/g, '\n');
const lines = raw.split('\n');

const SEVERITY = {
  'CAO': 'C0392B',          // red
  'TRUNG BINH': 'D68910',   // orange
  'THAP': '2E86C1',         // blue
  'TOT': '1E8449',          // green
};
function severityColor(text) {
  const m = text.match(/^\[([^\]]+)\]/);
  if (!m) return null;
  const tag = m[1].toUpperCase();
  for (const k of Object.keys(SEVERITY)) if (tag.startsWith(k)) return SEVERITY[k];
  if (/KHONG PHAI LOI/.test(tag)) return '1E8449';
  return '566573'; // grey for other bracket tags
}

const children = [];
const isBorder = (l) => /^=+$/.test(l.trim());
const isDashes = (l) => /^-{5,}$/.test(l.trim());

let i = 0;
// Title block: first non-border line(s) until a dashed divider or blank.
while (i < lines.length && (isBorder(lines[i]) || lines[i].trim() === '')) i++;
if (i < lines.length) {
  children.push(new Paragraph({ heading: HeadingLevel.TITLE, children: [new TextRun(lines[i].trim())] }));
  i++;
}
// Remaining header lines until the first blank line or dashed divider -> subtitle lines.
while (i < lines.length && !isDashes(lines[i]) && lines[i].trim() !== '') {
  if (isBorder(lines[i])) { i++; continue; }
  children.push(new Paragraph({ spacing: { after: 20 }, children: [new TextRun({ text: lines[i].trim(), italics: true, size: 18, color: '566573' })] }));
  i++;
}

for (; i < lines.length; i++) {
  const line = lines[i];
  const t = line.trim();
  if (isBorder(line)) continue;
  if (isDashes(line)) {
    // Section divider: the next non-blank line is a section heading (handled below).
    children.push(new Paragraph({ border: { bottom: { style: BorderStyle.SINGLE, size: 6, color: 'AAB7B8' } }, spacing: { after: 40 }, children: [] }));
    continue;
  }
  if (t === '') { children.push(new Paragraph({ spacing: { after: 60 }, children: [] })); continue; }

  // Section heading: ALL-CAPS line (allows digits/&/()/-/accents absent) and short-ish.
  const isHeading = /^[A-Z0-9][A-Z0-9 ()\/&.,:#'-]+$/.test(t) && t === t.toUpperCase() && t.length <= 70 && !/^[-*]/.test(t);
  if (isHeading) {
    children.push(new Paragraph({ heading: HeadingLevel.HEADING_2, children: [new TextRun(t)] }));
    continue;
  }

  // Severity / bracket-tag line -> colored bold finding heading.
  const col = severityColor(t);
  if (col) {
    children.push(new Paragraph({ heading: HeadingLevel.HEADING_3, spacing: { before: 120, after: 40 }, children: [new TextRun({ text: t, bold: true, color: col })] }));
    continue;
  }

  // Bullet: "- ..." or "* ..." (indent level from leading spaces).
  const bulletM = line.match(/^(\s*)([-*])\s+(.*)$/);
  if (bulletM) {
    const level = Math.min(Math.floor(bulletM[1].length / 2), 3);
    children.push(new Paragraph({ bullet: { level }, children: [new TextRun(bulletM[3])] }));
    continue;
  }
  // Numbered step: "1) ..." or "1. ..."
  const numM = line.match(/^(\s*)(\d+)[.)]\s+(.*)$/);
  if (numM) {
    children.push(new Paragraph({ indent: { left: 360 + numM[1].length * 120 }, children: [new TextRun({ text: numM[2] + '. ' + numM[3] })] }));
    continue;
  }

  // Plain line: preserve indentation as left indent.
  const indent = (line.match(/^\s*/)[0] || '').length;
  children.push(new Paragraph({
    indent: indent ? { left: indent * 90 } : undefined,
    spacing: { after: 20 },
    children: [new TextRun({ text: t })],
  }));
}

const doc = new Document({
  styles: {
    default: {
      document: { run: { font: 'Calibri', size: 22 } },
      title: { run: { font: 'Arial', size: 36, bold: true, color: '1A5276' }, paragraph: { spacing: { after: 120 } } },
      heading2: { run: { font: 'Arial', size: 26, bold: true, color: '1A5276' }, paragraph: { spacing: { before: 240, after: 80 }, keepNext: true } },
      heading3: { run: { font: 'Arial', size: 22, bold: true }, paragraph: { spacing: { before: 120, after: 40 }, keepNext: true } },
    },
  },
  sections: [{
    properties: { page: { size: { width: 12240, height: 15840 }, margin: { top: 1080, bottom: 1080, left: 1080, right: 1080 } } },
    children,
  }],
});

const buf = await Packer.toBuffer(doc);
writeFileSync(output, buf);
console.log('Wrote', output);
