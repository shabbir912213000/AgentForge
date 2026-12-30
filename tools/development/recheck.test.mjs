import { test } from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { copyFileSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

// Copy only the runner and its path definitions. No actual fixture, Docker or .NET commands.
function run(t, scenario, item = 'S3.1') {
  const root = mkdtempSync(join(tmpdir(), 'fictional recheck '));
  t.after(() => rmSync(root, { recursive: true, force: true }));
  for (const file of ['tests/recheck.ps1', 'deploy/profile.ps1']) {
    mkdirSync(join(root, file.split('/')[0]));
    copyFileSync(new URL('../../' + file, import.meta.url), join(root, file));
  }
  writeFileSync(join(root, 'calls'), '');
  writeFileSync(join(root, 'deploy/fixture.ps1'), `
    param($Action)
    . ./deploy/profile.ps1
    Add-Content calls "$Action $env:AF_DISPOSABLE"
    if ($project -notmatch '^agentforge-test-[a-f0-9]{32}$' -or $env:AF_DISPOSABLE -eq ('a' * 32) -or
        $env:AF_OWNER -or $env:AF_SERVICE -or $env:AF_CONNECTOR_KEY) { throw 'Unsafe fixture environment' }
    if ($Action -eq 'build') {
        New-Item -Type Directory $directory | Out-Null
        New-Item -Type File $file,$connectorFile | Out-Null
        'AF_SERVICE=fictional','AF_ID=example' | Set-Content $serviceFile
    }
    if ($Action -eq $env:SCENARIO) {
        $env:AF_DISPOSABLE = $null
        throw "Failed $Action"
    }

    function global:dotnet {
        $id = $args[4] -creplace '^Category=Acceptance&Slice=', ''
        Add-Content calls "$id-$env:TEST_PROFILE $env:AF_DISPOSABLE"
        if ($env:AF_PROFILE -ne 'hybrid' -or $env:AF_ID -ne 'example' -or $env:AF_SERVICE -ne 'fictional' -or
            $env:TEST_COMPOSE_ARGS -ne ($compose -join ' ') -or $env:TEST_ROOT -ne "$PWD" -or
            $env:TEST_CONNECTOR_FILE -ne (Join-Path $PWD $connectorFile)) { throw 'Wrong test environment' }
        $log = "$id-$env:TEST_PROFILE.trx"
        $path = Join-Path $PWD $directory
        $expected = "test tests/AgentForge.Tests --no-build --filter Category=Acceptance&Slice=$id"
        if ($args.Count -ne 9 -or "$args" -cne "$expected --results-directory $path --logger trx;LogFileName=$log") {
            throw 'Wrong test command'
        }
        $cases = @('Passed')
        if ($id -eq $env:LAST_ITEM -and $env:TEST_PROFILE -eq 'compose') {
            switch ($env:SCENARIO) {
                missing { return }
                empty { $cases = @() }
                skipped { $cases += 'NotExecuted' }
                failed { $cases += 'Failed' }
            }
        }
        $results = foreach ($outcome in $cases) { "<UnitTestResult outcome='$outcome'/>" }
        $passed = @($cases -eq 'Passed').Count
        $skipped = @($cases -eq 'NotExecuted').Count
        $failed = @($cases -eq 'Failed').Count
        "<TestRun xmlns='http://microsoft.com/schemas/VisualStudio/TeamTest/2010'>
            <Results>$results</Results><ResultSummary outcome='Completed'>
            <Counters total='$($cases.Count)' executed='$($passed + $failed)' passed='$passed' failed='$failed' notExecuted='$skipped'/>
            </ResultSummary></TestRun>" | Set-Content (Join-Path $path $log)
    }
  `);
  const result = spawnSync('pwsh', ['-NoProfile', '-NonInteractive', '-File', 'tests/recheck.ps1', '-Item', item], {
    cwd: root, encoding: 'utf8', windowsHide: true, timeout: 30000,
    env: { ...process.env, SCENARIO: scenario, LAST_ITEM: item.split(',').at(-1), AF_DISPOSABLE: 'a'.repeat(32),
      AF_OWNER: 'inherited', AF_CONNECTOR_KEY: 'inherited', AF_SERVICE: 'inherited' }
  });
  assert.ifError(result.error);
  const calls = readFileSync(join(root, 'calls'), 'utf8').trim().split(/\r?\n/).filter(Boolean);
  if (calls.length) {
    const id = calls[0].split(' ')[1];
    assert.match(id, /^[a-f0-9]{32}$/);
    for (const call of calls) assert.equal(call.split(' ')[1], id);
    const files = readdirSync(join(root, '.local', 'agentforge-test-' + id));
    assert.deepEqual(files.filter(file => file.endsWith('.env')), []);
  }
  return { ...result, calls: calls.map(call => call.split(' ')[0]) };
}

const setup = ['build', 'infra', 'migrate'];
test('Recheck runs only the exact fictional slice on both profiles of a fresh project', t => {
  const result = run(t, 'pass', 'S8.5');
  assert.equal(result.status, 0, result.stderr);
  assert.deepEqual(result.calls, [...setup, 'S8.5-hybrid', 'S8.5-compose', 'down']);
});

test('A group shares one fixture and checks every item separately on both profiles', t => {
  const result = run(t, 'pass', 'S3.1,S3.2,S3.3');
  assert.equal(result.status, 0, result.stderr);
  assert.deepEqual(result.calls, [...setup, 'S3.1-hybrid', 'S3.2-hybrid', 'S3.3-hybrid',
    'S3.1-compose', 'stop', 'S3.2-compose', 'stop', 'S3.3-compose', 'down']);
  for (const item of ['S3.1', 'S3.2', 'S3.3']) {
    for (const profile of ['hybrid', 'compose']) assert(result.stdout.includes(item + ' ' + profile + ' passed 1'));
  }
});

for (const scenario of ['missing', 'empty', 'skipped', 'failed']) {
  test(`Earlier passing items and profiles cannot hide a bad report (${scenario})`, t => {
    const result = run(t, scenario, 'S3.1,S3.2');
    assert.notEqual(result.status, 0);
    assert.deepEqual(result.calls, [...setup, 'S3.1-hybrid', 'S3.2-hybrid', 'S3.1-compose', 'stop', 'S3.2-compose', 'down']);
    assert.match(result.stdout, /S3\.2 hybrid passed 1/);
    assert.match(result.stdout, /S3\.1 compose passed 1/);
    assert.doesNotMatch(result.stdout, /S3\.2 compose passed/);
  });
}

test('Teardown remains scoped to the disposable project after setup or stop failures', t => {
  const incomplete = run(t, 'infra');
  assert.notEqual(incomplete.status, 0);
  assert.deepEqual(incomplete.calls, ['build', 'infra', 'down']);
  const interrupted = run(t, 'stop', 'S3.1,S3.2');
  assert.notEqual(interrupted.status, 0);
  assert.deepEqual(interrupted.calls, [...setup, 'S3.1-hybrid', 'S3.2-hybrid', 'S3.1-compose', 'stop', 'down']);
});

test('Empty, duplicate, malformed and out-of-scope selections fail before setup', t => {
  for (const item of ['', 'S3.1,', 'S3.1,,S3.2', 'S3.1,S3.1', 'S3.1, S3.2', 's3.1', 'S3.1,S7.1', 'S3.1|Slice=S3.2']) {
    const rejected = run(t, 'pass', item);
    assert.notEqual(rejected.status, 0, item);
    assert.deepEqual(rejected.calls, [], item);
  }
});
