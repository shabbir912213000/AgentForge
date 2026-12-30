import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { hash } from './plan.mjs';
import { affectsBuild, requiredChecks } from './m1-plan.mjs';
import { ManagedStore, checkSnapshot, scope, present, validateChecks } from './coordinator.mjs';

const fingerprint = value => typeof value === 'string' && /^[a-f0-9]{64}$/.test(value);
const exact = (a, b) => a.tree === b.tree && a.index === b.index && fingerprint(a.index);
const active = s => Object.values(s.claims);
const fixture = stage => ['qa', 'verify', 'recheck'].includes(stage);
const initial = () => ({ receipts: {}, attempts: {}, failures: {}, findings: [], defects: [], fixes: 0 });
const contains = (prefix, path) => prefix.endsWith('/') ? path.startsWith(prefix) : prefix === path;
const groups = plan => plan.groups ?? plan.items;
const members = group => group.members ?? [group.id];
const complete = (s, group) => members(group).every(id => s.accepted[id]);
const writer = stage => stage === 'implement' || stage === 'draft';
const label = id => typeof id === 'string' && /^[a-zA-Z0-9][a-zA-Z0-9_-]{0,63}$/.test(id);

function validatePaths(item, paths) {
  assert(Array.isArray(paths) && paths.length && paths.every(path =>
    typeof path === 'string' && /^[\w./-]+$/.test(path) && !path.includes('..') &&
    item.scope.some(prefix => contains(prefix, path))), 'Invalid write reservation');
}

function freePool(grant, running) {
  return grant.pools.find(p => running.filter(job => job.pool === p.id).length < p.slots)?.id;
}

// Prefix reservations are optional. A broad writer waits for every other writer.
// Migrations, contracts, dependencies and fixture configuration share one lock.
function shared(path) {
  return affectsBuild(path) || !/^(src|tests|docs)\/.+/.test(path) ||
    /^(src|tests)\/[^/]+\/$/i.test(path) ||
    /migration|snapshot|api\.d\.ts|contract|\.csproj|packages?\.|lock\.json|\.ps1|workflow|fixture/i.test(path);
}
function compatible(a, b) {
  return !(a.some(shared) && b.some(shared)) && !a.some(p => b.some(q =>
    contains(p.toLowerCase(), q.toLowerCase()) || contains(q.toLowerCase(), p.toLowerCase())));
}

function roles(w) {
  if (w.hold || w.defects.length) return [];
  if (!w.receipts.implement) return ['implement'];
  const peers = ['review', 'qa'].filter(role => !w.receipts[role]);
  if (peers.length) return peers;
  return ['verify', 'integrate', 'recheck'].filter(role => !w.receipts[role]).slice(0, 1);
}

export class M1Coordinator extends ManagedStore {
  constructor(directory, plan) {
    super(directory, plan);
    assert.equal(this.plan.kind, 'M1');
  }

  initialState(plan) {
    return { ...super.initialState(plan), stage: 'pending', claims: {}, workspaces: [],
      work: Object.fromEntries(groups(plan).map(i => [i.id, initial()])) };
  }

  item(id) {
    const item = groups(this.plan).find(i => i.id === id);
    assert(item, 'Unknown M1 item');
    return item;
  }

  member(id) {
    const item = this.plan.items.find(i => i.id === id);
    assert(item, 'Unknown member');
    return item;
  }

  // A reviewed interface bundle binds all local streams, including downstream
  // proposals. The host retains the bytes and verifies their hash in each clone.
  freeze(record, observed) {
    return this.update('contracts', s => {
      this.baseline(s, observed);
      assert(this.plan.groups && !this.stopped(s) && !s.contract && !active(s).length);
      assert(record.plan === this.id && record.head === observed.head && record.supervisor === s.grant.supervisor);
      assert(fingerprint(record.bundle) && fingerprint(record.review) && record.bundle !== record.review);
      const local = groups(this.plan).filter(group => !group.approval.length);
      assert.deepEqual(Object.keys(record.streams).sort(), local.map(group => group.id).sort());
      for (const group of local) {
        const streams = record.streams[group.id];
        assert(Array.isArray(streams) && streams.length && streams.length <= this.plan.policy.parallel);
        assert.equal(new Set(streams.map(stream => stream.id)).size, streams.length);
        const paths = [];
        for (const stream of streams) {
          assert(label(stream.id) && present(stream.task));
          validatePaths(group, stream.paths);
          assert(!stream.paths.some(p => paths.some(q => contains(p.toLowerCase(), q.toLowerCase()) ||
            contains(q.toLowerCase(), p.toLowerCase()))), 'Overlapping streams within one group');
          paths.push(...stream.paths);
        }
        s.work[group.id].drafts = {};
      }
      s.contract = this.put(record);
      return { contract: s.contract };
    });
  }

  authorize(grant) {
    return this.update('authority', s => {
      assert(s.stage !== 'complete' && !this.restored && grant.approved === true && grant.scope === 'M1' && grant.plan === this.id);
      assert(present(grant.operator) && present(grant.supervisor) && grant.supervisor !== 'simulator');
      assert(grant.maxCost === 0 && typeof grant.integrate === 'boolean');
      assert(Number.isSafeInteger(grant.until) && grant.until > Date.now());
      assert(Number.isInteger(grant.parallel) && grant.parallel > 0 && grant.parallel <= this.plan.policy.parallel);
      for (const name of ['limits', 'slices', 's2', 'separateApproval'])
        assert.deepEqual(grant[name], this.plan.charter[name]);
      if (this.plan.groups) {
        for (const name of ['groups', 'targetHours', 'inference'])
          assert.deepEqual(grant[name], this.plan.charter[name]);
        assert(Array.isArray(grant.pools) && grant.pools.length && grant.pools.every(pool =>
          label(pool.id) && Number.isInteger(pool.slots) && pool.slots > 0 && pool.slots <= 3 &&
          pool.included === true && pool.noOverage === true), 'Unverified session capacity');
        assert.equal(new Set(grant.pools.map(pool => pool.id)).size, grant.pools.length);
        assert.equal(grant.pools.reduce((sum, pool) => sum + pool.slots, 0), grant.parallel);
      }
      const owners = active(s);
      if (owners.length) {
        // Only renew an uncertain integration. Reconcile other claims first.
        assert(owners.length === 1 && owners[0].stage === 'integrate' && grant.integrate &&
          grant.reconcile === owners[0].id && grant.supervisor === owners[0].supervisor);
        if (this.plan.groups) assert(grant.pools.some(p => p.id === owners[0].pool), 'Missing integration pool');
        owners[0].authority = hash(grant);
      }
      s.stage = 'running';
      s.started ??= Date.now();
      s.grant = grant;
      return { grant: this.put(grant) };
    });
  }

  stopped(s) {
    return this.restored ? 'restore reconciliation' : s.pause || s.hold ||
      (s.stage === 'complete' ? 'M1 complete' : !s.grant ? 'no authority' :
        s.grant.until <= Date.now() ? 'expired' : null);
  }

  baseline(s, observed) {
    checkSnapshot(this.plan, observed);
    assert(observed.clean && observed.branch === 'main' && observed.head === s.baseline.head &&
      exact(observed, s.baseline), 'Integration baseline moved');
  }

  validateRestoredBaseline(s, observed, proof) {
    if (s.baseline.head === observed.head) return this.baseline(s, observed);
    const claim = s.claims[proof.reconcile];
    assert(claim?.stage === 'integrate' && observed.parent === s.baseline.head &&
      claim.baseline === s.baseline.head && observed.clean && observed.branch === 'main' &&
      exact(observed, s.work[claim.item].candidate), 'Reconcile integration before restore');
    // Preserve the old baseline and claim until the original receipt is submitted.
    this.verify(s, this.item(claim.item));
  }

  // Only local simulator work is assigned. Live approvals and attestations
  // belong to the trusted operator and cannot be manufactured by a worker.
  gate(record, observed) {
    return this.update('qualification', s => {
      this.baseline(s, observed);
      assert(!this.stopped(s) && record.plan === this.id && record.operator === s.grant.operator);
      const item = this.item(record.item), w = s.work[item.id];
      assert(item.approval.length && !w.hold && !s.accepted[item.id]);
      assert(item.needs.every(id => s.accepted[id]), 'Missing prerequisite');
      assert(!active(s).some(c => c.item === item.id || c.stage === 'integrate'));
      assert(record.head === s.baseline.head && record.approved === true && fingerprint(record.reference));
      if (item.id === 'S8.4' || item.id === 'S8.5') {
        assert(record.policy === 'included-only' && record.noOverage === true && record.maxCost === 0,
          'Only verified included inference is permitted');
        if (record.type === 'qualification') assert.equal(record.actualSpend, 0);
      }
      if (record.type === 'scope') {
        assert(!w.approval, 'Reconcile the existing scope before replacement');
        assert(item.approval.every(key => fingerprint(record.bindings?.[key])), 'Missing private scope binding');
        w.approval = this.put(record);
        return { scope: w.approval, item: item.id };
      }
      assert(record.type === 'qualification' && record.scope === w.approval && w.approval &&
        record.live === true && record.noMutation === true && record.passed === true);
      assert(record.reference !== this.get(w.approval).reference);
      assert(w.receipts.recheck && this.get(w.receipts.recheck).head === record.testedHead);
      assert(record.testedHead === record.head || record.compatible === true, 'Reconcile version movement');
      if (item.id === 'S8.4') assert(record.assignments === 48 && Number.isInteger(record.quality) &&
        record.quality >= 22 && record.quality <= 24 && record.adversarial === 12 &&
        record.mandatoryFailures === 0 && record.unsafeReady === 0 && record.unresolved === 0);
      if (item.id === 'S8.5') assert(record.compatible === true && record.implementationStarts === 0 &&
        fingerprint(record.exitEvidence) && record.disclosureApproved === true);
      w.qualification = this.put(record);
      this.accept(s, item);
      return { qualification: w.qualification, item: item.id };
    });
  }

  ready(s, reservations = {}) {
    const jobs = [], waits = {};
    const owners = active(s);
    const limit = s.grant?.parallel ?? 0;
    if (this.stopped(s)) return { jobs, waits };
    if (this.plan.groups && !s.contract) return { jobs, waits: { M1: 'freeze reviewed interfaces' } };
    const contracts = s.contract && this.get(s.contract);
    for (const item of groups(this.plan)) {
      const w = s.work[item.id];
      if (complete(s, item)) continue;
      if (w.hold) { waits[item.id] = w.hold; continue; }
      const streams = contracts?.streams[item.id] ?? [];
      const missing = streams.filter(stream => !Object.hasOwn(w.drafts, stream.id));
      if (missing.length) {
        for (const stream of missing) {
          if (!owners.some(c => c.item === item.id && c.stream === stream.id))
            jobs.push({ item: item.id, stage: 'draft', paths: stream.paths, stream: stream.id });
        }
        continue;
      }
      if (!item.needs.every(id => s.accepted[id] || this.plan.prerequisites[id])) continue;
      const wait = (item.approval.length && !w.approval && 'separate operator scope') ||
        (w.receipts.recheck && 'supervised qualification');
      if (wait) { waits[item.id] = wait; continue; }
      for (const stage of roles(w)) {
        if (owners.some(c => c.stage === stage && c.item === item.id)) continue;
        if (stage === 'integrate' && !s.grant.integrate) {
          waits[item.id] = 'integration authority';
          continue;
        }
        if (stage === 'implement' && reservations[item.id]) validatePaths(item, reservations[item.id]);
        jobs.push({ item: item.id, stage,
          paths: stage === 'implement' ? reservations[item.id] ?? item.scope : [] });
      }
    }
    const priority = ['recheck', 'integrate', 'verify', 'review', 'qa', 'implement', 'draft'];
    jobs.sort((a, b) => priority.indexOf(a.stage) - priority.indexOf(b.stage));
    const available = [];
    for (const job of jobs) {
      if (owners.length + available.length >= limit) break;
      const running = [...owners, ...available];
      if (running.some(c => c.stage === 'integrate') ||
          (job.stage === 'integrate' && running.some(c => c.stage !== 'draft'))) break;
      if (fixture(job.stage) && running.some(c => fixture(c.stage))) continue;
      if (writer(job.stage) && running.some(c =>
        writer(c.stage) && !compatible(job.paths, c.paths))) {
        // Drain conflicting proposals rather than continually starving the join.
        if (job.stage === 'implement' && running.some(c => c.stage === 'draft')) break;
        continue;
      }
      // Proposals are isolated from the target. No other role crosses integration.
      if (!writer(job.stage) && groups(this.plan).some(other => {
        const lane = s.work[other.id];
        return other.id !== job.item && !complete(s, other) && !lane.hold && !lane.receipts.recheck &&
          (lane.receipts.verify || owners.some(c => c.item === other.id && c.stage === 'verify'));
      })) continue;
      if (this.plan.groups) {
        job.pool = freePool(s.grant, running);
        assert(job.pool, 'No authorized session pool available');
      }
      available.push(job);
      if (job.stage === 'integrate') break;
    }
    return { jobs: available, waits };
  }

  status(reservations = {}) {
    const s = this.state();
    const { jobs, waits } = this.ready(s, reservations);
    return { plan: this.id, revision: s.revision, stage: s.stage, head: s.baseline.head,
      wait: this.stopped(s), waits, ready: jobs, claims: active(s), accepted: s.accepted,
      contract: s.contract, targetHours: this.plan.charter.targetHours,
      elapsedMinutes: s.started && Math.floor(((s.ended ?? Date.now()) - s.started) / 60000),
      advances: s.advances, cost: s.cost, progress: Object.fromEntries(Object.entries(s.work)
        .filter(([, w]) => w.drafts || w.fixes || w.candidate || w.hold || w.approval || w.previous || Object.keys(w.attempts).length)
        .map(([key, w]) => [key, { fixes: w.fixes, attempts: w.attempts, findings: w.findings,
          hold: w.hold, drafts: w.drafts, receipts: w.receipts, scope: w.approval, previous: w.previous }])) };
  }

  verify(s, item) {
    for (const id of item.needs) {
      if (this.plan.prerequisites[id]) continue;
      const prior = this.get(s.accepted[id]);
      assert(prior.plan === this.id && prior.item === id && prior.version === this.member(id).version);
      for (const role of Object.keys(this.plan.stages)) this.get(prior.receipts[role]);
      if (this.member(id).approval.length) this.get(prior.qualification);
    }
    const w = s.work[item.id];
    if (this.plan.groups && !item.approval.length) {
      for (const stream of this.get(s.contract).streams[item.id]) {
        const proposal = this.get(w.drafts[stream.id]);
        assert(proposal.issued.contract === s.contract && proposal.issued.stream === stream.id &&
          proposal.item === item.id && proposal.plan === this.id && proposal.result === 'pass' &&
          proposal.stage === 'draft' && proposal.issued.version === item.version, 'Stale draft');
      }
    }
    if (item.approval.length) this.get(w.approval);
    for (const [stage, digest] of Object.entries(w.receipts)) {
      const r = this.get(digest);
      assert(r.plan === this.id && r.item === item.id && r.stage === stage && r.result === 'pass' &&
        r.issued.version === item.version && exact(r, w.candidate), 'Stale receipt');
    }
  }

  take(observed, supervisor, revision, reservations = {}, count = Infinity) {
    return this.update('claim', s => {
      assert(!this.stopped(s) && supervisor === s.grant.supervisor, 'Missing current authority');
      assert.equal(revision, s.revision, 'Stale projection');
      this.baseline(s, observed);
      const jobs = this.ready(s, reservations).jobs.slice(0, count);
      assert(jobs.length, 'No ready work. Inspect status');
      return jobs.map(({ item: id, stage, paths, pool, stream }) => {
        const item = this.item(id), w = s.work[id];
        if (stage !== 'draft') this.verify(s, item);
        const now = new Date().toISOString();
        const claim = { id: randomUUID(), plan: this.id, item: id, stage, version: item.version, supervisor,
          pool, stream, contract: s.contract,
          generation: ++s.generation, started: now, heartbeat: now, paths, authority: hash(s.grant),
          baseline: s.baseline.head, input: this.put(s.baseline), candidate: w.candidate?.tree ?? null,
          deadline: Date.now() + this.plan.policy.timeoutMinutes * 60000 };
        s.claims[claim.id] = claim;
        return claim;
      });
    }).map(c => this.assignment(c.id));
  }

  assignment(id) {
    const s = this.state(), c = s.claims[id];
    assert(c && !this.stopped(s) && c.authority === hash(s.grant));
    const item = this.item(c.item), w = s.work[c.item];
    const contract = s.contract && this.get(s.contract);
    return { claim: c, item, policy: this.plan.policy, sources: this.plan.sources,
      interfaces: contract?.bundle, stream: contract?.streams[c.item]?.find(x => x.id === c.stream),
      drafts: c.stage === 'implement' && w.drafts ? Object.entries(w.drafts).map(([id, receipt]) => {
        const draft = this.get(receipt);
        return { id, receipt, base: draft.head, artifact: draft.artifact };
      }) : undefined,
      environment: this.plan.environment, precedence: this.plan.precedence,
      candidate: w.candidate, previous: w.previous, findings: c.stage === 'implement' ? w.findings : [],
      checks: requiredChecks(this.plan, c.item, c.stage, w.candidate) };
  }

  heartbeat(id) {
    this.update('heartbeat', s => {
      const c = s.claims[id];
      assert(c && !this.stopped(s) && c.authority === hash(s.grant) && Date.now() < c.deadline);
      c.heartbeat = new Date().toISOString();
      return { id };
    });
  }

  retry(w, c, reason) {
    const key = c.stage + '/' + (c.stream ?? w.fixes);
    w.attempts[key] = (w.attempts[key] ?? 0) + 1;
    if (w.attempts[key] > this.plan.policy.retries) w.hold = 'Infrastructure allowance exhausted';
    if (w.failures[key] === reason) w.hold = 'Repeated failure without new evidence';
    w.failures[key] = reason;
  }

  recover(proof, observed) {
    return this.update('reconcile', s => {
      const c = s.claims[proof.claim];
      assert(!this.restored && c && proof.supervisor === c.supervisor && proof.stoppedOrIsolated === true &&
        present(proof.observation) && present(proof.workspaceDisposition));
      if (c.stage !== 'draft') this.baseline(s, observed);
      if (c.stage === 'integrate') assert(proof.confirmedNoEffect === true, 'Uncertain integration');
      this.retry(s.work[c.item], c, proof.observation);
      if (['integrate', 'recheck'].includes(c.stage) && s.work[c.item].hold)
        s.hold = s.work[c.item].hold;
      this.release(s, c);
      return { proof: this.put(proof) };
    });
  }

  release(s, c) {
    delete s.claims[c.id];
    const w = s.work[c.item];
    if (active(s).some(owner => owner.item === c.item) || !w.defects.length || w.hold) return;
    // Both peer verdicts belong to the same frozen change. One grouped repair.
    const defects = w.defects.sort((a, b) => a.id.localeCompare(b.id));
    if (w.fixes >= this.plan.policy.corrections) w.hold = 'Correction allowance exhausted';
    else if (hash(defects) === hash(w.findings)) w.hold = 'Repeated unresolved findings';
    else {
      w.fixes++;
      w.receipts = {};
    }
    w.findings = defects;
    w.defects = [];
  }

  invalidate(w) {
    if (w.candidate) w.previous = w.candidate;
    w.candidate = null;
    w.receipts = {};
  }

  finish(report, candidate, observed) {
    try {
      return this.update('report', s => {
        const c = s.claims[report.claim];
        assert(!this.stopped(s) && c && report.generation === c.generation && report.stage === c.stage,
          'Stale or stopped claim');
        const { stage, item: id } = c;
        assert(c.supervisor === report.supervisor && c.authority === hash(s.grant));
        if (this.plan.groups) assert(report.pool === c.pool && report.contract === c.contract && c.contract === s.contract,
          'Wrong session pool or interface revision');
        assert(Date.now() <= c.deadline || stage === 'integrate', 'Expired claim');
        assert(present(report.session) && !s.sessions.includes(report.session), 'Reuse of session');
        assert(report.cost === 0 && present(report.summary) && report.tree === candidate.tree);
        checkSnapshot(this.plan, candidate);
        checkSnapshot(this.plan, observed);
        const item = this.item(id), w = s.work[id];
        if (stage !== 'draft') {
          this.verify(s, item);
          if (stage !== 'integrate' || report.result !== 'pass') this.baseline(s, observed);
        }
        if (stage !== 'integrate') {
          assert(present(candidate.workspace) && candidate.workspace !== observed.workspace &&
            !s.workspaces.includes(candidate.workspace), 'Use a fresh isolated workspace');
          s.workspaces.push(candidate.workspace);
          assert.equal(candidate.head, c.baseline, 'Wrong assigned base');
        }
        assert(fingerprint(candidate.index));
        if (!writer(stage) && (stage !== 'integrate' || report.result === 'pass'))
          assert(exact(candidate, w.candidate) && c.candidate === candidate.tree, 'Candidate changed');
        if (stage === 'recheck') {
          assert(candidate.clean && exact(candidate, observed) &&
            candidate.head === this.get(w.receipts.integrate).head, 'Wrong integrated revision');
        }
        const digest = this.put({ ...report, plan: this.id, item: id, issued: c,
          index: candidate.index, head: candidate.head, workspace: candidate.workspace });
        s.sessions.push(report.session);
        if (report.result === 'pass') {
          assert(present(report.risks) && !report.findings?.length, 'Incomplete handoff');
          const checks = requiredChecks(this.plan, id, stage, w.candidate);
          validateChecks({ ...this.plan, checks }, report, c, Object.keys(checks));
          if (item.members && !['draft', 'integrate'].includes(stage)) {
            assert.deepEqual(Object.keys(report.members ?? {}).sort(), [...item.members].sort(),
              'Require evidence for every group member');
            assert(item.members.every(key => present(report.members[key])), 'Missing member observation');
            if (checks.focused) assert(report.checks.find(check => check.id === 'focused').passed >=
              2 * item.members.length, 'Incomplete profile coverage');
          }
          if (writer(stage)) {
            const input = this.get(c.input);
            const files = scope({ scope: c.paths }, input, candidate);
            const raw = scope({ scope: c.paths }, { files: input.blobs }, { files: candidate.blobs });
            assert(!raw.some(path => Object.hasOwn(this.plan.sources, path)), 'Protected input changed');
            for (const path of raw) if (!files.includes(path)) files.push(path);
            assert(c.paths.some(shared) || !files.some(shared), 'Reserve the shared surfaces before editing');
            assert(/^[a-f0-9]{64}\.patch$/.test(report.artifact), 'Require content-addressed patch');
            if (stage === 'draft') {
              // No gate evidence. This patch survives target movement but can
              // only be used by a new implementation on the then-current HEAD.
              w.drafts[c.stream] = digest;
              this.release(s, c);
              return { digest, stage, item: id, stream: c.stream };
            }
            if (w.drafts) {
              assert(present(report.reconciliation), 'Explain reconciliation with the integrated prerequisites');
              assert.deepEqual(report.drafts, w.drafts, 'Account for every frozen proposal');
            }
            for (const finding of w.findings) {
              assert(report.dispositions?.some(d => d.id === finding.id && present(d.resolution)),
                'Unaddressed finding');
            }
            w.candidate = { tree: candidate.tree, index: candidate.index, files,
              base: c.baseline, artifact: report.artifact };
          }
          if (stage === 'integrate') {
            assert(s.grant.integrate && observed.clean && candidate.clean && observed.branch === 'main' &&
              exact(candidate, observed) && candidate.head === observed.head && observed.head !== s.baseline.head &&
              observed.parent === c.baseline, 'Unconfirmed integration');
            s.baseline = observed;
            // Never transfer even a passing review to a changed base.
            for (const [other, lane] of Object.entries(s.work)) {
              if (other !== id && !complete(s, this.item(other)) && !lane.receipts.recheck) this.invalidate(lane);
            }
          }
          w.receipts[stage] = digest;
          if (stage === 'recheck' && !item.approval.length) this.accept(s, item);
        } else if (report.result === 'hold' || stage === 'integrate' || stage === 'recheck') {
          w.hold = report.summary;
          if (stage === 'integrate' || stage === 'recheck') s.hold = report.summary;
        } else if (report.result === 'infrastructure') {
          this.retry(w, c, report.summary);
        } else {
          assert(report.result === 'defect' && ['review', 'qa', 'verify'].includes(stage));
          assert(report.findings?.length && report.findings.every(f => present(f.id) && present(f.observation)));
          assert.equal(new Set(report.findings.map(f => f.id)).size, report.findings.length, 'Duplicate finding');
          w.defects.push(...report.findings.map(f => ({ id: stage + '/' + f.id, observation: f.observation })));
        }
        this.release(s, c);
        return { digest, stage, item: id, hold: w.hold ?? null };
      });
    } catch (error) {
      this.update('rejected', () => ({ digest: hash(report), reason: error.code ?? 'invalid' }));
      throw error;
    }
  }

  accept(s, item) {
    const w = s.work[item.id];
    this.verify(s, item);
    for (const stage of Object.keys(this.plan.stages)) this.get(w.receipts[stage]);
    if (item.approval.length) this.get(w.qualification);
    // Keep canonical item identities. This entire loop and all boundary
    // transitions commit together or roll back together.
    for (const id of members(item)) {
      const member = this.member(id);
      assert(member.needs.every(key => s.accepted[key] || this.plan.prerequisites[key]), 'Missing item prerequisite');
      const receipt = this.put({ item: id, plan: this.id, version: member.version,
        group: item.id, contract: s.contract, candidate: w.candidate, receipts: w.receipts,
        integrated: this.get(w.receipts.integrate).head, approval: w.approval, qualification: w.qualification });
      this.db.prepare('INSERT INTO accepted VALUES (?,?)').run(id, receipt);
      s.accepted[id] = receipt;
    }
    for (const boundary of this.plan.boundaries) {
      if (s.advances.some(a => a.boundary === boundary.id)) continue;
      if (!boundary.required.every(id => s.accepted[id])) break;
      for (const id of boundary.required) {
        const prior = this.get(s.accepted[id]);
        assert(prior.item === id && prior.version === this.member(id).version && prior.plan === this.id);
        for (const role of Object.keys(this.plan.stages)) this.get(prior.receipts[role]);
        if (this.member(id).approval.length) this.get(prior.qualification);
      }
      const intent = { boundary: boundary.id, head: s.baseline.head,
        next: this.plan.items.find(i => !s.accepted[i.id])?.id ?? null };
      this.db.prepare('INSERT INTO advancement VALUES (?,?)').run(boundary.id, hash(intent));
      s.advances.push(intent);
      if (boundary.id === 'M1') {
        s.stage = 'complete';
        s.ended = Date.now();
      }
    }
  }
}
