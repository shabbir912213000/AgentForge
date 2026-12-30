import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, rmSync } from 'node:fs';
import { join } from 'node:path';
import { tmpdir } from 'node:os';
import { fileURLToPath } from 'node:url';
import { checks, fixedCommands, hash, stages } from './plan.mjs';
import { catalog, prepare, requiredChecks } from './m1-plan.mjs';
import { M1Coordinator } from './m1-coordinator.mjs';

const root = fileURLToPath(new URL('../../', import.meta.url));
const { charter, items, groups, boundaries } = catalog(root);
const supervisor = 'fictional-host';

function tree(files, head = 'base', workspace = 'main') {
  return { workspace, head, branch: 'main', clean: workspace === 'main', files,
    blobs: files, tree: hash(files), index: hash(files) };
}

// Only in-memory observations and temporary databases. No credentials or product services.
function exercise(t, ids = ['S3.1'], accelerated = false) {
  const directory = mkdtempSync(join(tmpdir(), 'm1-test-'));
  const baseline = tree({ 'AGENTS.md': hash('policy') });
  const plan = { kind: 'M1', charter, baseline, sources: baseline.files,
    policy: { ...charter.limits, parallel: 3 },
    stages: { ...stages, review: ['review', 'security'], qa: ['focused', 'positive', 'negative'] },
    checks: { ...checks, focused: 'check ', security: 'security' },
    fixedCommands: [...fixedCommands, 'focused'],
    items: items.filter(i => ids.includes(i.id)).map(i => ({ ...i, needs: i.needs.filter(id => ids.includes(id)) })),
    prerequisites: {}, boundaries: [{ id: 'M1', required: ids }] };
  if (accelerated) Object.assign(plan, { items, groups, boundaries,
    prerequisites: { 'S2.6': hash('baseline'), 'T.2': hash('trial') },
    policy: { ...charter.limits, parallel: charter.parallel },
    checks: { ...plan.checks, draft: 'test proposal' } });
  let db = new M1Coordinator(directory, plan);
  const grant = { ...charter, approved: true, parallel: 3, integrate: true, plan: db.id, supervisor,
    operator: 'operator', until: Date.now() + 600000 };
  if (accelerated) Object.assign(grant, { parallel: 6,
    pools: ['primary', 'additional'].map(id => ({ id, slots: 3, included: true, noOverage: true })) });
  t.after(() => { db.close(); rmSync(directory, { recursive: true, force: true }); });
  const current = () => db.state().baseline;
  const next = scope => db.take(current(), supervisor, db.status().revision, scope);
  const snapshots = new Map();
  function result({ claim: c, checks, item, drafts }, path = 'src/' + c.item + '/file') {
    const base = current();
    let snap;
    if (c.stage === 'draft') {
      const frozen = db.get(c.input);
      snap = tree({ ...frozen.files, [c.paths[0]]: hash(c.id) }, frozen.head, c.id);
    } else if (c.stage === 'implement') {
      snap = tree({ ...base.files, [path]: hash(c.id) }, base.head, c.id);
      snapshots.set(c.item, snap);
    } else if (c.stage === 'integrate') {
      snap = { ...tree(snapshots.get(c.item).files, 'commit' + c.generation), parent: base.head };
    } else if (c.stage === 'recheck') snap = { ...base, workspace: c.id };
    else snap = { ...snapshots.get(c.item), workspace: c.id };
    const report = { claim: c.id, generation: c.generation, stage: c.stage, supervisor, session: 'worker-' + c.id,
      tree: snap.tree, cost: 0, result: 'pass', risks: 'fictional', summary: 'observed',
      artifact: hash(c.id) + '.patch', checks: Object.entries(checks).map(([id, command]) => ({
        id, command, start: c.started, end: c.started, passed: 1, failed: 0, skipped: 0, exit: 0,
        environment: 'offline', observation: 'checked' })) };
    if (accelerated) {
      Object.assign(report, { pool: c.pool, contract: c.contract,
        members: Object.fromEntries(item.members.map(id => [id, 'observed ' + id])) });
      if (drafts) Object.assign(report, { reconciliation: 'rebuilt against integrated dependencies',
        drafts: Object.fromEntries(drafts.map(d => [d.id, d.receipt])) });
      for (const check of report.checks) if (check.id === 'focused') check.passed = 2 * item.members.length;
    }
    return { report, snap };
  }
  const send = ({ report, snap }) => db.finish(report, snap, report.stage === 'integrate' ? snap : current());
  const run = () => next().map(job => send(result(job)));
  const restart = () => { db.close(); db = new M1Coordinator(directory); };
  const recover = c => db.recover({ claim: c.id, supervisor, stoppedOrIsolated: true,
    observation: 'fenced ' + c.id, workspaceDisposition: 'preserved' }, current());
  return { get db() { return db; }, grant, current, next, result, send, run, restart, recover, plan, directory };
}

test('Inactive M1 contains all 24 items, three forks, no release, and a separate T.2 gate', () => {
  assert.equal(charter.approved, false);
  assert.equal(items.length, 24);
  assert.deepEqual(items.filter(i => i.needs.length > 1).map(i => [i.id, i.needs]), [
    ['S3.1', ['S2.6', 'T.2']], ['S4.3', ['S4.1', 'S4.2']], ['S5.4', ['S5.2', 'S5.3']],
    ['S8.4', ['S8.2', 'S5.7']], ['S8.5', ['S8.3', 'S8.4']]
  ]);
  assert.equal(boundaries.at(-1).required.length, 24);
  assert.throws(() => prepare(root, {}), /T.2 held/);
});

test('Grant, expected revision, capacity and worker identity are enforced across reopen', t => {
  const f = exercise(t);
  assert.throws(f.next);
  for (const patch of [{ maxCost: 1 }, { approved: false }, { parallel: 4 }, { until: 0 }])
    assert.throws(() => f.db.authorize({ ...f.grant, ...patch }));
  f.db.authorize({ ...f.grant, parallel: 1 });
  const revision = f.db.status().revision;
  const [impl] = f.next();
  f.restart();
  assert.throws(() => f.db.take(f.current(), supervisor, revision), /Stale/);
  assert.throws(f.next);
  const built = f.result(impl);
  f.send(built);
  const peers = f.next();
  assert.equal(peers.length, 1);
  const review = f.result(peers[0]);
  assert.throws(() => f.send({ ...review, report: { ...review.report, session: built.report.session } }), /Reuse/);
  assert.throws(() => f.send({ ...review, snap: { ...review.snap, workspace: built.snap.workspace } }), /fresh/);
  assert.throws(() => f.send({ ...review, snap: { ...review.snap, index: hash('changed') } }), /changed/);
  f.send(review);
  assert.equal(f.next()[0].claim.stage, 'qa');
});

test('Review and QA overlap, join by immutable revision, then one full and one focused suite', t => {
  const f = exercise(t);
  f.db.authorize(f.grant);
  f.run();
  const peers = f.next();
  assert.deepEqual(peers.map(j => j.claim.stage).sort(), ['qa', 'review']);
  assert.equal(peers.find(j => j.claim.stage === 'qa').checks.focused, 'check S3.1');
  assert.equal(peers[0].claim.candidate, peers[1].claim.candidate);
  f.send(f.result(peers[1]));
  f.restart();
  assert.throws(f.next);
  f.send(f.result(peers[0]));
  const [verify] = f.next();
  assert.equal(verify.checks.regression, checks.regression);
  const bad = f.result(verify);
  bad.report.checks[0].skipped = 1;
  assert.throws(() => f.send(bad), /Incomplete/);
  f.send(f.result(verify));
  const [integration] = f.next();
  const commit = f.result(integration);
  assert.throws(() => f.send({ ...commit, snap: { ...commit.snap, parent: 'wrong' } }), /integration/);
  f.send(commit);
  const [recheck] = f.next();
  assert(!recheck.checks.regression && recheck.checks.focused === 'check S3.1');
  const wrong = f.result(recheck);
  wrong.report.checks.find(c => c.id === 'focused').command = 'check S3.2';
  assert.throws(() => f.send(wrong), /Unexpected/);
  const last = f.result(recheck);
  f.send(last);
  assert.throws(() => f.send(last));
  assert.equal(f.db.status().stage, 'complete');
  assert.equal(f.db.status().advances.length, 1);
  for (const [id, path] of [['S8.5','src/test'], ['S3.2','tests/verify.ps1'], ['S4.2','deploy/example'],
    ['S4.2','src/AgentForge.Infrastructure/Fixture.cs'], ['S4.2','src/console/vite.config.ts'],
    ['S4.2','src/console/tsconfig.json'], ['S4.2','tests/nested/setup.ps1'],
    ['S4.2','src/nested/build.props'], ['S4.2','src/nested/build.targets']])
    assert(requiredChecks(f.plan, id, 'recheck', { files: [path] }).regression);
});

test('Group both peer defects in one round, require dispositions, fence late and repeated findings', t => {
  const f = exercise(t);
  f.db.authorize(f.grant);
  f.run();
  function fail(job) {
    const r = f.result(job);
    r.report.result = 'defect';
    r.report.findings = [{ id: '1', observation: job.claim.stage + ' defect' }];
    f.send(r);
    return r;
  }
  const [qa, review] = f.next();
  const late = fail(qa);
  assert.throws(f.next);
  fail(review);
  assert.throws(() => f.send(late));
  const [fix] = f.next();
  assert.deepEqual(fix.findings.map(f => f.id), ['qa/1', 'review/1']);
  const correction = f.result(fix);
  assert.throws(() => f.send(correction), /Unaddressed/);
  correction.report.dispositions = fix.findings.map(({ id }) => ({ id, resolution: 'fixed' }));
  f.send(correction);
  f.next().reverse().forEach(fail);
  assert.match(f.db.status().waits['S3.1'], /Repeated/);
  assert.throws(f.next);
});

test('Disjoint writers overlap. Shared surfaces, outside files and raw mode changes cannot sneak through', t => {
  const f = exercise(t, ['S4.1','S4.2']);
  f.db.authorize(f.grant);
  const work = { 'S4.1': ['src/S4.1/file'], 'S4.2': ['src/S4.2/file'] };
  for (const [a, b] of [['src/', 'src/other/'], ['contracts/', 'src/Migrations/'], ['src/test/', 'src/Test/x']])
    assert.equal(f.db.ready(f.db.state(), { 'S4.1': [a], 'S4.2': [b] }).jobs.length, 1);
  const [a, b] = f.next(work);
  assert.throws(() => f.send(f.result(a, 'src/S4.2/x')), /Outside/);
  const impl = f.result(a);
  const tampered = { ...impl.snap.blobs, 'AGENTS.md': hash('mode') };
  assert.throws(() => f.send({ ...impl, snap: { ...impl.snap, blobs: tampered } }), /Outside/);
  f.send(impl);
  const peers = f.next();
  assert.equal(peers.length, 2);
  assert.equal(f.db.status().claims.length, 3);
  peers.forEach(j => f.send(f.result(j)));
  f.run();
  assert.throws(f.next); // Drain the other writer before integration.
  f.send(f.result(b));
  f.run();
  const batch = f.next();
  const rebased = batch.find(j => j.claim.item === 'S4.2');
  assert.equal(rebased.claim.stage, 'implement');
  assert.equal(rebased.claim.candidate, null);
  assert(rebased.previous.artifact && rebased.previous.base === 'base');
  assert.equal(rebased.claim.baseline, f.current().head);
});

test('Fencing one peer never releases the other or refunds recovery limits', t => {
  const f = exercise(t);
  f.db.authorize(f.grant);
  f.run();
  const [a, b] = f.next();
  f.db.pause('operator');
  assert.throws(() => f.send(f.result(a)));
  f.restart();
  f.db.resume(f.db.status().revision);
  f.recover(a.claim);
  assert.throws(() => f.send(f.result(a)));
  assert.equal(f.db.assignment(b.claim.id).claim.id, b.claim.id);
  for (let retry = 0; retry < 2; retry++) f.recover(f.next()[0].claim);
  assert.match(f.db.status().waits['S3.1'], /exhausted/);
  f.send(f.result(b));
  assert.throws(f.next);
});

test('Safe retry exhaustion during recheck protects the integrated head from sibling work', t => {
  const f = exercise(t, ['S4.1', 'S4.2']);
  f.db.authorize(f.grant);
  // Use one worker so that the other eligible writer stays queued.
  f.db.authorize({ ...f.grant, parallel: 1 });
  for (let i = 0; i < 5; i++) f.run();
  for (let i = 0; i < 3; i++) {
    const [recheck] = f.next();
    assert.equal(recheck.claim.stage, 'recheck');
    f.recover(recheck.claim);
  }
  f.restart();
  assert.match(f.db.status().wait, /exhausted/);
  assert.throws(f.next);
  assert(f.db.status().progress['S4.1'].receipts.integrate);
});

test('Offline topology exercise reaches both independent S8 waits without selecting a gated item', t => {
  const f = exercise(t, items.map(i => i.id));
  f.db.authorize(f.grant);
  let full = 0, focused = 0, concurrent = 0;
  for (let i = 0; i < 180 && f.db.status().ready.length; i++) {
    const batch = f.next();
    assert(batch.length <= 3);
    if (batch.length === 3) concurrent++;
    for (const job of batch.reverse()) {
      assert(!job.item.approval.length);
      if (job.checks.regression) full++;
      if (job.claim.stage === 'recheck' && job.checks.focused) focused++;
      f.send(f.result(job));
    }
  }
  assert.equal(full, 21);
  assert.equal(focused, 21);
  assert(concurrent >= 2);
  assert.deepEqual(Object.keys(f.db.status().waits), ['S8.3','S8.4']);
  assert.equal(Object.keys(f.db.status().accepted).length, 21);
});

test('Complete a fictional fork, join and live boundaries only with separate operator evidence', t => {
  const f = exercise(t, ['S8.2', 'S8.3', 'S8.4', 'S8.5']);
  f.db.authorize(f.grant);
  for (let i = 0; i < 5; i++) f.run();
  assert.deepEqual(Object.keys(f.db.status().waits), ['S8.3','S8.4']);
  assert.throws(f.next);
  for (const id of ['S8.3','S8.4','S8.5']) {
    const approval = { type: 'scope', plan: f.db.id, item: id, operator: 'operator',
      reference: hash(id), approved: true, head: f.current().head, policy: 'included-only', noOverage: true, maxCost: 0 };
    assert.throws(() => f.db.gate(approval, f.current()));
    approval.bindings = Object.fromEntries(f.db.item(id).approval.map(k => [k, hash(k)]));
    const proof = f.db.gate(approval, f.current());
    for (let i = 0; i < 5; i++) f.run();
    assert.throws(f.next);
    const evidence = { ...approval, type: 'qualification', head: f.current().head, testedHead: f.current().head,
      scope: proof.scope, reference: hash(id + ' live receipt'), live: true, passed: true, noMutation: true, actualSpend: 0 };
    if (id !== 'S8.3') assert.throws(() => f.db.gate(evidence, f.current()));
    if (id === 'S8.4') Object.assign(evidence, { assignments: 48, quality: 22, adversarial: 12,
      mandatoryFailures: 0, unsafeReady: 0, unresolved: 0 });
    if (id === 'S8.5') Object.assign(evidence, { compatible: true, disclosureApproved: true,
      exitEvidence: hash('report'), implementationStarts: 0 });
    f.db.gate(evidence, f.current());
    assert.throws(() => f.db.gate(evidence, f.current()));
  }
  assert.equal(f.db.status().stage, 'complete');
});

function bundle(f) {
  return { plan: f.db.id, head: f.current().head, supervisor,
    bundle: hash('reviewed offline contracts'), review: hash('independent review'),
    streams: Object.fromEntries(groups.filter(g => !g.approval.length).map(g => [g.id, [
      { id: 'code', task: 'implement ' + g.id, paths: ['src/' + g.id + '/file'] }
    ]])) };
}

test('Reviewed interfaces and included session capacity are mandatory before accelerated proposals', t => {
  const f = exercise(t, [], true);
  const paid = structuredClone(f.grant);
  paid.pools[0].noOverage = false;
  for (const bad of [paid, { ...f.grant, inference: 'paid' }, { ...f.grant, pools: [] },
    { ...f.grant, groups: {} }, { ...f.grant, parallel: 7 }]) assert.throws(() => f.db.authorize(bad));
  f.db.authorize(f.grant);
  assert.throws(f.next);
  const record = bundle(f);
  for (const patch of [{ review: null }, { head: 'stale' }, { streams: { ...record.streams, 'S8.3': [] } }])
    assert.throws(() => f.db.freeze({ ...record, ...patch }, f.current()));
  record.streams.discovery.push({ id: 'client', task: 'build UI', paths: ['src/discovery/'] });
  assert.throws(() => f.db.freeze(record, f.current()), /Overlapping/);
  record.streams.discovery[1].paths = ['src/console/src/discovery.tsx'];
  f.db.freeze(record, f.current());
  assert.throws(() => f.db.freeze(record, f.current()));
  const jobs = f.next();
  assert.equal(jobs.length, 6);
  assert.equal(jobs.filter(j => j.claim.pool === 'primary').length, 3);
  assert.equal(jobs.filter(j => j.claim.pool === 'additional').length, 3);
  assert(jobs.every(j => j.claim.stage === 'draft' && j.interfaces === record.bundle));
  assert.equal(jobs.filter(j => j.claim.item === 'discovery').length, 2);
  const proposal = f.result(jobs[0]);
  for (const patch of [{ pool: 'forged' }, { contract: hash('stale') }, { cost: 1 }])
    assert.throws(() => f.send({ ...proposal, report: { ...proposal.report, ...patch } }));
  f.send(proposal);
  assert.deepEqual(f.db.status().accepted, {});
  assert(!f.db.status().ready.some(j => j.stage === 'implement'));
  f.restart();
  assert.equal(f.db.status().claims.length, 5);
  assert.throws(() => f.send(proposal));
});

test('A draft may cross a commit but cannot substitute for reconciliation or individual evidence', t => {
  const f = exercise(t, [], true);
  f.db.authorize(f.grant);
  f.db.freeze(bundle(f), f.current());
  const [discovery, ...early] = f.next();
  f.send(f.result(discovery));
  // Reserve only the files of the assembling group. Other drafts can continue.
  const [assemble] = f.next({ discovery: discovery.claim.paths });
  const bad = f.result(assemble);
  bad.report.drafts = {};
  assert.throws(() => f.send(bad), /every frozen proposal/);
  f.send(f.result(assemble));
  const [review] = f.next();
  assert.equal(review.claim.stage, 'review');
  const incomplete = f.result(review);
  delete incomplete.report.members['S3.2'];
  assert.throws(() => f.send(incomplete), /every group member/);
  f.send(f.result(review));
  const [qa] = f.next();
  assert.equal(qa.checks.focused, 'check S3.1,S3.2,S3.3,S3.4');
  const partial = f.result(qa);
  partial.report.checks.find(c => c.id === 'focused').passed = 7;
  assert.throws(() => f.send(partial), /Incomplete profile/);
  f.send(f.result(qa));
  f.run(); // full verification
  f.run(); // exclusive integration while isolated proposals remain open
  assert.deepEqual(f.db.status().accepted, {});
  const committed = f.current().head;
  assert.notEqual(committed, 'base');
  f.restart();
  for (const draft of early) f.send(f.result(draft));
  assert.equal(f.db.status().ready[0].stage, 'recheck');
  f.run();
  const [join] = f.next();
  assert.equal(join.claim.item, 'evidence');
  assert.equal(join.claim.baseline, committed);
  assert.equal(join.drafts[0].base, 'base');
  assert.deepEqual(Object.keys(f.db.status().accepted), groups[0].members);
  for (const digest of Object.values(f.db.status().accepted))
    assert.equal(f.db.get(digest).integrated, committed);
});

test('Accelerated simulation covers 21 members in six commits, then holds both live branches', t => {
  const f = exercise(t, [], true);
  f.db.authorize(f.grant);
  f.db.freeze(bundle(f), f.current());
  let full = 0, commits = 0, joins = 0;
  for (let n = 0; n < 80 && f.db.status().ready.length; n++) {
    for (const job of f.next().reverse()) {
      if (job.checks.regression) full++;
      if (job.claim.stage === 'integrate') commits++;
      if (job.claim.stage === 'implement') joins++;
      f.send(f.result(job));
    }
  }
  assert.deepEqual([full, commits, joins], [6, 6, 6]);
  assert.equal(Object.keys(f.db.status().accepted).length, 21);
  assert.deepEqual(f.db.status().advances.map(a => a.boundary), ['S3','S4','S5','S6']);
  assert.deepEqual(Object.keys(f.db.status().waits), ['S8.3', 'S8.4']);
  for (const id of ['S8.3', 'S8.4', 'S8.5']) {
    const record = { item: id, plan: f.db.id, operator: f.grant.operator, head: f.current().head,
      type: 'scope', approved: true, reference: hash(id), policy: 'included-only', noOverage: true, maxCost: 0,
      bindings: Object.fromEntries(f.db.item(id).approval.map(key => [key, hash(key)])) };
    if (id !== 'S8.3') assert.throws(() => f.db.gate({ ...record, maxCost: 10 }, f.current()));
    const proof = f.db.gate(record, f.current());
    for (let i = 0; i < 5; i++) {
      for (const job of f.next()) {
        assert.equal(job.claim.item, id);
        if (job.claim.stage === 'recheck' && id === 'S8.5') assert(job.checks.regression);
        f.send(f.result(job));
      }
    }
    assert.throws(f.next);
    const evidence = { ...record, type: 'qualification', scope: proof.scope, reference: hash(id + ' proof'),
      live: true, passed: true, actualSpend: 0, noMutation: true, head: f.current().head, testedHead: f.current().head,
      compatible: true, implementationStarts: 0, disclosureApproved: true, exitEvidence: hash('exit'),
      assignments: 48, quality: 24, adversarial: 12, mandatoryFailures: 0, unsafeReady: 0, unresolved: 0 };
    if (id !== 'S8.3') assert.throws(() => f.db.gate({ ...evidence, actualSpend: 1 }, f.current()));
    f.db.gate(evidence, f.current());
  }
  f.restart();
  assert.equal(f.db.status().stage, 'complete');
  assert.equal(f.db.status().advances.length, 6);
  assert.equal(Object.keys(f.db.status().accepted).length, 24);
  assert.throws(f.next);
});

test('A moved backup accepts only the pending exact commit and the original session pool', t => {
  const f = exercise(t, [], true);
  f.db.authorize(f.grant);
  f.db.freeze(bundle(f), f.current());
  f.run(); // proposals
  f.run(); // consolidate
  f.run(); // both peers
  f.run(); // verify
  const [job] = f.next();
  assert.equal(job.claim.stage, 'integrate');
  const { report, snap } = f.result(job);
  const backup = mkdtempSync(join(tmpdir(), 'm1-restore-'));
  f.db.backup(join(backup, 'progress.sqlite'));
  const db = new M1Coordinator(backup);
  t.after(() => { db.close(); rmSync(backup, { recursive: true, force: true }); });
  const proof = { plan: db.id, revision: db.status().revision, operator: f.grant.operator,
    priorHostFenced: true, stopsReconciled: true, budgetsReconciled: true, outcomesReconciled: true,
    reconcile: job.claim.id };
  for (const patch of [{ parent: 'unrelated' }, { index: hash('drift') }, { clean: false }])
    assert.throws(() => db.restore(proof, { ...snap, ...patch }), /Reconcile integration/);
  db.restore(proof, snap);
  assert.equal(db.status().head, job.claim.baseline);
  const renewal = { ...f.grant, reconcile: job.claim.id };
  assert.throws(() => db.authorize({ ...renewal, pools: renewal.pools.slice(1), parallel: 3 }), /pool/);
  db.authorize(renewal);
  db.resume(db.status().revision);
  db.finish(report, snap, snap);
  assert.equal(db.status().head, snap.head);
  assert.equal(db.status().ready[0].stage, 'recheck');
});
