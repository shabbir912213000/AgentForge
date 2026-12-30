import { execFileSync } from 'node:child_process';
import { mkdtempSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import assert from 'node:assert/strict';
import { Coordinator } from '../coordinator.mjs';
import { drive } from '../loop.mjs';
import { hash } from '../plan.mjs';

export function tree(value, head = 'base') {
  const files = { 'limits.json': hash(value), 'policy.md': hash('fictional') };
  return { head, branch: 'main', tree: hash(files), files, clean: true };
}

export function fixture() {
  const directory = mkdtempSync(join(tmpdir(), 'development-drill-'));
  const baseline = tree('{}');
  const plan = { kind: 'fictional', baseline, sources: { 'policy.md': baseline.files['policy.md'] },
    prerequisites: {}, fixedCommands: ['unit'], checks: { unit: 'worker.mjs unit', review: 'Inspect settings', positive: 'Allow boundary',
      negative: 'Reject negatives and above limit', verify: 'Match all limits', integrate: 'Check simulated target' },
    stages: { implement: ['unit'], review: ['review'], qa: ['positive', 'negative'],
      verify: ['verify'], integrate: ['integrate'], recheck: ['verify'] },
    policy: { corrections: 3, retries: 2, timeoutMinutes: 2, stop: 'fictional scope complete' },
    items: [1, 2].map(n => ({ id: 'F' + n, version: '1', scope: ['limits.json'], needs: n === 1 ? [] : ['F1'],
      objective: 'Accept zero through ' + n * 10 + ' and reject all other integer quantities' })),
    boundaries: [{ id: 'A', required: ['F1'] }, { id: 'B', required: ['F2'] }] };
  const db = new Coordinator(directory, plan);
  const grant = { approved: true, integrate: true, maxCost: 0, operator: 'fixture', supervisor: 'simulator',
    scope: 'fictional', plan: db.id, until: Date.now() + 60000 };
  db.authorize(grant);
  return { directory, db, plan, grant };
}

export function simulate(directory) {
  const target = join(directory, 'target.json');
  const baseline = () => {
    try { return JSON.parse(readFileSync(target)); }
    catch (error) { if (error.code === 'ENOENT') return tree('{}'); throw error; }
  };
  const artifact = id => join(directory, id + '.json');
  return { supervisor: 'simulator', baseline, execute(job) {
    const { claim, candidate } = job;
    const cwd = join(directory, claim.id);
    mkdirSync(cwd);
    const input = candidate?.tree ?? baseline().tree;
    const source = input === tree('{}').tree ? '{}' : readFileSync(artifact(input), 'utf8');
    const path = join(cwd, 'limits.json');
    writeFileSync(path, source);
    const result = JSON.parse(execFileSync(process.execPath, [fileURLToPath(new URL('worker.mjs', import.meta.url))], {
      cwd, windowsHide: true, encoding: 'utf8', input: JSON.stringify({ role: claim.stage, item: claim.item,
        repair: job.findings.length > 0, checks: Object.keys(job.checks) })
    }));
    const value = readFileSync(path, 'utf8');
    const observed = tree(value, claim.stage === 'integrate' ? 'integrated-' + claim.item : baseline().head);
    if (claim.stage === 'implement') writeFileSync(artifact(observed.tree), value, { flag: 'wx' });
    if (claim.stage === 'integrate') writeFileSync(target, JSON.stringify(observed));
    const report = { ...result, claim: claim.id, supervisor: claim.supervisor, stage: claim.stage,
      generation: claim.generation, result: result.findings.length ? 'defect' : 'pass', cost: 0,
      tree: observed.tree, artifact: observed.tree, summary: 'Fictional limits exercise', risks: 'Simulation only' };
    return { report, candidate: observed };
  } };
}

if (import.meta.main) {
  const { directory, db } = fixture();
  try {
    const result = await drive(db, simulate(directory));
    assert.equal(result.stage, 'complete');
    assert.deepEqual(result.advances.map(a => a.boundary), ['A', 'B']);
    assert.equal(db.state().generation, 14);
    console.log(JSON.stringify({ directory, assignments: db.state().generation, ...result }, null, 2));
  } finally { db.close(); }
}
