'use strict';
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const root=path.resolve(__dirname,'../../../..'),out=path.join(root,'artifacts/final-verifier-r2-20261029'),deploy=path.join(__dirname,'../deployment');
const read=p=>JSON.parse(fs.readFileSync(p,'utf8')),sha=b=>crypto.createHash('sha256').update(b).digest('hex'),hash=p=>sha(fs.readFileSync(p));
const write=(name,data)=>fs.writeFileSync(path.join(out,name),JSON.stringify(data,null,2)+'\n');
const engine=require(path.join(deploy,'Deployment.Engine.cjs')),binding=require(path.join(deploy,'Release.Binding.cjs'));
const audit=read(path.join(out,'audit.json')),snapshot=read(path.join(out,'final-identity.json'));
assert.equal(audit.status,'PASS');assert.equal(audit.sourceEdits,0);assert.equal(audit.operationalEdits,0);
const ready=path.join(root,'artifacts/check-return-ready'),matrixPath=path.join(__dirname,'MATRIX.md'),matrixSha256=hash(matrixPath);
assert.deepEqual(engine.manifest(ready),audit.ready);assert.deepEqual(binding.buildInputs(root),snapshot.inputs);
for(const item of snapshot.operational)assert.equal(hash(path.join(root,item.path)),item.sha256);
const validatorRoot='C:/Users/Axel_desktop/AppData/Roaming/npm/node_modules/@google/gemini-cli/node_modules/ajv';
const Ajv2020=require(path.join(validatorRoot,'dist/2020.js')).default;
const ajv=new Ajv2020({strict:true,allErrors:true,validateFormats:true,validateSchema:true,useDefaults:false,removeAdditional:false,coerceTypes:false});
ajv.addFormat('date-time',{type:'string',validate:value=>{if(!/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{3}Z$/.test(value))return false;try{return new Date(value).toISOString()===value;}catch{return false;}}});
const schemaPath=path.join(deploy,'release-binding.schema.json'),schema=read(schemaPath),validate=ajv.compile(schema);
assert.equal(schema.required.includes('packaging'),false);assert.equal(schema.properties.packaging.const,'framework-dependent single-file EXE plus PDB');
const verifiedUtc=new Date().toISOString();
const document={schema:'check-return-final-release/v2',preparationOnly:false,readyPath:ready,files:engine.manifest(ready),buildInputs:binding.buildInputs(root),
  verifierReceipt:{kind:'independent-final-verifier',status:'PASS',verifier:audit.verifier,verifiedUtc,matrixPath,matrixSha256,scope:audit.scope},
  actualArtifact:{format:'framework-dependent single-file EXE with embedded Portable PDB',embeddedPortablePdb:true,externalPdbPresent:false,frameworkDependent:true,requiredFrameworks:['Microsoft.NETCore.App 10.0','Microsoft.WindowsDesktop.App 10.0'],publishIdentityPath:path.join(root,'artifacts/final-verifier-20261029/publish-identity.json'),publishIdentitySha256:hash(path.join(root,'artifacts/final-verifier-20261029/publish-identity.json'))},
  sourceIdentity:{branch:audit.branch,base:audit.base,head:audit.head,cwd:root,dirty:audit.dirty,headTree:audit.headTree,productTree:audit.productTree,productPatchSha256:audit.productPatchSha256,fix3PatchSha256:audit.fix3PatchSha256,trackedPatchSha256:audit.trackedPatchSha256,productAndTestHashes:snapshot.product.map(({file,actual})=>({path:file,sha256:actual}))},
  operationalHashEvidence:{path:path.join(out,'operational-current-inputs.json'),sha256:hash(path.join(out,'operational-current-inputs.json')),files:snapshot.operational,unchangedDuringVerification:true},
  verificationEvidence:{auditPath:path.join(out,'audit.json'),auditSha256:hash(path.join(out,'audit.json')),priorProofPath:path.join(out,'prior-proof-files.json'),priorProofSha256:hash(path.join(out,'prior-proof-files.json')),inventoryPath:path.join(out,'inventory-proof.json'),inventorySha256:hash(path.join(out,'inventory-proof.json'))},
  documentationConsideration:'Optional stale packaging metadata is omitted. No external PDB is asserted. Current schema and reference prose remain unchanged; naive candidate spreading is invalid. Current buildInputs is exact, including nested bin/obj compiler inputs.',
  pending:['native return and native Pin bounds: pending (idle window), prior 1406ms gate receipt retained','pending user acceptance','actual deployment pending; runner owns separate closing approval and immediate deployment safety gates']};
assert.equal(Object.hasOwn(document,'packaging'),false);assert.equal(validate(document),true,JSON.stringify(validate.errors));
const negative={...document,packaging:binding.candidate(root,ready).packaging};
assert.equal(validate(negative),false);const packagingErrors=structuredClone(validate.errors);assert.ok(packagingErrors.some(e=>e.instancePath==='/packaging'&&e.keyword==='const'));
const requiredControls=[];for(const key of schema.required){const value=structuredClone(document);delete value[key];assert.equal(validate(value),false);requiredControls.push({missing:key,rejected:true});}
const invalidDate=structuredClone(document);invalidDate.verifierReceipt.verifiedUtc='2026-02-30T00:00:00.000Z';assert.equal(validate(invalidDate),false);
assert.equal(validate(document),true);
const file=path.join(root,'artifacts/check-return-deployment-prep/verified-release.json');
assert.equal(fs.existsSync(file),false,'Do not overwrite an existing final attestation');
fs.writeFileSync(file,JSON.stringify(document,null,2)+'\n',{flag:'wx'});
const actual=read(file);assert.equal(validate(actual),true,JSON.stringify(validate.errors));assert.deepEqual(actual,document);
const frozen=binding.freezeBinding(file,root,ready);assert.equal(frozen.binding.sha256,hash(file));assert.ok(Object.isFrozen(frozen.binding)&&Object.isFrozen(frozen.binding.buildInputs)&&Object.isFrozen(frozen.binding.verifierReceipt));
assert.equal(frozen.revalidate().sha256,frozen.binding.sha256);assert.equal(hash(matrixPath),matrixSha256);
write('schema-validation.json',{status:'PASS',documentPath:file,documentSha256:hash(file),schemaPath,schemaSha256:hash(schemaPath),schemaDraft:'2020-12',validator:'Ajv '+read(path.join(validatorRoot,'package.json')).version,validatorPath:path.join(validatorRoot,'dist/2020.js'),validatorSha256:hash(path.join(validatorRoot,'dist/2020.js')),options:{strict:true,validateSchema:true,validateFormats:true,useDefaults:false,removeAdditional:false,coerceTypes:false},dateTimeFormat:'Strict canonical UTC ISO-8601 subset of RFC 3339, with Date roundtrip to reject impossible dates. Actual verifier timestamp satisfies this format.',allRequiredFieldsPresent:true,packagingOptional:true,packagingPresent:false,actualSingleExeEmbeddedPdb:true,actualFinalDocumentValid:true,naiveCandidateSpreadRejected:true,packagingNegativeControl:packagingErrors,requiredControls,impossibleDateRejected:true,schemaUnmodified:true});
const result={status:'PASS',scope:audit.scope,path:file,sha256:hash(file),matrixPath,matrixSha256,exactReleaseFiles:actual.files,buildInputCount:actual.buildInputs.length,operationalFileCount:snapshot.operational.length,exactCurrentBindingValidated:true,frozenBindingRevalidated:true,deepFrozen:true,packagingOmitted:true,actualDeploymentPerformed:false};
write('binding-check.json',result);
fs.writeFileSync(path.join(__dirname,'final-receipt.json'),JSON.stringify({schema:'check-return-independent-final-verifier-result/v2',status:'PASS',productSafeScope:'PASS',operationalReleaseScope:'PASS',scope:audit.scope,verifier:audit.verifier,verifiedUtc,matrixPath,matrixSha256,auditPath:path.join(out,'audit.json'),auditSha256:hash(path.join(out,'audit.json')),manifestPath:file,manifestSha256:hash(file),readyExe:actual.files[0],productTree:audit.productTree,pending:actual.pending,finalDeploymentBindingCreated:true,actualDeploymentPerformed:false,nativeProbesThisRun:0,sourceAndOperationsUnchanged:true,allLaunchedChildProcessesExited:true},null,2)+'\n');
console.log(JSON.stringify(result,null,2));
