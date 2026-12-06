'use strict';
const path = require('node:path');
console.log(JSON.stringify({ state: 'Retired', reason: 'Historical generator cannot overwrite fix round 2 evidence.',
  report: path.join(__dirname, 'REPORT.md'), readme: path.join(__dirname, 'README.md') }));
