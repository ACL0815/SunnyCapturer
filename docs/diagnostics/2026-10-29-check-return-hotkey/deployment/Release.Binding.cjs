'use strict';
const fs = require('node:fs');
const path = require('node:path');
const engine = require('./Deployment.Engine.cjs');
const hashPattern = /^[a-f0-9]{64}$/;
const configName = name => /^(global\.json|nuget\.config|\.editorconfig|\.globalconfig|msbuild\.rsp|directory\..*\.(props|targets|rsp|json))$/i.test(name) || /\.(props|targets)$/i.test(name);
function buildInputs(base) {
  const product = path.join(base, 'src/KairosCapture');
  const entries = [];
  const seen = new Set();
  function add(file) {
    const key = path.resolve(file).toLowerCase();
    if (seen.has(key)) return;
    seen.add(key);
    const stat = fs.lstatSync(file);
    if (stat.isSymbolicLink() || !stat.isFile()) throw Error('Pending unsupported build input ' + file);
    const bytes = fs.readFileSync(file);
    entries.push({ path: path.relative(base, file).replaceAll('\\', '/'), bytes: bytes.length, sha256: engine.sha(bytes) });
  }
  function visit(directory) {
    if (fs.lstatSync(directory).isSymbolicLink()) throw Error('Pending reparse build input directory');
    for (const name of fs.readdirSync(directory).sort()) {
      const file = path.join(directory, name), stat = fs.lstatSync(file);
      if (stat.isDirectory() && engine.equalPath(directory, product) && /^(bin|obj)$/i.test(name)) continue;
      if (stat.isDirectory()) visit(file); else add(file);
    }
  }
  visit(product);
  for (let directory = path.dirname(product); ; directory = path.dirname(directory)) {
    for (const name of fs.readdirSync(directory).sort()) if (configName(name)) add(path.join(directory, name));
    const tools = path.join(directory, '.config/dotnet-tools.json');
    if (fs.existsSync(tools)) add(tools);
    if (path.dirname(directory) === directory) break;
  }
  const globalDirectories = [
    process.env.APPDATA && path.join(process.env.APPDATA, 'NuGet'),
    process.env.APPDATA && path.join(process.env.APPDATA, 'NuGet/config'),
    process.env['ProgramFiles(x86)'] && path.join(process.env['ProgramFiles(x86)'], 'NuGet/Config'),
    process.env.ProgramData && path.join(process.env.ProgramData, 'NuGet'),
    process.env.USERPROFILE && path.join(process.env.USERPROFILE, '.nuget/NuGet')
  ].filter(Boolean);
  for (const directory of globalDirectories) if (fs.existsSync(directory)) {
    if (fs.lstatSync(directory).isSymbolicLink()) throw Error('Pending reparse global build config');
    for (const name of fs.readdirSync(directory).sort()) if (/\.(config|props|targets)$/i.test(name)) add(path.join(directory, name));
  }
  return entries.sort((a, b) => a.path.localeCompare(b.path, 'en'));
}
function candidate(base, release) {
  return { schema: 'check-return-release-candidate/v2', readyPath: path.resolve(release), files: engine.manifest(release),
    buildInputs: buildInputs(base), preparationOnly: true, packaging: 'framework-dependent single-file EXE, embedded or optional external PDB' };
}
function deepFreeze(value) {
  if (value && typeof value === 'object') { Object.values(value).forEach(deepFreeze); Object.freeze(value); }
  return value;
}
function validateBinding(file, base, release, expectedHash) {
  if (!file) throw Error('Pending explicit --manifest from the independent final release verifier is required');
  try {
    const absolute = path.resolve(file), bytes = fs.readFileSync(absolute), sha256 = engine.sha(bytes);
    if (expectedHash && sha256 !== expectedHash) throw Error('Pending immutable release binding changed');
    const binding = JSON.parse(bytes.toString('utf8')), receipt = binding.verifierReceipt;
    if (binding.schema !== 'check-return-final-release/v2' || binding.preparationOnly !== false ||
        !receipt || receipt.kind !== 'independent-final-verifier' || receipt.status !== 'PASS' ||
        typeof receipt.verifier !== 'string' || !receipt.verifier.trim() || !Number.isFinite(Date.parse(receipt.verifiedUtc)) ||
        !path.isAbsolute(receipt.matrixPath || '') || !hashPattern.test(receipt.matrixSha256 || '') ||
        !engine.equalPath(binding.readyPath, release) || !Array.isArray(binding.files) || !Array.isArray(binding.buildInputs))
      throw Error('Pending final independent verifier PASS receipt required; preparation candidates cannot deploy');
    if (engine.sha(fs.readFileSync(receipt.matrixPath)) !== receipt.matrixSha256) throw Error('Pending verifier matrix changed');
    if (!engine.sameManifest(engine.manifest(release), binding.files)) throw Error('Pending ready release differs from verifier manifest');
    if (!engine.sameManifest(buildInputs(base), binding.buildInputs)) throw Error('Pending exact complete build-input inventory changed or incomplete');
    if (binding.files.some(f => /(^|\/)(settings\.json|\.settings-|.*account.*\.json)/i.test(f.path)) ||
        !binding.files.some(f => f.path === 'KairosCapture.exe')) throw Error('Pending unsafe release layout');
    return deepFreeze({ ...binding, file: absolute, sha256, bytesBase64: bytes.toString('base64') });
  } catch (error) {
    if (error.message.startsWith('Pending')) throw error;
    throw Error('Pending release binding unavailable or invalid. ' + error.message);
  }
}
function freezeBinding(file, base, release, expectedHash) {
  const binding = validateBinding(file, base, release, expectedHash);
  return Object.freeze({ binding, revalidate: () => validateBinding(file, base, release, binding.sha256) });
}
module.exports = { buildInputs, candidate, validateBinding, freezeBinding };
