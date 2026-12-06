'use strict';
const path = require('node:path');
const { spawnSync } = require('node:child_process');
const args = process.argv.includes('--syntax-only') ? ['--check', path.join(__dirname, 'Test-LiveAdapter.cjs')] : [path.join(__dirname, 'Test-LiveAdapter.cjs')];
const result = spawnSync(process.execPath, args, { windowsHide: true, encoding: 'utf8', timeout: 45000 });
process.stdout.write(result.stdout || ''); process.stderr.write(result.stderr || '');
if (result.error) process.stderr.write(result.error.message + '\n');
process.exitCode = result.status ?? 1;
