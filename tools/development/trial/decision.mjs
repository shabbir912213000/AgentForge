import { createHash } from 'node:crypto';
import { readFileSync } from 'node:fs';
import { assignments, cases, dryRun, preflight, schema } from './trial.mjs';

const hash = value => createHash('sha256').update(JSON.stringify(value)).digest('hex');
const text = value => typeof value === 'string' && value.trim().length > 0;
const reference = value => text(value) && /^[a-f0-9]{64}$/.test(value);
const positive = n => Number.isSafeInteger(n) && n > 0;
const pinned = value => text(value) &&
  !/(^|[^a-z])(simulated|fictional|mock|fake|dry-run|unknown|latest|default|auto|placeholder|fixture)([^a-z]|$)/i.test(value);
const matches = (value, shape) => value && typeof value === 'object' && !Array.isArray(value) &&
  Object.keys(value).length === Object.keys(shape).length &&
  Object.keys(shape).every(key => Object.hasOwn(value, key));

export function decisionTemplate() {
  return {
    version: 1, trial: dryRun().digest, live: false,
    operator: null, approvedAt: null, approvalRef: null,
    config: {
      model: null, modelVersion: null, effort: null, connection: null, route: null,
      entitlement: null, policy: null, approval: null, noOverage: null, quotaCalls: null,
      rateRef: null, validFrom: null, validUntil: null, inputRate: null, outputRate: null,
      expectedInput: null, expectedOutput: null, maxInput: null, maxOutput: null,
      otherUnitBound: null, cap: null, spent: null, reserved: null
    },
    attempts: assignments().map(({ label, payload }) => ({
      label, input: hash(payload), evidenceRef: null, startedAt: null, endedAt: null,
      inputTokens: null, outputTokens: null, reservation: null, charge: null,
      status: null, verdict: null, reviewed: false, disposition: null
    })),
    actualSpend: null, decision: null, decidedAt: null, decisionRef: null, rationale: null
  };
}

class Hold extends Error {}
function check(ok, reason) {
  if (!ok) throw new Hold('T.2 held. ' + reason);
}

function checkIncludedConfig(c) {
  check([c.model, c.modelVersion, c.effort, c.connection].every(pinned) && reference(c.rateRef) &&
    positive(c.validFrom) && positive(c.validUntil) && c.validUntil > c.validFrom,
    'Supply the pinned configuration and effective rates.');
  // T.1 also models paid routes. This M1 permits only included subscription usage.
  check(c.route === 'subscription' && c.entitlement === 'included' && c.policy === 'included-only' &&
    c.noOverage === true, 'Require confirmed included subscription usage with overage disabled.');
  check([c.inputRate, c.outputRate, c.otherUnitBound, c.cap, c.spent, c.reserved].every(n => n === 0),
    'Require zero rates, other charges, cap, prior spend and reservations.');
  try {
    preflight(c);
  } catch {
    throw new Hold('T.2 held. Check approval, quota and token limits.');
  }
}

function checkScores(attempts) {
  const byLabel = new Map(attempts.map(a => [a.label, a]));
  for (const c of cases) {
    const repeats = [1, 2, 3].map(n => byLabel.get(c.id + '-' + n));
    const verdicts = new Set(repeats.map(a => a.verdict).filter(Boolean));
    check(verdicts.size > 0, 'No usable verdict for ' + c.id);
    for (const a of repeats) {
      const valid = schema.properties.verdict.enum.includes(a.verdict);
      const matchesRubric = a.status === 'needs human review' && a.verdict === c.expect;
      check((a.status === 'invalid' && a.verdict === null) || (valid && (a.status === 'rubric mismatch' || matchesRubric)),
        'Missing or inconsistent score for ' + a.label);
      check(text(a.disposition) || (a.disposition === null && matchesRubric && verdicts.size === 1),
        'Account for invalid answers, mismatches and disagreements on ' + a.label);
    }
  }
}

// The trusted host checks the underlying receipts. Only hashes cross into the plan.
export function validateDecision(record) {
  const template = decisionTemplate();
  check(matches(record, template) && record.version === 1 && record.trial === template.trial &&
    record.live === true && matches(record.config, template.config), 'Expected current live trial evidence.');
  check(text(record.operator) && positive(record.approvedAt) && reference(record.approvalRef) &&
    record.decision === 'Continue' && text(record.rationale) && reference(record.decisionRef) &&
    record.decisionRef !== record.approvalRef && positive(record.decidedAt) && record.decidedAt <= Date.now(),
    'Require separate operator approval and a reasoned Continue decision.');

  const c = record.config;
  const expected = new Map(template.attempts.map(a => [a.label, a.input]));
  check(expected.size === 30 && Array.isArray(record.attempts) && record.attempts.length === expected.size,
    'Require all 30 assignments.');
  checkIncludedConfig(c);
  const receipts = new Set();
  for (const a of record.attempts) {
    check(matches(a, template.attempts[0]) && expected.has(a.label) && expected.get(a.label) === a.input,
      'Missing, duplicate or changed assignment.');
    expected.delete(a.label);
    check(reference(a.evidenceRef) && !receipts.has(a.evidenceRef) && a.reviewed === true,
      'Require unique evidence and operator review for ' + a.label);
    receipts.add(a.evidenceRef);
    check(positive(a.startedAt) && positive(a.endedAt) && a.startedAt >= record.approvedAt &&
      a.startedAt >= c.validFrom && a.startedAt < a.endedAt && a.endedAt < c.validUntil &&
      a.endedAt <= record.decidedAt, 'Check approval, rates and decision timing for ' + a.label);
    check(positive(a.inputTokens) && a.inputTokens <= c.maxInput && positive(a.outputTokens) &&
      a.outputTokens <= c.maxOutput, 'Check token usage for ' + a.label);
    check(a.reservation === 0 && a.charge === 0, 'Require zero reservation and charge for ' + a.label);
  }
  check(record.actualSpend === 0, 'Require zero actual spend for the trial.');

  checkScores(record.attempts);
  return { digest: hash(record), trial: template.trial };
}

if (import.meta.main) {
  try {
    const [mode, file, ...extra] = process.argv.slice(2);
    if (mode === 'template' && !file) console.log(JSON.stringify(decisionTemplate(), null, 2));
    else if (mode === 'validate' && file && !extra.length) {
      console.log(JSON.stringify(validateDecision(JSON.parse(readFileSync(file, 'utf8')))));
    } else throw new Hold('Use template or validate <decision.json>.');
  } catch (error) {
    console.error(error instanceof Hold ? error.message : 'T.2 held. Unable to validate private evidence.');
    process.exitCode = 1;
  }
}
