import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { changes, hash } from './plan.mjs';
import { Store } from './store.mjs';

export const present = s => typeof s === 'string' && !!s.trim();
const same = (a, b) => a.head === b.head && a.tree === b.tree;
const next = { implement: 'review', review: 'qa', qa: 'verify', verify: 'integrate', integrate: 'recheck' };

export function checkSnapshot(plan, snapshot) {
  assert.equal(snapshot.tree, hash(snapshot.files), 'Invalid snapshot');
  for (const [path, digest] of Object.entries(plan.sources))
    assert.equal(snapshot.files[path], digest, 'Source drift at ' + path);
}

export function scope(item, baseline, snapshot) {
  const files = changes(baseline.files, snapshot.files);
  assert(files.length, 'Empty change');
  for (const file of files) {
    assert(item.scope.some(p => p.endsWith('/') ? file.startsWith(p) : file === p), 'Outside scope ' + file);
  }
  return files;
}

export function validateChecks(plan, report, claim, required = plan.stages[claim.stage]) {
  assert.deepEqual(report.checks.map(x => x.id).sort(), [...required].sort(), 'Wrong checks');
  for (const check of report.checks) {
    const start = Date.parse(check.start), end = Date.parse(check.end);
    assert(start >= Date.parse(claim.started) && start <= end && end <= Date.now(), 'Invalid check time');
    assert(present(check.command) && present(check.observation) && present(check.environment), 'Missing check evidence');
    if (plan.fixedCommands?.includes(check.id)) {
      assert.equal(check.command, plan.checks[check.id], 'Unexpected command');
    }
    assert(check.exit === 0 && check.skipped === 0 && check.failed === 0 &&
      Number.isSafeInteger(check.passed) && check.passed > 0, 'Incomplete check');
  }
}

// Only the trusted host can access this store. It authenticates the worker session,
// captures the checkout itself and submits observations independently of worker text.
export class ManagedStore extends Store {
  pause(reason) {
    assert(present(reason));
    this.update('pause', s => ({ reason: s.pause = reason }));
  }

  resume(revision) {
    this.update('resume', s => {
      assert.equal(s.revision, revision);
      assert(!this.restored && s.pause);
      s.pause = null;
      return { revision };
    });
  }

  validateRestoredBaseline(s, baseline) {
    assert(same(s.baseline, baseline), 'Reconcile integration before restore');
  }

  restore(proof, baseline) {
    this.update('restore', s => {
      assert(this.restored && proof.plan === this.id && proof.revision === s.revision);
      assert(proof.priorHostFenced === true && proof.stopsReconciled === true &&
        proof.outcomesReconciled === true && proof.budgetsReconciled === true && present(proof.operator));
      checkSnapshot(this.plan, baseline);
      this.validateRestoredBaseline(s, baseline, proof);
      for (const receipt of this.db.prepare('SELECT id FROM evidence').all()) this.get(receipt.id);
      s.pause = s.pause || 'Restored. Reauthorize and resume explicitly';
      s.grant = null;
      this.db.prepare('UPDATE manifest SET directory=?').run(this.directory);
      return { proof: this.put(proof) };
    });
    this.restored = false;
  }
}

export class Coordinator extends ManagedStore {
  status() {
    const s = this.state();
    const current = this.plan.items[s.index];
    return { plan: this.id, revision: s.revision, item: current?.id, stage: s.stage,
      wait: this.restored ? 'restore reconciliation' : s.pause || s.hold ||
        (!current ? this.plan.policy.stop : !s.grant ? 'no authority' :
          s.grant.until <= Date.now() ? 'expired' : s.claim ? 'active claim' :
            s.stage === 'integrate' && !s.grant.integrate ? 'integration authority' : null),
      claim: s.claim, cost: s.cost, attempts: s.attempts, fixes: s.fixes, findings: s.findings,
      nextChecks: this.plan.stages[s.stage], recorded: s.receipts, accepted: s.accepted, advances: s.advances };
  }

  authorize(grant) {
    return this.update('authority', s => {
      assert(!this.restored && grant.plan === this.id && grant.scope === this.plan.kind);
      assert(grant.approved === true && grant.maxCost === 0 && typeof grant.integrate === 'boolean');
      assert(Number.isSafeInteger(grant.until) && grant.until > Date.now() && present(grant.operator));
      assert(present(grant.supervisor));
      assert.equal(grant.supervisor === 'simulator', this.plan.kind === 'fictional');
      if (s.claim) {
        // An expired grant must never trigger a retry of an uncertain integration.
        assert(s.stage === 'integrate' && grant.integrate && grant.supervisor === s.claim.supervisor &&
          grant.reconcile === s.claim.id, 'Only the existing integration may be reconciled');
        s.claim.authority = hash(grant);
      }
      s.grant = grant;
      return { grant: this.put(grant) };
    });
  }

  permitted(s) {
    assert(!this.restored && !s.pause && !s.hold, 'Stopped or held');
    assert(s.grant && s.grant.plan === this.id && s.grant.until > Date.now(), 'No current authority');
    if (s.stage === 'integrate') assert(s.grant.integrate, 'Separate integration authority required');
  }

  verifyReceipts(s) {
    const required = Object.keys(this.plan.stages).slice(0, Object.keys(this.plan.stages).indexOf(s.stage));
    const actors = new Set();
    for (const role of required) {
      const r = this.get(s.receipts[role]);
      assert(r.plan === this.id && r.item === this.plan.items[s.index].id && r.stage === role &&
        r.tree === s.candidate.tree && r.result === 'pass' && !actors.has(r.session), 'Stale or dependent evidence');
      actors.add(r.session);
    }
    for (const id of this.plan.items[s.index].needs) {
      assert(this.plan.prerequisites[id] || s.accepted[id], 'Missing prerequisite');
    }
    for (const item of this.plan.items.slice(0, s.index)) {
      const prior = this.get(s.accepted[item.id]);
      assert(prior.item === item.id && prior.plan === this.id && prior.version === item.version, 'Stale prerequisite');
      for (const role of Object.keys(this.plan.stages)) this.get(prior.receipts[role]);
    }
  }

  claim(snapshot, supervisor, revision) {
    return this.update('claim', s => {
      this.permitted(s);
      assert(!s.claim, 'Already claimed. Reconcile the existing owner first');
      assert.equal(s.revision, revision, 'Stale projection');
      assert.equal(supervisor, s.grant.supervisor, 'Wrong supervisor');
      const item = this.plan.items[s.index];
      assert(item, 'Scope complete');
      checkSnapshot(this.plan, snapshot);
      assert(same(snapshot, s.baseline) && snapshot.branch === s.baseline.branch, 'Integration baseline moved');
      this.verifyReceipts(s);
      const started = new Date().toISOString();
      const claim = { id: randomUUID(), generation: ++s.generation, plan: this.id, item: item.id,
        version: item.version, stage: s.stage, supervisor, started, heartbeat: started,
        deadline: Date.now() + this.plan.policy.timeoutMinutes * 60000, baseline: s.baseline.head,
        candidate: s.candidate?.tree ?? null, authority: hash(s.grant), revision: s.revision };
      s.claim = claim;
      return claim;
    });
  }

  assignment(id) {
    const s = this.state();
    this.permitted(s);
    assert.equal(s.claim?.id, id);
    const { stage } = s;
    const checks = Object.fromEntries(this.plan.stages[stage].map(key => [key, this.plan.checks[key]]));
    return { claim: s.claim, item: this.plan.items[s.index], policy: this.plan.policy, checks,
      environment: this.plan.environment, precedence: this.plan.precedence, sources: this.plan.sources,
      baseline: s.baseline.tree, candidate: s.candidate, findings: stage === 'implement' ? s.findings : [] };
  }

  heartbeat(id) {
    this.update('heartbeat', s => {
      this.permitted(s);
      assert(s.claim?.id === id && Date.now() < s.claim.deadline);
      s.claim.heartbeat = new Date().toISOString();
      return { id };
    });
  }

  retry(s, reason) {
    const key = s.stage + '/' + s.fixes;
    s.attempts[key] = (s.attempts[key] ?? 0) + 1;
    if (s.attempts[key] > this.plan.policy.retries) s.hold = 'Infrastructure allowance exhausted';
    if (s.lastFailure === reason) s.hold = 'Repeat failure without new evidence';
    s.lastFailure = reason;
  }

  // A timeout is never proof that a writer stopped. Only the supervisor can attest
  // isolation, preserve a patch and reconcile a lost integration acknowledgement.
  recover(proof, baseline) {
    return this.update('reconcile', s => {
      const c = s.claim;
      assert(c && proof.claim === c.id && c.supervisor === proof.supervisor);
      assert(proof.stoppedOrIsolated === true && present(proof.observation) && present(proof.workspaceDisposition));
      checkSnapshot(this.plan, baseline);
      assert(same(s.baseline, baseline), 'Baseline changed. Preserve edits and reconcile the original receipt');
      if (s.stage === 'integrate') assert(proof.confirmedNoEffect === true, 'Uncertain integration');
      this.retry(s, proof.observation);
      s.claim = null;
      return { proof: this.put(proof) };
    });
  }

  finish(report, snapshot, baseline) {
    try {
      return this.update('report', s => {
        this.permitted(s);
        const claim = s.claim;
        const stage = s.stage;
        assert(claim && claim.id === report.claim && claim.generation === report.generation, 'Stale generation');
        assert(claim.authority === hash(s.grant) && report.supervisor === claim.supervisor);
        assert(Date.now() <= claim.deadline || stage === 'integrate', 'Expired claim');
        assert(present(report.session) && !s.sessions.includes(report.session), 'Reuse of worker session');
        assert.equal(report.stage, stage);
        assert.equal(report.tree, snapshot.tree, 'Wrong candidate');
        assert.equal(report.cost, 0, 'Unapproved spending');
        checkSnapshot(this.plan, snapshot);
        checkSnapshot(this.plan, baseline);
        this.verifyReceipts(s);
        const item = this.plan.items[s.index];
        if (stage !== 'integrate') {
          assert(same(s.baseline, baseline) && baseline.branch === s.baseline.branch, 'Integration baseline moved');
        }
        if (stage === 'recheck') {
          assert(same(snapshot, baseline) && baseline.clean && snapshot.clean &&
            s.baseline.head === this.get(s.receipts.integrate).head, 'Recheck the integrated revision');
        }
        const envelope = { ...report, plan: this.id, item: item.id, head: snapshot.head,
          workspace: snapshot.workspace, issued: claim };
        const digest = this.put(envelope);
        s.sessions.push(report.session);
        if (report.result === 'pass') {
          validateChecks(this.plan, report, claim);
          assert(present(report.summary) && present(report.risks), 'Missing handoff');
          assert(!report.findings?.length, 'Unresolved findings');
          if (this.plan.kind === 'S2' && ['implement', 'review', 'qa', 'verify'].includes(stage)) {
            assert(present(snapshot.workspace) && snapshot.workspace !== baseline.workspace, 'Use an isolated workspace');
            for (const prior of Object.values(s.receipts)) {
              assert.notEqual(this.get(prior).workspace, snapshot.workspace, 'Use a fresh workspace');
            }
          }
          if (stage === 'implement') {
            const files = scope(item, s.baseline, snapshot);
            assert.equal(snapshot.head, s.baseline.head, 'Implement against assigned base');
            s.candidate = { tree: snapshot.tree, files, base: snapshot.head, artifact: report.artifact };
            assert(present(report.artifact), 'Missing immutable patch reference');
            if (s.findings.length) {
              for (const f of s.findings) {
                assert(report.dispositions?.some(d => d.id === f.id && present(d.resolution)), 'Unaddressed finding');
              }
            }
          } else {
            assert.equal(snapshot.tree, s.candidate.tree, 'Candidate changed');
            if (['review', 'qa', 'verify'].includes(stage)) assert.equal(snapshot.head, s.candidate.base, 'Wrong base');
            if (stage === 'integrate') {
              assert(same(snapshot, baseline) && baseline.clean && baseline.branch === 'main' &&
                baseline.head !== s.baseline.head, 'Unconfirmed integration');
              s.baseline = baseline;
            }
          }
          s.receipts[stage] = digest;
          s.lastFailure = null;
          if (stage === 'recheck') this.accept(s, item);
          else s.stage = next[stage];
        } else {
          assert(present(report.summary));
          if (report.result === 'hold' || stage === 'integrate' || stage === 'recheck') {
            s.hold = report.summary;
          } else if (report.result === 'infrastructure') {
            this.retry(s, report.summary);
          } else {
            assert(report.result === 'defect' && ['review', 'qa', 'verify'].includes(stage));
            assert.equal(snapshot.tree, s.candidate.tree);
            assert(report.findings.length && report.findings.every(f => present(f.id) && present(f.observation)));
            if (s.fixes >= this.plan.policy.corrections) s.hold = 'Correction allowance exhausted';
            else if (hash(report.findings) === hash(s.findings)) s.hold = 'Repeated unresolved findings';
            else {
              s.fixes++;
              s.stage = 'implement';
              s.receipts = {};
            }
            s.findings = report.findings;
          }
        }
        s.claim = null;
        return { digest, stage, item: item.id, next: s.stage, hold: s.hold };
      });
    } catch (error) {
      this.update('rejected', () => ({ digest: hash(report), reason: error.code ?? 'invalid' }));
      throw error;
    }
  }

  accept(s, item) {
    assert.equal(s.stage, 'recheck');
    const receipt = this.put({ item: item.id, version: item.version, plan: this.id,
      candidate: s.candidate, integrated: s.baseline.head, receipts: s.receipts });
    this.db.prepare('INSERT INTO accepted VALUES (?,?)').run(item.id, receipt);
    s.accepted[item.id] = receipt;
    s.index++;
    for (const boundary of this.plan.boundaries) {
      if (s.advances.some(a => a.boundary === boundary.id)) continue;
      if (!boundary.required.every(id => s.accepted[id])) break;
      const intent = { boundary: boundary.id, next: this.plan.items[s.index]?.id ?? null, head: s.baseline.head };
      this.db.prepare('INSERT INTO advancement VALUES (?,?)').run(boundary.id, hash(intent));
      s.advances.push(intent);
    }
    s.stage = s.index === this.plan.items.length ? 'complete' : 'implement';
    s.receipts = {};
    s.candidate = null;
    s.attempts = {};
    s.fixes = 0;
    s.findings = [];
  }
}
