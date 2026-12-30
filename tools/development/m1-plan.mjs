import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { execFileSync } from 'node:child_process';
import { checks, fixedCommands, git, hash, snapshot, stages } from './plan.mjs';
import { validateDecision } from './trial/decision.mjs';

const scope = ['src/', 'tests/', 'contracts/', 'deploy/', 'docs/m1/', 'docs/fictional-run.md',
  'Directory.Packages.props', 'Directory.Build.props', '.github/workflows/s1.yml'];
const protectedCheck = 'tests/recheck.ps1';
const source = (root, file) => readFileSync(join(root, file), 'utf8').replaceAll('\r\n', '\n');
const sections = ['discovery', 'analysis', 'qualification'];

// A normalized fingerprint alone cannot prove identical Git content (modes, CRLF).
// Require a fully staged disposable candidate and compare the exact index at integration.
export function observe(root) {
  const s = snapshot(root);
  const index = () => git(root, 'ls-files', '--stage', '-z');
  const entries = index();
  assert(!git(root, 'ls-files', '--unmerged'));
  assert(!git(root, 'ls-files', '--others', '--exclude-standard'), 'Stage every candidate file');
  assert(!git(root, 'diff', '--name-only'), 'Unstaged changes');
  const blobs = Object.create(null);
  for (const entry of entries.split('\0').filter(Boolean)) {
    const match = entry.match(/^(100(?:644|755) [0-9a-f]+) 0\t(.+)$/);
    assert(match, 'Only regular tracked files are supported');
    blobs[match[2]] = match[1];
  }
  assert.equal(entries, index());
  assert.equal(git(root, 'rev-parse', 'HEAD'), s.head);
  return { ...s, index: hash(entries), blobs };
}

export function catalog(root) {
  const charter = JSON.parse(source(root, 'docs/m1-charter.json'));
  assert.equal(charter.approved, false);
  assert.equal(charter.integrate, false);
  assert.equal(charter.inference, 'included-only');
  assert.equal(charter.maxCost, 0);
  assert.equal(charter.limits.maxCost, 0);
  assert.equal(charter.limits.liveCalls, false);
  assert.deepEqual(charter.targetHours, [12, 15]);
  assert.deepEqual(charter.slices, { S3: 4, S4: 5, S5: 7, S6: 3, S8: 5 });
  assert.deepEqual(charter.separateApproval, {
    'S8.3': ['project', 'resources', 'filter', 'permittedData', 'readOnlyConnections'],
    'S8.4': ['pinnedModel', 'effort', 'connection', 'billingPolicy', 'dataPolicy', 'evaluationBudget'],
    'S8.5': ['compatibleVersions', 'providerDataPolicy', 'disclosure', 'projectEvidence', 'liveBudget']
  });
  const items = [];
  for (const name of sections) {
    const file = 'docs/backlog/' + name + '.md';
    for (const part of source(root, file).split(/^### /m).slice(1)) {
      if (!part.startsWith('S')) continue;
      const objective = part.split(/^## /m)[0].trim();
      const id = objective.split(' ')[0];
      const needs = objective.match(/^\*\*Needs\*\* — (.+)$/m)?.[1].split(/\. /)[0].match(/[ST]\d*\.\d+/g);
      assert(needs?.length && objective.includes('**Accept**'), 'Incomplete item ' + id);
      assert(needs.every(key => ['T.2', 'S2.6'].includes(key) || items.some(i => i.id === key)));
      items.push({ id, needs, file, scope, objective, version: hash(objective),
        approval: charter.separateApproval[id] ?? [] });
    }
  }
  const boundaries = Object.entries(charter.slices).map(([id, n]) => ({
    id, required: Array.from({ length: n }, (_, i) => id + '.' + (i + 1))
  }));
  assert.deepEqual(items.map(i => i.id), boundaries.flatMap(b => b.required));
  assert.deepEqual(items[0].needs, ['S2.6', 'T.2']);
  boundaries.push({ id: 'M1', required: items.map(i => i.id) });
  // Dependencies inside a commit remain explicit in the member objectives.
  // Outside dependencies require actual accepted receipts before consolidation.
  assert.deepEqual(Object.values(charter.groups).flat(), items.map(i => i.id), 'Cover each item once in order');
  const groups = Object.entries(charter.groups).map(([id, ids]) => {
    assert(ids.length);
    const members = items.filter(i => ids.includes(i.id));
    const approval = members.flatMap(i => i.approval);
    if (approval.length) assert.deepEqual(ids, [id], 'Keep each live gate separate');
    const needs = [...new Set(members.flatMap(i => i.needs).filter(key => !ids.includes(key)))];
    return { id, members: ids, version: hash(members), needs, scope, approval,
      objective: members.map(i => i.objective).join('\n\n') };
  });
  return { charter, items, groups, boundaries };
}

export function prepare(root, decision) {
  const trial = validateDecision(decision);
  const baseline = observe(root);
  assert(baseline.clean && baseline.branch === 'main', 'Commit approved preparation first on clean main');
  const { charter, items, groups, boundaries } = catalog(root);
  assert.equal(process.version, 'v' + source(root, '.node-version').trim());
  git(root, 'merge-base', '--is-ancestor', charter.s2, baseline.head);
  const drift = git(root, 'diff', '--no-renames', '--name-only', charter.s2, baseline.head).split('\n').filter(Boolean);
  assert(drift.every(p => p.startsWith('tools/development/') || p.startsWith('docs/') || p === protectedCheck),
    'Product drift since verified S2. Revalidate before preparing');
  const sources = Object.fromEntries(Object.entries(baseline.files).filter(([file]) => file === protectedCheck ||
    !scope.some(p => p.endsWith('/') ? file.startsWith(p) : file === p)));
  const tests = Object.keys(sources).filter(p => /^tools\/development\/[^/]+\.test\.mjs$/.test(p));
  for (const suite of ['coordinator', 'trial', 'm1', 'm1-cli', 'decision', 'recheck'])
    assert(tests.includes('tools/development/' + suite + '.test.mjs'));
  const result = execFileSync(process.execPath, ['--test', '--test-reporter=tap', ...tests],
    { cwd: root, encoding: 'utf8', windowsHide: true, timeout: 240000 });
  const passed = Number(result.match(/^# pass (\d+)/m)?.[1]);
  assert(passed > 17 && ['fail', 'skipped', 'cancelled', 'todo'].every(k =>
    result.split(/\r?\n/).includes('# ' + k + ' 0')), 'Incomplete offline rehearsal');
  assert.deepEqual(observe(root), baseline, 'Inputs moved during rehearsal');
  return { kind: 'M1', charter, baseline, sources, items, groups, boundaries,
    prerequisites: { 'S2.6': charter.s2, 'T.2': trial, rehearsal: { passed, result: hash(result) } },
    precedence: ['AGENTS.md', 'Accepted ADRs including amendments', 'Architecture overview', 'Item and backlog'],
    environment: { node: process.version, sdk: JSON.parse(source(root, 'global.json')).sdk.version,
      fixture: 'Isolated disposable PostgreSQL, Temporal and Chromium. No live access or paid inference.' },
    checks: { ...checks, draft: 'Check the isolated proposal against the frozen interfaces with focused offline tests',
      focused: 'pwsh -NoProfile -File tests/recheck.ps1 -Item ',
      security: 'Independently assess data, permissions, denial, replay and isolation risks' },
    stages: { ...stages, review: ['review', 'security'], qa: ['focused', 'positive', 'negative'] },
    fixedCommands: [...fixedCommands, 'focused'],
    policy: { ...charter.limits, parallel: charter.parallel } };
}

export function affectsBuild(path) {
  return /^(deploy\/|\.github\/|Directory\.)|fixture|\/(?:tsconfig(?:\.[^/]+)?\.json|[^/]+\.config\.[^/]+|packages\.lock\.json|package(?:-lock)?\.json)$|\.(?:csproj|props|targets|ps1)$/i.test(path);
}

export function requiredChecks(plan, item, stage, candidate) {
  if (stage === 'draft') return { draft: plan.checks.draft };
  const selector = plan.groups?.find(group => group.id === item)?.members.join(',') ?? item;
  const full = item === 'S8.5' || candidate?.files.some(affectsBuild);
  const keys = stage === 'recheck' && !full ? ['locked', 'client', 'focused', 'acceptance'] : plan.stages[stage];
  return Object.fromEntries(keys.map(key => [key, plan.checks[key] + (key === 'focused' ? selector : '')]));
}
