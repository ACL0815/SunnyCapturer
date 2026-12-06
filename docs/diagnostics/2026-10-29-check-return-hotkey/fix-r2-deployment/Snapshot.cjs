'use strict';
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const source = path.resolve(__dirname, '../deployment');
const destination = path.join(__dirname, 'before');
if (fs.existsSync(destination)) throw Error('Snapshot already exists');
fs.cpSync(source, destination, { recursive: true, errorOnExist: true, force: false });
const hashes = fs.readdirSync(destination).sort().map(file => {
  const bytes = fs.readFileSync(path.join(destination, file));
  return { path: file, bytes: bytes.length, sha256: crypto.createHash('sha256').update(bytes).digest('hex') };
});
fs.writeFileSync(path.join(__dirname, 'before-manifest.json'), JSON.stringify(hashes, null, 2) + '\n');
console.log(JSON.stringify({ snapshot: destination, files: hashes.length }));
