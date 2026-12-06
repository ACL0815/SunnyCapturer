'use strict';
const fs = require('node:fs');
const path = require('node:path');
const parent = 'C:\\Users\\Axel_desktop\\.t3\\projects';
const mistaken = path.join(parent, 'artifacts/check-return-deployment-prep');
const intended = path.join(parent, 'kapture/artifacts/check-return-deployment-prep');
const pairs = [
  [path.join(mistaken, 'verification/node-2026-10-29T16-06-41-951Z-72512'), path.join(intended, 'verification/node-2026-10-29T16-06-41-951Z-72512-wrong-root')],
  [path.join(mistaken, 'legacy-pre-node'), path.join(intended, 'legacy-pre-node')]
];
const evidence = [];
for (const [source, destination] of pairs) {
  if (!source.startsWith(mistaken + path.sep) || !destination.startsWith(intended + path.sep) || fs.existsSync(destination) || fs.lstatSync(source).isSymbolicLink()) throw Error('Unsafe evidence move');
  fs.mkdirSync(path.dirname(destination), { recursive: true });
  fs.renameSync(source, destination);
  evidence.push({ source, destination, moved: true });
}
for (const directory of [path.join(mistaken, 'verification'), mistaken, path.dirname(mistaken)]) {
  if (!directory.startsWith(path.join(parent, 'artifacts')) || fs.readdirSync(directory).length) break;
  fs.rmdirSync(directory);
}
fs.writeFileSync(path.join(intended, 'root-correction.json'), JSON.stringify({ evidence, recursiveDeletion: false, productTouched: false }, null, 2));
console.log('Moved only the exact owned failed-run evidence into the permitted preparation directory.');
