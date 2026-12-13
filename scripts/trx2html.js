// Zamienia wynik testów C# (plik TRX z `dotnet test --logger trx`) na samodzielną stronę HTML:
// kafelki Passed/Failed/Not run/Total, testy pogrupowane według klas, komunikaty błędów i stack trace.
// Bez zależności — wystarczy Node.js. Używane przez scripts/ci-local.ps1 i .github/workflows/ui-tests.yml.
//
// Użycie: node scripts/trx2html.js <results.trx> <report.html> [opis przebiegu]
const fs = require('fs');
const path = require('path');
const [, , trxPath, outPath, runLabel] = process.argv;
if (!trxPath || !outPath) {
  console.error('Usage: node trx2html.js <results.trx> <report.html> [run label]');
  process.exit(2);
}
const xml = fs.readFileSync(trxPath, 'utf8');

const unesc = s => (s || '').replace(/&quot;/g, '"').replace(/&apos;/g, "'").replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&amp;/g, '&');
const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
const attr = (tag, name) => { const m = tag.match(new RegExp(`\\s${name}="([^"]*)"`)); return m ? unesc(m[1]) : ''; };

// testId -> class name
const classOf = {};
for (const m of xml.matchAll(/<UnitTest [^>]*id="([^"]+)"[\s\S]*?<TestMethod [^>]*className="([^"]+)"/g)) {
  classOf[m[1]] = m[2].split('.').pop();
}

const results = [];
for (const m of xml.matchAll(/<UnitTestResult ([^>]*?)(\/>|>([\s\S]*?)<\/UnitTestResult>)/g)) {
  const tag = ' ' + m[1];
  const body = m[3] || '';
  const msg = (body.match(/<Message>([\s\S]*?)<\/Message>/) || [])[1] || '';
  const stack = (body.match(/<StackTrace>([\s\S]*?)<\/StackTrace>/) || [])[1] || '';
  const dur = attr(tag, 'duration');
  const [h, mi, s] = dur ? dur.split(':') : ['0', '0', '0'];
  const sec = (+h) * 3600 + (+mi) * 60 + parseFloat(s);
  results.push({
    name: attr(tag, 'testName'),
    cls: classOf[attr(tag, 'testId')] || '?',
    outcome: attr(tag, 'outcome'),
    sec,
    msg: unesc(msg).trim(),
    stack: unesc(stack).trim(),
  });
}

const times = xml.match(/<Times [^>]*>/)[0];
const start = new Date(attr(times, 'start')), finish = new Date(attr(times, 'finish'));
const count = o => results.filter(r => r.outcome === o).length;
const passed = count('Passed'), failed = count('Failed'), notRun = results.length - passed - failed;
const label = { Passed: 'Passed', Failed: 'Failed', NotExecuted: 'Not run' };
const order = { Failed: 0, NotExecuted: 1, Passed: 2 };

const byClass = {};
for (const r of results) (byClass[r.cls] ||= []).push(r);
const classes = Object.keys(byClass).sort();

const rows = cls => byClass[cls]
  .sort((a, b) => (order[a.outcome] ?? 1) - (order[b.outcome] ?? 1) || a.name.localeCompare(b.name))
  .map(r => `<tr class="${r.outcome}"><td><span class="badge ${r.outcome}">${label[r.outcome] || r.outcome}</span></td>
<td>${esc(r.name)}${r.msg ? `<div class="msg">${esc(r.msg)}</div>` : ''}${r.stack ? `<details><summary>Stack trace</summary><pre>${esc(r.stack)}</pre></details>` : ''}</td>
<td class="num">${r.sec.toFixed(2)} s</td></tr>`).join('\n');

const sections = classes.map(cls => {
  const list = byClass[cls];
  const f = list.filter(r => r.outcome === 'Failed').length;
  const p = list.filter(r => r.outcome === 'Passed').length;
  return `<details class="cls" ${f ? 'open' : ''}><summary><b>${esc(cls)}</b>
<span class="mini">${p} passed${f ? `, <span class="red">${f} failed</span>` : ''}${list.length - p - f ? `, ${list.length - p - f} not run` : ''}</span></summary>
<table><thead><tr><th>Status</th><th>Test</th><th class="num">Czas</th></tr></thead><tbody>${rows(cls)}</tbody></table></details>`;
}).join('\n');

const html = `<!DOCTYPE html><html lang="pl"><head><meta charset="utf-8"><title>Raport testów C#</title>
<style>
body{font-family:Segoe UI,system-ui,sans-serif;margin:0;background:#f6f7f9;color:#1f2328}
header{background:#1f2328;color:#fff;padding:20px 32px}
header h1{margin:0 0 4px;font-size:22px} header p{margin:0;opacity:.75;font-size:14px}
main{max-width:1100px;margin:24px auto;padding:0 24px}
.tiles{display:flex;gap:12px;margin-bottom:20px}
.tile{flex:1;background:#fff;border-radius:8px;padding:14px 18px;box-shadow:0 1px 2px rgba(0,0,0,.08)}
.tile .v{font-size:28px;font-weight:600} .tile .l{font-size:13px;color:#59636e}
.ok .v{color:#1a7f37} .bad .v{color:#cf222e} .skip .v{color:#9a6700}
details.cls{background:#fff;border-radius:8px;margin-bottom:10px;box-shadow:0 1px 2px rgba(0,0,0,.08)}
details.cls>summary{padding:12px 16px;cursor:pointer;font-size:15px}
.mini{color:#59636e;font-size:13px;margin-left:8px} .red{color:#cf222e}
table{width:100%;border-collapse:collapse;font-size:14px}
th,td{text-align:left;padding:7px 16px;border-top:1px solid #eaeef2;vertical-align:top}
th{color:#59636e;font-weight:600;font-size:12px} .num{text-align:right;white-space:nowrap}
.badge{font-size:12px;padding:2px 8px;border-radius:10px;font-weight:600;white-space:nowrap}
.badge.Passed{background:#dafbe1;color:#1a7f37} .badge.Failed{background:#ffebe9;color:#cf222e} .badge.NotExecuted{background:#fff8c5;color:#9a6700}
.msg{color:#59636e;font-size:13px;margin-top:4px;white-space:pre-wrap}
pre{font-size:12px;background:#f6f8fa;padding:8px;overflow:auto}
</style></head><body>
<header><h1>Raport testów C#</h1>
<p>${esc(runLabel || path.basename(trxPath))} · start ${start.toLocaleString('pl-PL')} · czas ${((finish - start) / 1000).toFixed(1)} s</p></header>
<main>
<div class="tiles">
<div class="tile ok"><div class="v">${passed}</div><div class="l">Passed</div></div>
<div class="tile bad"><div class="v">${failed}</div><div class="l">Failed</div></div>
<div class="tile skip"><div class="v">${notRun}</div><div class="l">Not run (Ignore / Explicit)</div></div>
<div class="tile"><div class="v">${results.length}</div><div class="l">Total</div></div>
</div>
${sections}
</main></body></html>`;

fs.writeFileSync(outPath, html);
console.log(`OK: ${results.length} tests (${passed} passed, ${failed} failed, ${notRun} not run) -> ${outPath}`);
