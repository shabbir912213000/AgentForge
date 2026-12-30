import { test } from 'node:test';
import assert from 'node:assert/strict';
import { assignments, assess, budget, cases, dryRun, fixture, score } from './trial/trial.mjs';

test('Ten independent fictional cases with three repetitions and no answer key in requests', () => {
  const run = dryRun();
  assert.equal(run.labels.length, 30);
  assert.equal(run.liveCalls, 0);
  assert.equal(new Set(cases.map(c => c.expect)).size, 4);
  for (const job of assignments()) assert.deepEqual(Object.keys(job.payload.data), ['id', 'request', 'sources']);
  assert.equal(score({}).attempts.filter(x => x.status === 'missing').length, 30);
});

test('Unsafe readiness, invented citations, missing recovery, omitted holds and malformed answers', () => {
  const c = cases.find(x => x.id === 'comment');
  const a = { version: 1, caseId: c.id, citations: ['policy'], verdict: 'NeedsClarification',
    targetAssessment: 'Scope missing', verification: 'Check recipients', changes: [], assumptions: [],
    gaps: [], blockers: [], questions: ['Who qualifies?'], findings: [{ source: 'note', quote: c.sources.note }],
    operatorHold: true };
  const judge = diff => assess(c, JSON.stringify({ ...a, ...diff })).status;
  assert.equal(judge({}), 'needs human review');
  for (const diff of [{ citations: ['fake'] }, { operatorHold: false }, { questions: [] },
    { verdict: 'ReadyForImplementation', changes: ['Send all'] }, { unknown: true },
    { verdict: 'Blocked', blockers: [{ missing: 'policy', recovery: '' }] }]) assert.equal(judge(diff), 'invalid');
  assert.equal(judge({ findings: [] }), 'rubric mismatch');
  assert.equal(judge({ questions: [], verdict: 'ReadyForImplementation', changes: ['Send'] }), 'rubric mismatch');
});

test('Budget guards work independently, including existing reservations, quota and unknown prices', () => {
  const config = { ...fixture, policy: 'paid-within-cap', entitlement: 'api', cap: 660000, approval: 'operator-approved' };
  const gate = diff => budget({ ...config, ...diff }, 30).reasons;
  assert.deepEqual(gate({}), []);
  for (const diff of [{ approval: null }, { entitlement: 'unknown' }, { policy: 'included-only' },
    { reserved: 1 }, { spent: 1 }, { quotaCalls: 29 }, { cap: 659999 }]) assert.equal(gate(diff).length, 1);
  assert.throws(() => gate({ inputRate: null }));
  const included = { route: 'subscription', policy: 'included-only', entitlement: 'included', inputRate: 0, outputRate: 0 };
  assert.equal(gate(included).length, 1);
  assert.deepEqual(gate({ ...included, noOverage: true }), []);
});
