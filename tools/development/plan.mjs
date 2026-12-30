import { createHash } from 'node:crypto';
import { execFileSync } from 'node:child_process';
import { lstatSync, readFileSync, realpathSync } from 'node:fs';
import { join } from 'node:path';
import assert from 'node:assert/strict';
import { dryRun } from './trial/trial.mjs';

export const hash = data => createHash('sha256').update(
  Buffer.isBuffer(data) ? data : JSON.stringify(data)).digest('hex');

export function git(root, ...args) {
  return execFileSync('git', args, { cwd: root, encoding: 'utf8', windowsHide: true,
    stdio: ['ignore', 'pipe', 'pipe'] }).trimEnd();
}

// Include new source files, exclude ignored credentials, build output and coordinator state.
// Reject links so the snapshot cannot accidentally include a file outside the checkout.
export function snapshot(root) {
  const head = git(root, 'rev-parse', 'HEAD');
  const branch = git(root, 'branch', '--show-current');
  const files = Object.create(null);
  const paths = git(root, 'ls-files', '-z', '--cached', '--others', '--exclude-standard').split('\0').filter(Boolean);
  for (const path of [...new Set(paths)].sort()) {
    let file = root;
    try {
      for (const part of path.split('/')) {
        file = join(file, part);
        assert(!lstatSync(file).isSymbolicLink(), 'Linked input refused');
      }
      assert(lstatSync(file).isFile(), 'Expected a regular file');
      const data = readFileSync(file);
      // Match the repository's LF checkout convention for text on Windows.
      const text = data.toString('utf8');
      files[path] = hash(data.includes(0) || !Buffer.from(text).equals(data)
        ? data : Buffer.from(text.replaceAll('\r\n', '\n')));
    } catch (e) {
      if (e.code !== 'ENOENT') throw e;
    }
  }
  const clean = !git(root, 'status', '--porcelain', '--untracked-files=all');
  assert.equal(head, git(root, 'rev-parse', 'HEAD'), 'HEAD moved during snapshot');
  const workspace = hash(realpathSync.native(root));
  return { head, branch, files, tree: hash(files), clean, workspace };
}

export function confirmedIntegration(root, previous, current) {
  git(root, 'merge-base', '--is-ancestor', previous, current);
  assert.equal(git(root, 'rev-parse', 'HEAD'), current);
}

export const checks = {
  unit: 'dotnet restore --locked-mode && dotnet test --no-restore --filter Category!=Acceptance',
  console: 'npm --prefix src/console ci && npm --prefix src/console test',
  review: 'Independent review of the diff against the item, ADRs, access boundaries, data handling and failure behavior',
  positive: 'Drive the item acceptance journey through public interfaces and compare observable results',
  negative: 'Exercise each denial, race and recovery case specified by the item',
  locked: 'dotnet restore --locked-mode && dotnet build --no-restore && dotnet format --no-restore --verify-no-changes',
  client: 'npm --prefix src/console ci && npm --prefix src/console run generate && npm --prefix src/console run lint && npm --prefix src/console run build && npm --prefix src/console exec -- playwright install chromium --only-shell',
  regression: 'pwsh -NoProfile -File tests/verify.ps1',
  integrate: 'Confirm authorized integration on main at the exact reviewed tree',
  acceptance: 'Repeat item acceptance and denial checks on the assigned revision'
};

export const fixedCommands = ['unit', 'console', 'locked', 'client', 'regression'];

export const stages = {
  implement: ['unit', 'console'], review: ['review'], qa: ['positive', 'negative'],
  verify: ['locked', 'client', 'regression', 'acceptance'], integrate: ['integrate'],
  recheck: ['locked', 'client', 'regression', 'acceptance']
};

export function changes(base, next) {
  return [...new Set([...Object.keys(base), ...Object.keys(next)])]
    .filter(path => base[path] !== next[path]).sort();
}

const evidence = 'docs/s1-evidence.md';
const foundation = 'docs/backlog/foundation.md';
const allowed = ['src/', 'tests/', 'contracts/', 'deploy/', 'docs/s2/', 'docs/fictional-run.md',
  'Directory.Packages.props', 'Directory.Build.props', '.github/workflows/s1.yml'];

function rehearse(root) {
  const result = execFileSync(process.execPath, ['--test', '--test-reporter=tap',
    'tools/development/trial.test.mjs', 'tools/development/coordinator.test.mjs'], {
    cwd: root, encoding: 'utf8', windowsHide: true, timeout: 180000
  });
  const passed = Number(result.match(/^# pass (\d+)/m)?.[1]);
  assert(passed >= 17 && ['fail', 'skipped', 'cancelled', 'todo'].every(k =>
    result.split(/\r?\n/).includes('# ' + k + ' 0')), 'Incomplete fictional rehearsal');
  return { passed, runtime: process.version, result };
}

export function s2Plan(root) {
  const baseline = snapshot(root);
  assert.equal(baseline.branch, 'main');
  const read = path => readFileSync(join(root, path), 'utf8');
  const trial = dryRun();
  const backlog = read(foundation);
  const sources = Object.fromEntries(Object.entries(baseline.files).filter(([path]) =>
    !allowed.some(prefix => prefix.endsWith('/') ? path.startsWith(prefix) : path === prefix)));
  const items = Array.from({ length: 6 }, (_, i) => {
    const id = 'S2.' + (i + 1);
    const body = backlog.split('### ' + id + ' · ')[1]?.split('\n### ')[0].trim();
    assert(body?.includes('**Accept**') && body.includes('**Defer**'), 'Missing ' + id);
    return { id, version: hash(body), objective: body, needs: i ? ['S2.' + i] : ['S1.1', 'T.1'],
      scope: allowed, conflicts: ['checkout', 'migrations', 'contracts', 'generated client', 'locks'] };
  });
  const fingerprint = read(evidence).match(/Reviewed fingerprint .([A-F0-9]{64})/)?.[1];
  assert(fingerprint, 'Missing reviewed S1 evidence');
  const actual = execFileSync('pwsh', ['-NoProfile', '-File', 'tests/candidate.ps1'], {
    cwd: root, encoding: 'utf8', windowsHide: true, stdio: ['ignore', 'pipe', 'pipe']
  }).trim();
  assert.equal(actual, fingerprint, 'Revalidate S1 baseline before planning');
  const rehearsal = rehearse(root);
  const after = snapshot(root);
  assert.deepEqual(after, baseline, 'Checkout changed during rehearsal');
  return {
    kind: 'S2', baseline, sources, localChanges: git(root, 'status', '--porcelain', '--untracked-files=all'),
    precedence: ['AGENTS.md', 'Accepted ADRs with later amendments', 'Architecture overview', foundation],
    prerequisites: { 'S1.1': { fingerprint, evidence: sources[evidence] }, 'T.1': trial.digest, rehearsal },
    environment: { node: read('.node-version').trim(), dotnet: JSON.parse(read('global.json')).sdk.version,
      fixture: 'Fictional installation only. Fresh disposable profiles, restore from locks, PowerShell 7.4+, Docker Linux and Playwright Chromium.',
      reset: 'Use tests/verify.ps1 cleanup. Never reset a development or live database.' },
    checks, fixedCommands, stages, items, boundaries: [{ id: 'S2', required: items.map(i => i.id) }],
    policy: { corrections: 3, retries: 2, timeoutMinutes: 60, parallel: 1, maxCost: 0,
      authority: 'Local development only. No external writes, live models, secrets or deployments. Separate integration authority.',
      stop: 'S2 only. S3 requires a completed live trial and operator Continue.' }
  };
}
