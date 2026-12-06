'use strict';
const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '../../../..');
const directory = path.join(root, 'artifacts/check-return-deployment-prep');
const read = file => fs.existsSync(path.join(directory, file)) ? JSON.parse(fs.readFileSync(path.join(directory, file))) : null;
const summary = { preparation: read('latest-node-result.json'), syntheticVerification: read('latest-live-tests.json'),
  deploymentAuthorized: false, independentFinalVerification: 'pending', actualDeployment: 'not run',
  command: 'node ' + path.join(__dirname, 'Deploy-CheckReturn.cjs') + ' --deploy --manifest ' + path.join(directory, 'verified-release.json') };
fs.writeFileSync(path.join(directory, 'preparation-summary.json'), JSON.stringify(summary, null, 2) + '\n');
console.log(JSON.stringify(summary, null, 2));
