// Independent, offline worker processes for the fictional settings exercise.
import { readFileSync, writeFileSync } from 'node:fs';
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';

const { role, item, repair, checks } = JSON.parse(readFileSync(0, 'utf8'));
const started = new Date().toISOString();
const settings = JSON.parse(readFileSync('limits.json'));
const first = item === 'F1';
if (role === 'implement') {
  // The first submission deliberately omits the negative input guard.
  if (first) Object.assign(settings, { limit: 10, rejectNegative: repair });
  else settings.limit = 20;
  writeFileSync('limits.json', JSON.stringify(settings));
}
const allowed = n => n <= settings.limit && (!settings.rejectNegative || n >= 0);
const findings = [];
const receipts = [];
for (const check of checks) {
  const expected = first ? 10 : 20;
  if (check === 'review') {
    assert.equal(settings.limit, expected);
    if (!settings.rejectNegative) findings.push({ id: 'negative', observation: 'Negative quantities pass' });
  } else if (check === 'negative') {
    assert(!allowed(-1) && !allowed(expected + 1));
  } else if (check === 'positive' || check === 'unit') {
    assert(allowed(0) && allowed(expected));
  } else {
    assert.deepEqual(settings, { limit: expected, rejectNegative: true });
  }
  receipts.push({ id: check, start: started, end: new Date().toISOString(), passed: 1, skipped: 0, failed: 0,
    exit: 0, environment: 'fresh fictional Node process ' + process.version, command: 'worker.mjs ' + check,
    observation: JSON.stringify(settings) });
}
console.log(JSON.stringify({ session: randomUUID(), checks: receipts, findings,
  dispositions: repair ? [{ id: 'negative', resolution: 'Enabled negative guard' }] : [] }));
