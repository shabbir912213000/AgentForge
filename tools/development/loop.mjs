import { createInterface } from 'node:readline';
import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import assert from 'node:assert/strict';
import { Coordinator } from './coordinator.mjs';
import { confirmedIntegration, hash, snapshot, s2Plan } from './plan.mjs';

// Pull and streaming hosts share exactly the same claim and acceptance path.
// Opening the next session is the trusted host's job, never the previous worker's.
export function take(db, baseline, supervisor) {
  const status = db.status();
  assert(!status.wait, status.wait);
  const claim = db.claim(baseline, supervisor, status.revision);
  return db.assignment(claim.id);
}

export async function drive(db, host) {
  while (!db.status().wait) {
    const job = take(db, host.baseline(), host.supervisor);
    // A thrown error, lost connection or process exit leaves ownership in the store.
    const { report, candidate } = await host.execute(job);
    db.finish(report, candidate, host.baseline());
  }
  return db.status();
}

function observe(db, report, workspace) {
  const candidate = snapshot(workspace);
  if (report.stage === 'integrate' && report.result === 'pass') {
    confirmedIntegration(process.cwd(), db.state().baseline.head, candidate.head);
  }
  return candidate;
}

async function serve(db, supervisor, baseline) {
  const lines = createInterface({ input: process.stdin, terminal: false });
  const input = lines[Symbol.asyncIterator]();
  try {
    return await drive(db, { supervisor, baseline, async execute(job) {
      console.log(JSON.stringify({ job }));
      const line = await input.next();
      assert(!line.done, 'Supervisor disconnected. Claim retained');
      const { report, workspace } = JSON.parse(line.value);
      return { report, candidate: observe(db, report, workspace) };
    } });
  } finally {
    lines.close();
  }
}

const home = '.local/development';
const read = file => JSON.parse(readFileSync(file, 'utf8'));

async function main([command = 'status', arg, extra]) {
  const directory = resolve(home);
  const root = process.cwd();
  const baseline = () => snapshot(root);
  if (command === 'prepare') assert(!existsSync(directory), 'Preserve the existing plan. Check status first');
  const plan = command === 'prepare' ? s2Plan(root) : undefined;
  const db = new Coordinator(directory, plan);
  try {
    assert.equal(db.plan.kind, 'S2');
    if (command === 'prepare') {
      writeFileSync(join(directory, 'manifest.json'), JSON.stringify(plan, null, 2), { flag: 'wx' });
      writeFileSync(join(directory, 'charter.draft.json'), JSON.stringify({
        plan: hash(plan), scope: 'S2', supervisor: null, operator: null, until: null,
        maxCost: 0, approved: false, integrate: false
      }, null, 2), { flag: 'wx' });
    }
    switch (command) {
      case 'prepare': case 'status': break;
      case 'authorize': db.authorize(read(arg)); break;
      case 'next': return take(db, baseline(), arg);
      case 'serve': return await serve(db, arg, baseline);
      case 'inspect': {
        const { head, tree, clean } = snapshot(arg);
        return { head, tree, clean };
      }
      case 'finish': {
        const report = read(arg);
        db.finish(report, observe(db, report, extra), baseline());
        break;
      }
      case 'heartbeat': db.heartbeat(arg); break;
      case 'pause': db.pause(arg); break;
      case 'resume': db.resume(Number(arg)); break;
      case 'recover': db.recover(read(arg), baseline()); break;
      case 'backup': db.backup(arg); break;
      case 'restore': db.restore(read(arg), baseline()); break;
      case 'evidence': return db.get(arg);
      case 'events': return db.db.prepare('SELECT * FROM events ORDER BY seq').all();
      default: throw Error('Unknown coordinator command');
    }
    return db.status();
  } finally {
    db.close();
  }
}

if (import.meta.main) {
  try {
    const result = await main(process.argv.slice(2));
    console.log(JSON.stringify(result, null, 2));
  } catch (error) {
    console.error(error.message);
    process.exitCode = 1;
  }
}
