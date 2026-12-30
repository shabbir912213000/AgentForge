import { DatabaseSync } from 'node:sqlite';
import { existsSync, mkdirSync, realpathSync } from 'node:fs';
import { join } from 'node:path';
import assert from 'node:assert/strict';
import { hash } from './plan.mjs';

// A single writer updates the projection, audit trail and evidence together.
// The database is the backup unit, including content-addressed safe reports.
export class Store {
  constructor(directory, plan) {
    if (plan) mkdirSync(directory, { recursive: true, mode: 0o700 });
    this.directory = realpathSync(directory);
    const file = join(this.directory, 'progress.sqlite');
    this.db = new DatabaseSync(file, { open: false });
    assert(plan || existsSync(file), 'Prepare a plan first');
    this.db.open();
    this.db.exec('PRAGMA busy_timeout=5000; PRAGMA synchronous=FULL; PRAGMA foreign_keys=ON;');
    if (plan) this.create(plan);
    const row = this.db.prepare('SELECT * FROM manifest').get();
    this.plan = JSON.parse(row.body);
    this.id = row.id;
    assert.equal(hash(this.plan), this.id, 'Invalid plan fingerprint');
    this.restored = row.directory !== this.directory;
  }

  create(plan) {
    this.db.exec(`
      BEGIN IMMEDIATE;
      CREATE TABLE manifest(id TEXT PRIMARY KEY, directory TEXT NOT NULL, body TEXT NOT NULL);
      CREATE TABLE projection(id INTEGER PRIMARY KEY CHECK(id=1), body TEXT NOT NULL);
      CREATE TABLE events(seq INTEGER PRIMARY KEY, at TEXT NOT NULL, action TEXT NOT NULL, detail TEXT NOT NULL);
      CREATE TABLE evidence(id TEXT PRIMARY KEY, body TEXT NOT NULL);
      CREATE TABLE accepted(item TEXT PRIMARY KEY, receipt TEXT NOT NULL REFERENCES evidence(id));
      CREATE TABLE advancement(boundary TEXT PRIMARY KEY, intent TEXT NOT NULL UNIQUE);
    `);
    this.db.prepare('INSERT INTO manifest VALUES (?,?,?)').run(hash(plan), this.directory, JSON.stringify(plan));
    this.save(this.initialState(plan), 'prepared', { plan: hash(plan) });
    this.db.exec('COMMIT');
  }

  initialState(plan) {
    return { revision: 0, grant: null, pause: null, hold: null, claim: null, generation: 0,
      baseline: plan.baseline, index: 0, stage: 'implement', receipts: {}, candidate: null,
      attempts: {}, fixes: 0, findings: [], sessions: [], accepted: {}, advances: [], cost: 0 };
  }

  save(state, action, detail) {
    state.revision++;
    this.db.prepare('INSERT INTO projection VALUES(1,?) ON CONFLICT(id) DO UPDATE SET body=excluded.body')
      .run(JSON.stringify(state));
    this.db.prepare('INSERT INTO events VALUES(?,?,?,?)')
      .run(state.revision, new Date().toISOString(), action, JSON.stringify(detail));
  }

  state() {
    return JSON.parse(this.db.prepare('SELECT body FROM projection').get().body);
  }

  put(record) {
    const id = hash(record);
    this.db.prepare('INSERT OR IGNORE INTO evidence VALUES (?,?)').run(id, JSON.stringify(record));
    return id;
  }

  get(id) {
    const row = this.db.prepare('SELECT body FROM evidence WHERE id=?').get(id);
    assert(row, 'Missing evidence');
    const body = JSON.parse(row.body);
    assert.equal(hash(body), id, 'Evidence changed');
    return body;
  }

  update(action, change) {
    this.db.exec('BEGIN IMMEDIATE');
    try {
      const state = this.state();
      const detail = change(state);
      this.save(state, action, detail);
      this.db.exec('COMMIT');
      return detail;
    } catch (error) {
      this.db.exec('ROLLBACK');
      throw error;
    }
  }

  backup(path) {
    assert(!existsSync(path), 'Choose a new backup file');
    this.db.prepare('VACUUM INTO ?').run(path);
  }

  close() { this.db.close(); }
}
