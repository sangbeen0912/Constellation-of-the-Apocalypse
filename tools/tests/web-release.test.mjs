import {test} from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs/promises';
import os from 'node:os';
import path from 'node:path';
import crypto from 'node:crypto';
import zlib from 'node:zlib';
import {execFile} from 'node:child_process';
import {promisify} from 'node:util';
import {fileURLToPath} from 'node:url';
import {prepare,verify} from '../web-release.mjs';
const execute=promisify(execFile);

async function fixture(run){
 const root=await fs.mkdtemp(path.join(os.tmpdir(),'apocalypse-web-test-'));
 try{
  await fs.mkdir(path.join(root,'Build'));
  await fs.writeFile(path.join(root,'index.html'),'<!-- APOCALYPSE_WEB --><canvas></canvas>');
  await run(root);
 }finally{assert(path.dirname(root)===os.tmpdir()&&path.basename(root).startsWith('apocalypse-web-test-'));await fs.rm(root,{recursive:true,force:true});}
}
test('completed release is fingerprinted consistently and uses Brotli/cache headers',()=>fixture(async root=>{
 await fs.writeFile(path.join(root,'Build/game.wasm.br'),zlib.brotliCompressSync(Buffer.from('wasm fixture')));
 const first=await prepare(root),second=await prepare(root);
 assert.equal(first.version,second.version);assert.equal(first.files.length,2);
 const headers=await fs.readFile(path.join(root,'_headers'),'utf8');
 assert.match(headers,/application\/wasm/);assert.match(headers,/Content-Encoding: br/);assert.match(headers,/Cache-Control: no-store/);assert.match(headers,/immutable/);
 await assert.rejects(verify(root,'https://other-game.example'),/Unexpected production host/);
}));
test('unfinished build and private source files cannot be published',()=>fixture(async root=>{
 await fs.writeFile(path.join(root,'index.html'),'APOCALYPSE_WEB {{{ DATA_FILENAME }}}');
 await assert.rejects(prepare(root),/completed/);
 await fs.writeFile(path.join(root,'index.html'),'APOCALYPSE_WEB');
 await fs.writeFile(path.join(root,'.env.local'),'fixture');
 await assert.rejects(prepare(root),/Private/);
}));
test('oversized executable is rejected before publication',()=>fixture(async root=>{
 const target=await fs.open(path.join(root,'Build/game.wasm.br'),'w');await target.truncate(25*1024*1024+1);await target.close();
 await assert.rejects(prepare(root),/25 MiB/);
}));
test('large Unity data is losslessly split below Cloudflare limit and can be prepared again',()=>fixture(async root=>{
 const original=crypto.randomBytes(26*1024*1024);
 const compressed=zlib.brotliCompressSync(original,{params:{[zlib.constants.BROTLI_PARAM_QUALITY]:0}});
 await fs.writeFile(path.join(root,'Build/game.data.br'),compressed);
 const release=await prepare(root);assert.equal(release.dataParts.length,4);
 const restored=[];
 for(const part of release.dataParts){const bytes=await fs.readFile(path.join(root,part));assert(bytes.length<25*1024*1024);restored.push(zlib.brotliDecompressSync(bytes));}
 assert.deepEqual(Buffer.concat(restored),original);
 const repeated=await prepare(root);assert.equal(repeated.version,release.version);assert.deepEqual(repeated.dataParts,release.dataParts);
}));
test('CLI invoked through the Unity junction actually prepares and verifies output',()=>fixture(async root=>{
 const alias=path.join(root,'tool-alias'),output=path.join(root,'output');
 await fs.mkdir(output);await fs.writeFile(path.join(output,'index.html'),'APOCALYPSE_WEB');
 await fs.symlink(path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),alias,process.platform==='win32'?'junction':'dir');
 try{
  await execute(process.execPath,[path.join(alias,'web-release.mjs'),'prepare',output]);
  assert(JSON.parse(await fs.readFile(path.join(output,'release.json'),'utf8')).version);
  await assert.rejects(execute(process.execPath,[path.join(alias,'web-release.mjs'),'verify',output,'https://other-game.example']),/Unexpected production host/);
 }finally{if(process.platform==='win32')await fs.rmdir(alias);else await fs.unlink(alias);}
}));
