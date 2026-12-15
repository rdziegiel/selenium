// Dopisuje do pliku Markdown podsumowanie testów: tabelę z liczbami, listę testów, które nie przeszły
// (z początkiem komunikatu błędu), a dla Playwrighta także testy, które przeszły dopiero po ponowieniu.
// Bez zależności — wystarczy Node.js. Używane przez oba workflowy i scripts/ci-local.ps1.
//
// Użycie: node scripts/test-summary.js <results.trx | results.json> <summary.md>
//   .trx   wyniki C# (`dotnet test --logger trx`)
//   .json  wyniki TypeScript (reporter `json` Playwrighta)
// Brak pliku z wynikami (np. błąd kompilacji) nie jest błędem skryptu: podsumowanie mówi wtedy "no results".
const fs = require('fs');
const path = require('path');

const MAX_ERROR_LINES = 6;
const MAX_ERROR_CHARS = 500;

const [, , resultsPath, outPath] = process.argv;
if (!resultsPath || !outPath) {
  console.error('Usage: node test-summary.js <results.trx | results.json> <summary.md>');
  process.exit(2);
}

// Nazwy testów i komunikaty mogą zawierać znaki Markdown i HTML; encje pokazują je dosłownie.
const esc = s => String(s).replace(/[\\`*_{}[\]|#~<>&]/g, c => `&#${c.charCodeAt(0)};`);

/** Początek komunikatu w jednej komórce tabeli: bez kolorów terminala i pustych wierszy. */
function shortError(message) {
  const lines = (message || '').replace(/\u001b\[[0-9;]*m/g, '').split(/\r?\n/).map(l => l.trim()).filter(Boolean);
  let text = lines.slice(0, MAX_ERROR_LINES).join('\n');
  const cut = lines.length > MAX_ERROR_LINES || text.length > MAX_ERROR_CHARS;
  text = text.slice(0, MAX_ERROR_CHARS);
  return text ? esc(text).replace(/\n/g, '<br>') + (cut ? ' …' : '') : '(no message)';
}

function fromTrx(file) {
  const { results } = require('./trx').readTrx(file); // tylko tutaj: workflow TS nie zależy od trx.js
  const passed = results.filter(r => r.outcome === 'Passed');
  const notRun = results.filter(r => r.outcome === 'NotExecuted');
  // Pozostałe wyniki (Failed, Error, Timeout, Aborted) to porażki.
  const failed = results.filter(r => !['Passed', 'NotExecuted'].includes(r.outcome));
  return {
    counts: [['Passed', passed.length], ['Failed', failed.length], ['Not run (Ignore/Explicit)', notRun.length], ['Total', results.length]],
    failed: failed.map(r => ({ name: `${r.cls}.${r.name}`, error: r.msg })),
    flaky: [],
    errors: [],
  };
}

function fromPlaywright(file) {
  const report = JSON.parse(fs.readFileSync(file, 'utf8'));
  const tests = [];
  const visit = (suite, parents) => {
    for (const spec of suite.specs || []) {
      for (const test of spec.tests) {
        const firstFailure = test.results.find(r => r.errors && r.errors.length > 0);
        tests.push({
          name: [`[${test.projectName}] ${spec.file}:${spec.line}`, ...parents, spec.title].join(' › '),
          status: test.status,
          error: firstFailure ? firstFailure.errors[0].message : '',
        });
      }
    }
    for (const child of suite.suites || []) visit(child, [...parents, child.title]);
  };
  for (const suite of report.suites) visit(suite, []); // najwyższy poziom to pliki, ich nazwa jest już w spec.file

  const byStatus = status => tests.filter(t => t.status === status);
  return {
    counts: [
      ['Passed', byStatus('expected').length], ['Failed', byStatus('unexpected').length],
      ['Flaky (passed on retry)', byStatus('flaky').length], ['Skipped / did not run', byStatus('skipped').length],
      ['Total', tests.length],
    ],
    failed: byStatus('unexpected'),
    flaky: byStatus('flaky'),
    errors: (report.errors || []).map(e => e.message), // błędy spoza testów, np. wyjątek przy wczytywaniu pliku
  };
}

const isTrx = path.extname(resultsPath).toLowerCase() === '.trx';
const title = isTrx ? 'C# tests' : 'TypeScript tests';
const lines = [`### ${title}`, ''];

const table = (heading, tests) => {
  if (tests.length === 0) return;
  lines.push('', `#### ${heading} (${tests.length})`, '', '| Test | Error |', '|---|---|',
    ...tests.map(t => `| ${esc(t.name)} | ${shortError(t.error)} |`));
};

if (!fs.existsSync(resultsPath)) {
  lines.push('No results: tests did not run, see the failed step above.');
} else {
  const { counts, failed, flaky, errors } = isTrx ? fromTrx(resultsPath) : fromPlaywright(resultsPath);
  lines.push(`| ${counts.map(c => c[0]).join(' | ')} |`, `|${counts.map(() => '---:').join('|')}|`, `| ${counts.map(c => c[1]).join(' | ')} |`);
  table('Failed tests', failed);
  table('Flaky tests: passed on retry', flaky);
  if (errors.length > 0) lines.push('', `#### Errors outside tests (${errors.length})`, '', ...errors.map(e => `- ${shortError(e)}`));
}

fs.appendFileSync(outPath, `\n${lines.join('\n')}\n`, 'utf8');
console.log(`OK: summary of "${title}" -> ${outPath}`);
