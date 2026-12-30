import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { M1Coordinator } from './m1-coordinator.mjs';
import { observe } from './m1-plan.mjs';
import { checks, fixedCommands, git, hash, stages } from './plan.mjs';

const cli = fileURLToPath(new URL('./m1.mjs', import.meta.url));
const supervisor = 'fictional-host';
const item = 'Demo.1';

test('CLI retains disconnected claims, accepts peers out of order and rechecks the exact commit', t => {
  const root = mkdtempSync(join(tmpdir(), 'm1-cli-'));
  t.after(() => rmSync(root, { recursive: true, force: true, maxRetries: 3 }));
  // Isolate Git even when launched from a hook with an inherited index or worktree.
  const env = process.env;
  process.env = Object.fromEntries(Object.entries(env).filter(([name]) => !/^GIT_/i.test(name)));
  t.after(() => { process.env = env; });
  Object.assign(process.env, { GIT_CONFIG_NOSYSTEM: '1', GIT_CONFIG_GLOBAL: join(root, 'empty'),
    GIT_ALLOW_PROTOCOL: 'file', GIT_AUTHOR_NAME: 'Fixture', GIT_COMMITTER_NAME: 'Fixture',
    GIT_AUTHOR_EMAIL: 'fixture@example.invalid', GIT_COMMITTER_EMAIL: 'fixture@example.invalid' });
  const main = join(root, 'integration');
  git(root, 'init', '-b', 'main', main);
  writeFileSync(join(main, '.gitignore'), '.local/\n');
  writeFileSync(join(main, '.gitattributes'), '* -text\n');
  git(main, 'add', '.');
  git(main, 'commit', '-m', 'Fictional baseline');
  function clone(name) {
    const dir = join(root, name);
    git(root, 'clone', '--no-local', main, dir);
    return dir;
  }
  function stage(dir, contents = 'sample\n') {
    writeFileSync(join(dir, 'sample.txt'), contents);
    git(dir, 'add', 'sample.txt');
    return dir;
  }
  function run(...args) {
    const result = spawnSync(process.execPath, [cli, ...args], {
      cwd: main, windowsHide: true, encoding: 'utf8', input: '', timeout: 30000
    });
    if (result.error) throw result.error;
    if (result.status !== 0) throw Error(result.stderr);
    return JSON.parse(result.stdout);
  }
  function input(name, value) {
    const path = join(root, name + '.json');
    writeFileSync(path, JSON.stringify(value));
    return path;
  }

  // Seed only this disposable SQLite store. No trial, preparation, or check execution.
  const baseline = observe(main);
  const charter = { slices: { Demo: 1 }, s2: baseline.head, limits: { timeoutMinutes: 5 },
    separateApproval: {} };
  const plan = { kind: 'M1', baseline, charter, sources: baseline.files, prerequisites: {},
    items: [{ id: item, needs: [], scope: ['sample.txt'], version: hash(item), approval: [] }],
    boundaries: [{ id: 'M1', required: [item] }], policy: { ...charter.limits, parallel: 2 },
    checks: { ...checks, focused: 'fictional recheck ' }, stages, fixedCommands: [...fixedCommands, 'focused'] };
  new M1Coordinator(join(main, '.local', 'development-m1'), plan).close();
  run('authorize', input('grant', { ...charter, plan: hash(plan), scope: 'M1', operator: 'fixture',
    supervisor, approved: true, integrate: true, parallel: 2, maxCost: 0, until: Date.now() + 300000 }));
  assert.throws(() => run('serve', supervisor), /Supervisor disconnected/);
  const [owner] = run('status').claims;
  assert.equal(owner.stage, 'implement');
  const implementation = run('assignment', owner.id);
  const proposal = stage(clone('implementation'));
  const candidate = run('inspect', proposal);
  assert.equal(candidate.head, baseline.head);
  assert.notEqual(candidate.index, baseline.index);

  function finish({ claim, checks }, workspace) {
    const report = { claim: claim.id, generation: claim.generation, stage: claim.stage, supervisor,
      tree: candidate.tree, session: claim.stage, summary: 'Simulated', risks: 'Offline only',
      result: 'pass', cost: 0, artifact: hash('fictional patch') + '.patch',
      checks: Object.entries(checks).map(([id, command]) => ({ id, command,
        start: claim.started, end: claim.started, environment: 'fixture', observation: 'Simulated',
        passed: 1, failed: 0, skipped: 0, exit: 0 })) };
    return run('finish', input(claim.stage, report), workspace);
  }
  finish(implementation, proposal);
  const peers = run('batch', supervisor);
  assert.deepEqual(peers.map(job => job.claim.stage).sort(), ['qa', 'review']);
  const [first, second] = peers;
  const secondDir = stage(clone(second.claim.stage), 'sample\r\n');
  const drift = run('inspect', secondDir);
  assert.equal(drift.tree, candidate.tree);
  assert.notEqual(drift.index, candidate.index);
  assert.throws(() => finish(second, secondDir), /Candidate changed/);
  const waiting = finish(second, stage(secondDir));
  assert.deepEqual(waiting.claims, [first.claim]);
  assert.deepEqual(waiting.ready, []);
  finish(first, stage(clone(first.claim.stage)));
  const next = () => run('next', supervisor)[0];
  const verify = next();
  assert.equal(verify.claim.stage, 'verify');
  assert.equal(verify.checks.regression, checks.regression);
  finish(verify, stage(clone('verify')));
  const integration = next();
  assert.equal(integration.claim.stage, 'integrate');
  git(stage(main), 'commit', '-m', 'Integrate fictional sample');
  const head = git(main, 'rev-parse', 'HEAD');
  assert.deepEqual(finish(integration, main).accepted, {});
  const recheck = next();
  assert.equal(recheck.claim.stage, 'recheck');
  assert.equal(recheck.claim.baseline, head);
  assert.deepEqual(recheck.checks, { locked: checks.locked, client: checks.client,
    focused: 'fictional recheck ' + item, acceptance: checks.acceptance });
  const done = finish(recheck, clone('recheck'));
  assert.equal(done.stage, 'complete');
  const receipt = run('evidence', done.accepted[item]);
  assert.equal(receipt.integrated, head);
  assert.equal(receipt.candidate.index, candidate.index);
  assert.equal(run('evidence', receipt.receipts.recheck).head, head);
});
