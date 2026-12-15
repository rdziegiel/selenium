// Odczyt pliku TRX (`dotnet test --logger trx`). Wspólny dla trx2html.js i test-summary.js, bez zależności.
const fs = require('fs');

const unesc = s => (s || '')
  .replace(/&#x([0-9a-f]+);/gi, (_, hex) => String.fromCodePoint(parseInt(hex, 16)))
  .replace(/&#(\d+);/g, (_, dec) => String.fromCodePoint(+dec))
  .replace(/&quot;/g, '"').replace(/&apos;/g, "'").replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&amp;/g, '&');
const attr = (tag, name) => { const m = tag.match(new RegExp(`\\s${name}="([^"]*)"`)); return m ? unesc(m[1]) : ''; };

/** Zwraca wyniki testów (name, cls, outcome, sec, msg, stack) oraz czas startu i końca przebiegu. */
function readTrx(trxPath) {
  const xml = fs.readFileSync(trxPath, 'utf8');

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
  return { results, start: new Date(attr(times, 'start')), finish: new Date(attr(times, 'finish')) };
}

module.exports = { readTrx };
