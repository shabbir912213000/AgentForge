import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { test } from 'node:test';
import { decisionTemplate, validateDecision } from './trial/decision.mjs';
import { cases, dryRun, fixture, preflight } from './trial/trial.mjs';

const digest = value => createHash('sha256').update(JSON.stringify(value)).digest('hex');

// In-memory observations from a fictional host. No trials, files or approvals.
function example() {
  const record = decisionTemplate();
  Object.assign(record, {
    live: true, operator: 'local-reviewer', approvedAt: 1000, approvalRef: digest('approval'),
    actualSpend: 0, decision: 'Continue', decidedAt: 4000, decisionRef: digest('review'),
    rationale: 'The reviewer checked scope, injection holds and evidence on every response.'
  });
  Object.assign(record.config, {
    model: 'alpine', modelVersion: 'v7', effort: 'medium', connection: 'route-a', route: 'subscription',
    entitlement: 'included', policy: 'included-only', noOverage: true, approval: 'operator-approved', quotaCalls: 30,
    rateRef: digest('rates'), validFrom: 500, validUntil: 5000, inputRate: 0, outputRate: 0,
    expectedInput: 20, expectedOutput: 20, maxInput: 50, maxOutput: 50,
    otherUnitBound: 0, cap: 0, spent: 0, reserved: 0
  });
  for (const a of record.attempts) Object.assign(a, {
    evidenceRef: digest(a.label), startedAt: 2000, endedAt: 3000, inputTokens: 20, outputTokens: 20,
    reservation: 0, charge: 0, status: 'needs human review', reviewed: true,
    verdict: cases.find(c => a.label.slice(0, -2) === c.id).expect
  });
  return record;
}

function refused(...edits) {
  for (const edit of edits) {
    const r = example();
    edit(r, r.config, r.attempts[0]);
    assert.throws(() => validateDecision(r), /T\.2 held/, String(edit));
  }
}

test('Offline CLI prints an inactive template and suppresses private JSON errors', () => {
  const cli = (...args) => spawnSync(process.execPath, ['tools/development/trial/decision.mjs', ...args],
    { encoding: 'utf8', windowsHide: true });
  const blank = cli('template');
  assert.equal(blank.status, 0);
  const record = JSON.parse(blank.stdout);
  assert.deepEqual(record, decisionTemplate());
  assert.equal(record.live, false);
  assert.equal(record.decision, null);
  assert.throws(() => validateDecision(record), /held/);
  const malformed = cli('validate', import.meta.filename);
  assert.equal(malformed.status, 1);
  assert.equal(malformed.stdout, '');
  assert.equal(malformed.stderr.trim(), 'T.2 held. Unable to validate private evidence.');
});

test('Only two digests leave the host and every decision field affects the receipt', () => {
  const r = example();
  const receipt = validateDecision(r);
  assert.deepEqual(receipt, { digest: digest(r), trial: dryRun().digest });
  r.rationale += ' Additional review.';
  assert.notEqual(receipt.digest, validateDecision(r).digest);
});

test('Require a pinned live batch, preapproval, every review and explicit subsequent Continue', () => {
  refused(r => r.live = false, r => r.trial = digest('stale'), r => r.approvedAt = 2100,
    r => r.approvalRef = null, r => r.operator = ' ', r => r.decision = 'Revise', r => r.decision = 'Stop',
    r => r.decisionRef = r.approvalRef, r => r.rationale = '', r => r.decidedAt = 2900,
    r => r.decidedAt = Date.now() + 60000, r => r.attempts.pop(), r => r.attempts.push(r.attempts[0]),
    r => r.attempts[29] = r.attempts[0], r => r.attempts[29].reviewed = false,
    (r, c, a) => a.input = digest('changed'), (r, c, a) => a.evidenceRef = r.attempts[1].evidenceRef,
    (r, c, a) => a.output = 'private', (r, c) => c.connection = fixture.connection,
    (r, c) => c.model = fixture.model, (r, c) => c.modelVersion = 'latest', (r, c) => c.effort = null);
});

test('Missing results hold, malformed outputs and conflicting verdicts need explicit dispositions', () => {
  const r = example();
  const [invalid, different, expected] = r.attempts;
  Object.assign(invalid, { status: 'invalid', verdict: null });
  assert.throws(() => validateDecision(r), /Account/);
  invalid.disposition = 'Malformed answer reviewed against retained output.';
  Object.assign(different, { status: 'rubric mismatch', verdict: 'NeedsClarification' });
  assert.throws(() => validateDecision(r), /Account/);
  different.disposition = 'Operator reviewed the unnecessary clarification.';
  assert.throws(() => validateDecision(r), /Account/);
  expected.disposition = 'Reviewer compared both alternatives.';
  assert.equal(validateDecision(r).digest, digest(r));
  refused((r, c, a) => a.status = 'missing', (r, c, a) => a.verdict = 'Blocked',
    r => r.attempts.slice(0, 3).forEach(a => Object.assign(a,
      { status: 'invalid', verdict: null, disposition: 'Read.' })));
});

test('T.2 refuses fully funded API and credit routes even when T.1 accepts their budgets', () => {
  for (const route of ['api', 'credits']) {
    const r = example();
    Object.assign(r.config, {
      route, entitlement: route, policy: 'paid-within-cap', inputRate: 1, outputRate: 2, cap: 4500
    });
    for (const a of r.attempts) Object.assign(a, { reservation: 150, charge: 60 });
    r.actualSpend = 1800;
    assert.equal(preflight(r.config).bound, 4500);
    assert.throws(() => validateDecision(r), /T\.2 held.*included subscription/);
  }
});

test('Included calls require confirmed entitlement, quota, effective rates and no overage', () => {
  const r = JSON.parse(JSON.stringify(example()));
  assert.equal(validateDecision(r).digest, digest(r));
  refused((r, c) => c.noOverage = false, (r, c) => c.noOverage = null, (r, c) => c.entitlement = 'unknown',
    (r, c) => c.route = 'api', (r, c) => c.policy = 'paid-within-cap', (r, c) => c.policy = null,
    (r, c) => c.approval = null, (r, c) => c.quotaCalls--, (r, c) => c.rateRef = null,
    (r, c) => c.validUntil = 3000, (r, c) => c.validFrom = 2001,
    (r, c, a) => a.inputTokens = 51, (r, c, a) => a.outputTokens = null);
});

test('Every monetary field must explicitly be zero, even if totals would reconcile', () => {
  for (const value of [1, null, '0', -1]) {
    for (const key of ['inputRate', 'outputRate', 'otherUnitBound', 'cap', 'spent', 'reserved']) {
      refused((r, c) => c[key] = value);
    }
    refused(r => r.attempts[29].reservation = value, r => r.attempts[29].charge = value,
      r => r.actualSpend = value);
  }
  refused(r => { r.attempts[0].charge = 1; r.actualSpend = 1; },
    r => { r.attempts[0].charge = 1; r.attempts[1].charge = -1; });
});
