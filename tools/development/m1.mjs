import assert from 'node:assert/strict';
import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { createInterface } from 'node:readline';
import { M1Coordinator } from './m1-coordinator.mjs';
import { catalog, observe, prepare } from './m1-plan.mjs';
import { git, hash } from './plan.mjs';

const read = path => JSON.parse(readFileSync(path, 'utf8'));
const write = (file, value) => writeFileSync(file, JSON.stringify(value, null, 2), { flag: 'wx', mode: 0o600 });
const print = data => console.log(JSON.stringify(data));

function record(db, report, workspace) {
  const candidate = observe(workspace);
  // A proposal never advances the target. Its assigned input remains valid
  // while the supervisor is committing another group's checked candidate.
  const current = report.stage === 'draft' ? db.get(db.state().claims[report.claim]?.input) : observe('.');
  if (report.stage === 'integrate' && report.result === 'pass') {
    assert.equal(current.workspace, candidate.workspace, 'Submit the integration checkout');
    current.parent = git('.', 'show', '-s', '--format=%P', current.head);
  }
  return db.finish(report, candidate, current);
}

// Supervisors return one result per line, in any order. Fill free slots as soon
// as a receipt commits. Disconnects leave all unconfirmed claims in SQLite.
async function serve(db, supervisor, reservations) {
  const lines = createInterface({ input: process.stdin, terminal: false });
  const input = lines[Symbol.asyncIterator]();
  try {
    assert(!db.status().claims.length, 'Reconcile existing owners first');
    while (true) {
      const status = db.status(reservations);
      if (status.wait) return status;
      if (status.ready.length) {
        const baseline = observe('.');
        let jobs;
        try {
          jobs = db.take(baseline, supervisor, status.revision, reservations);
        } catch (error) {
          // A concurrent heartbeat advanced the revision. The failed transaction
          // issued nothing. Reload both authority and readiness before claiming.
          if (error.code === 'ERR_ASSERTION' && error.message.startsWith('Stale projection')) continue;
          throw error;
        }
        for (const job of jobs) print({ job });
      } else if (!status.claims.length) return status;
      const line = await input.next();
      assert(!line.done, 'Supervisor disconnected. Claims retained');
      const { report, workspace } = JSON.parse(line.value);
      print({ receipt: record(db, report, workspace) });
    }
  } finally {
    lines.close();
  }
}

async function main([command = 'status', arg, extra]) {
  const directory = resolve('.local/development-m1');
  if (command === 'draft') return catalog('.');
  if (command === 'inspect') {
    const { head, tree, index, clean } = observe(arg);
    return { head, tree, index, clean };
  }
  let plan;
  if (command === 'prepare') {
    assert(!existsSync(join(directory, 'progress.sqlite')), 'Preserve the existing M1 store');
    plan = prepare('.', read(arg));
  }
  const db = new M1Coordinator(directory, plan);
  try {
    if (plan) {
      write(join(directory, 'manifest.json'), plan);
      write(join(directory, 'charter.draft.json'), { ...plan.charter, plan: hash(plan) });
    }
    switch (command) {
      case 'prepare': case 'status': break;
      case 'authorize': db.authorize(read(arg)); break;
      case 'freeze': db.freeze(read(arg), observe('.')); break;
      case 'next': case 'batch':
        return db.take(observe('.'), arg, db.status().revision, extra ? read(extra) : {},
          command === 'next' ? 1 : Infinity);
      case 'serve': return await serve(db, arg, extra ? read(extra) : {});
      case 'assignment': return db.assignment(arg);
      case 'finish': record(db, read(arg), extra); break;
      case 'gate': db.gate(read(arg), observe('.')); break;
      case 'heartbeat': db.heartbeat(arg); break;
      case 'pause': db.pause(arg); break;
      case 'resume': db.resume(Number(arg)); break;
      case 'recover': {
        const proof = read(arg);
        db.recover(proof, db.state().claims[proof.claim]?.stage === 'draft' ? null : observe('.'));
        break;
      }
      case 'backup': db.backup(arg); break;
      case 'restore': {
        const observed = observe('.');
        observed.parent = git('.', 'show', '-s', '--format=%P', observed.head);
        db.restore(read(arg), observed);
        break;
      }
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
  try { print(await main(process.argv.slice(2))); }
  catch (error) {
    console.error(error instanceof SyntaxError ? 'Invalid JSON' : error.message);
    process.exitCode = 1;
  }
}
