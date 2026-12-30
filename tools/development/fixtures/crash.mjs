import { Coordinator } from '../coordinator.mjs';
import { take } from '../loop.mjs';
import { simulate } from './rehearsal.mjs';
import { writeFileSync } from 'node:fs';
import { join } from 'node:path';

const [directory, at] = process.argv.slice(2);
const db = new Coordinator(directory);
const host = simulate(directory);
const job = take(db, host.baseline(), host.supervisor);
if (at === 'assigned') process.exit(71);
const output = host.execute(job);
if (at === 'edited') process.exit(72);
writeFileSync(join(directory, 'saved.json'), JSON.stringify(output));
if (at === 'checked') process.exit(73);
db.finish(output.report, output.candidate, host.baseline());
process.exit(74);
