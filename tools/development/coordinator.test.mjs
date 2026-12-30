import { test } from 'node:test';
import assert from 'node:assert/strict';
import { execFile, spawnSync } from 'node:child_process';
import { readFileSync, mkdirSync, writeFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { Coordinator } from './coordinator.mjs';
import { hash } from './plan.mjs';
import { drive, take } from './loop.mjs';
import { fixture, simulate, tree } from './fixtures/rehearsal.mjs';

const child = fileURLToPath(new URL('./fixtures/crash.mjs', import.meta.url));
function setup(t) {
  const f = fixture();
  const { directory, db } = f;
  const host = simulate(directory);
  const claim = () => take(db, host.baseline(), host.supervisor);
  const submit = ({ report, candidate }) => db.finish(report, candidate, host.baseline());
  const step = () => submit(host.execute(claim()));
  const until = stage => {
    for (let i = 0; db.status().stage !== stage; i++) {
      assert(i < 15);
      step();
    }
  };
  const crash = (at, expected) => {
    const p = spawnSync(process.execPath, [child, directory, at], { windowsHide: true });
    assert.equal(p.status, expected, p.stderr.toString());
  };
  const saved = () => JSON.parse(readFileSync(join(directory, 'saved.json')));
  const proof = () => ({ claim: db.status().claim.id, supervisor: 'simulator',
    stoppedOrIsolated: true, observation: 'Confirmed child exit', workspaceDisposition: 'Quarantined' });
  t.after(() => db.close());
  return { ...f, host, claim, submit, step, until, crash, saved, proof };
}

test('Two concurrent processes and restart leave one writer. No timeout takeover', async t => {
  const { directory, db, host, proof, claim } = setup(t);
  const compete = () => new Promise(resolve => execFile(process.execPath, [child, directory, 'assigned'],
    { windowsHide: true }, error => resolve(error?.code)));
  assert.deepEqual((await Promise.all([compete(), compete()])).sort(), [1, 71]);
  assert.equal(db.state().generation, 1);
  assert.throws(claim);
  assert.throws(() => db.recover({ ...proof(), stoppedOrIsolated: false }, host.baseline()));
  db.recover(proof(), host.baseline());
  assert.equal(claim().claim.generation, 2);
});

test('Unhanded edits survive interruption. Late and malformed completion reports cannot advance', t => {
  const { directory, db, host, proof, claim, submit, crash } = setup(t);
  crash('edited', 72);
  const old = db.status().claim;
  db.recover(proof(), host.baseline());
  assert(existsSync(join(directory, old.id, 'limits.json')));
  const current = claim();
  const candidate = tree('different');
  const report = { ...old, claim: old.id, tree: candidate.tree, result: 'pass' };
  assert.throws(() => submit({ report, candidate }), /Stale generation/);
  assert.throws(() => submit({ candidate, report: { ...report, claim: current.claim.id,
    generation: current.claim.generation, session: 'liar', cost: 0, checks: [] } }), /Wrong checks/);
  assert.equal(db.status().claim.id, current.claim.id);
  assert.deepEqual(db.status().accepted, {});
});

test('Checks completed before termination are reconciled once. Reject stale, skipped and forged evidence', t => {
  const { db, submit, saved, crash, host, claim } = setup(t);
  crash('checked', 73);
  const first = saved();
  for (const fake of [{ skipped: 1 }, { exit: 1 }, { passed: 0 }, { failed: 2 }, { observation: '' },
    { command: 'echo green' }]) {
    const bad = saved();
    Object.assign(bad.report.checks[0], fake);
    assert.throws(() => submit(bad));
  }
  submit(first);
  assert.throws(() => submit(first));
  const reviewed = host.execute(claim());
  reviewed.report.session = first.report.session;
  assert.throws(() => submit(reviewed), /Reuse/);
  reviewed.report.session = 'reviewer';
  reviewed.report.result = 'pass';
  assert.throws(() => submit(reviewed), /Unresolved/);
  assert.equal(db.status().stage, 'review');
});

test('Source, scope and dependency drift stop assignment or handoff. Editing after review invalidates QA', t => {
  const { db, host, claim, submit, until } = setup(t);
  const drift = host.baseline();
  drift.files['policy.md'] = hash('different');
  drift.tree = hash(drift.files);
  assert.throws(() => take(db, drift, 'simulator'), /Source drift/);
  assert.throws(() => take(db, tree('moved'), 'simulator'), /baseline moved/);
  const result = host.execute(claim());
  const bad = structuredClone(result);
  bad.candidate.files['other.json'] = hash('extra');
  bad.report.tree = bad.candidate.tree = hash(bad.candidate.files);
  assert.throws(() => submit(bad), /Outside scope/);
  submit(result);
  until('qa');
  const qa = host.execute(claim());
  qa.candidate = tree('edited');
  qa.report.tree = qa.candidate.tree;
  assert.throws(() => submit(qa), /Candidate changed/);
  assert.equal(db.status().stage, 'qa');
});

test('A missing independent receipt cannot be replaced with a green summary', t => {
  const { db, claim, until } = setup(t);
  until('qa');
  db.db.prepare('DELETE FROM evidence WHERE id=?').run(db.status().recorded.review);
  assert.throws(claim, /Missing evidence/);
});

test('Lost integration acknowledgement requires confirmation of the exact outcome, never blind retry', t => {
  const { db, host, claim, submit, proof, until, saved, crash } = setup(t);
  until('integrate');
  crash('checked', 73);
  assert.throws(claim);
  assert.throws(() => db.recover(proof(), host.baseline()), /Baseline changed/);
  const wrong = saved();
  wrong.candidate.head = 'wrong';
  assert.throws(() => submit(wrong), /Unconfirmed/);
  submit(saved());
  assert.equal(db.status().stage, 'recheck');
  assert.deepEqual(db.status().accepted, {});
});

test('Crash immediately after advancement delivers only the next authorized work. Terminal replay is inert', async t => {
  const { directory, db, host, until, saved, crash, submit } = setup(t);
  until('recheck');
  crash('advanced', 74);
  assert.throws(() => submit(saved()));
  const fresh = new Coordinator(directory);
  try {
    assert.equal(fresh.status().item, 'F2');
    const result = await drive(fresh, host);
    assert.deepEqual(result.advances.map(x => x.next), ['F2', null]);
    assert.deepEqual(Object.keys(result.accepted), ['F1', 'F2']);
    assert.deepEqual(await drive(fresh, host), result);
    assert.equal(db.state().generation, 14);
  } finally { fresh.close(); }
});

test('Backup restores paused and untrusted until explicit reconciliation and new authority', t => {
  const { db, directory, host, grant } = setup(t);
  db.pause('operator stop');
  const copy = join(directory, 'restore');
  mkdirSync(copy);
  db.backup(join(copy, 'progress.sqlite'));
  const restored = new Coordinator(copy);
  try {
    assert.throws(() => restored.authorize(grant));
    assert.throws(() => restored.restore({}, host.baseline()));
    restored.restore({ operator: 'fixture', plan: restored.id, revision: restored.status().revision,
      priorHostFenced: true, stopsReconciled: true, outcomesReconciled: true, budgetsReconciled: true }, host.baseline());
    assert.equal(restored.status().wait, 'operator stop');
    restored.resume(restored.status().revision);
    assert.equal(restored.status().wait, 'no authority');
    restored.authorize(grant);
    assert.equal(restored.status().wait, null);
  } finally { restored.close(); }
});

test('Pause fences a late result. Separate integration permission cannot be assumed', t => {
  const { db, grant, claim, submit, host, until } = setup(t);
  db.authorize({ ...grant, integrate: false });
  const output = host.execute(claim());
  db.pause('hold');
  assert.throws(() => submit(output));
  db.resume(db.status().revision);
  submit(output);
  until('integrate');
  assert.throws(claim, /integration authority/);
  assert.deepEqual(db.status().accepted, {});
});

test('Infrastructure allowances persist across restart and repeated identical failures hold early', t => {
  const { db, host, proof, claim, directory } = setup(t);
  for (let i = 0; i < 3; i++) {
    const next = new Coordinator(directory);
    try {
      take(next, host.baseline(), host.supervisor);
      next.recover({ ...proof(), observation: 'failure ' + i }, host.baseline());
    } finally { next.close(); }
  }
  assert.throws(claim, /allowance exhausted/);
  assert.equal(db.status().attempts['implement/0'], 3);
  const second = setup(t);
  for (let i = 0; i < 2; i++) {
    second.claim();
    second.db.recover(second.proof(), second.host.baseline());
  }
  assert.match(second.db.status().wait, /Repeat/);
});

test('Three corrections, independent fresh evidence on every change, then operator wait', t => {
  const { db, host, claim, submit, step } = setup(t);
  step();
  for (let i = 0; i < 4; i++) {
    const review = host.execute(claim());
    review.report.result = 'defect';
    review.report.findings = [{ id: 'negative', observation: 'defect ' + i }];
    submit(review);
    if (i === 3) break;
    assert.deepEqual(db.status().recorded, {});
    const job = claim();
    const candidate = tree(JSON.stringify({ limit: 10, rejectNegative: true, revision: i }));
    const corrected = { ...review.report, claim: job.claim.id, generation: job.claim.generation,
      session: 'repair-' + i, result: 'pass', stage: 'implement', findings: [], tree: candidate.tree,
      artifact: candidate.tree, dispositions: [{ id: 'negative', resolution: 'corrected' }],
      checks: [{ ...review.report.checks[0], id: 'unit', command: 'worker.mjs unit', start: job.claim.started, end: job.claim.started }] };
    const path = join(db.directory, candidate.tree + '.json');
    writeFileSync(path, JSON.stringify({ limit: 10, rejectNegative: true, revision: i }));
    submit({ report: corrected, candidate });
    assert.equal(db.status().stage, 'review');
  }
  assert.equal(db.status().fixes, 3);
  assert.throws(claim, /Correction allowance exhausted/);
});

test('Identical content on the wrong integration commit cannot advance', t => {
  const { db, host, until, claim, submit } = setup(t);
  until('recheck');
  const result = host.execute(claim());
  const stale = structuredClone(result);
  stale.candidate.head = 'older';
  assert.throws(() => submit(stale), /integrated revision/);
  assert.deepEqual(db.status().advances, []);
  submit(result);
  assert.equal(db.status().advances.length, 1);
});

test('Reject unapproved authority, mismatched plan, billing, and unauthorized supervisor', t => {
  const { db, grant, host } = setup(t);
  for (const diff of [{ approved: false }, { plan: 'other' }, { until: 0 }, { maxCost: 1 }]) {
    assert.throws(() => db.authorize({ ...grant, ...diff }));
  }
  assert.throws(() => take(db, host.baseline(), 'other'), /Wrong supervisor/);
  assert.equal(db.status().claim, null);
});

test('An isolated checkout is required and QA cannot reuse an implementation workspace', t => {
  const { directory, plan, grant } = setup(t);
  const db = new Coordinator(join(directory, 'isolated'), {
    ...plan, kind: 'S2', baseline: { ...plan.baseline, workspace: 'protected' }
  });
  t.after(() => db.close());
  const host = simulate(directory);
  const baseline = { ...host.baseline(), workspace: 'protected' };
  assert.throws(() => take(db, baseline, 'fixture-host'), /no authority/);
  db.authorize({ ...grant, scope: 'S2', plan: db.id, supervisor: 'fixture-host' });
  const job = () => take(db, baseline, 'fixture-host');
  const submit = (out, workspace) => db.finish(out.report, { ...out.candidate, workspace }, baseline);
  const initial = host.execute(job());
  assert.throws(() => submit(initial, 'protected'), /isolated/);
  submit(initial, 'implementation');
  submit(host.execute(job()), 'review');
  submit(host.execute(job()), 'correction');
  submit(host.execute(job()), 'independent-review');
  const qa = host.execute(job());
  assert.throws(() => submit(qa, 'correction'), /fresh workspace/);
  submit(qa, 'clean-qa');
  assert.equal(db.status().stage, 'verify');
});
