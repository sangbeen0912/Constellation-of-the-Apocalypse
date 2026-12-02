import fs from 'node:fs/promises';
import path from 'node:path';
import crypto from 'node:crypto';
import zlib from 'node:zlib';
import assert from 'node:assert/strict';
import {fileURLToPath} from 'node:url';
const limit=25*1024*1024;
const digest=bytes=>crypto.createHash('sha256').update(bytes).digest('hex');
async function files(root,dir=root){
 const entries=await fs.readdir(dir,{withFileTypes:true});const result=[];
 for(const entry of entries){
  if(entry.isSymbolicLink())throw Error('Linked files are not published');
  const absolute=path.join(dir,entry.name);
  if(entry.isDirectory()){
   if(['.git','Assets','ProjectSettings','.wrangler','node_modules'].includes(entry.name))throw Error('Not an isolated Unity Web output');
   result.push(...await files(root,absolute));
  }else if(!['release.json','_headers','build-summary.txt'].includes(entry.name)){
   if(entry.name.startsWith('.env')||entry.name.endsWith('.log'))throw Error('Private or log file in publish output');
   result.push({path:path.relative(root,absolute).replaceAll('\\','/'),absolute,bytes:(await fs.stat(absolute)).size});
  }
 }
 return result.sort((a,b)=>a.path.localeCompare(b.path));
}
export async function prepare(root){
 root=path.resolve(root);
 const html=await fs.readFile(path.join(root,'index.html'),'utf8');
 if(!html.includes('APOCALYPSE_WEB')||html.includes('{{{'))throw Error('Expected a completed Apocalypse Unity Web build');
 let dataParts;
 for(const file of await files(root)){
  if(file.bytes<=limit)continue;
  if(!file.path.startsWith('Build/')||!file.path.endsWith('.data.br'))throw Error(`Asset exceeds Cloudflare 25 MiB limit: ${file.path}`);
  const decoded=zlib.brotliDecompressSync(await fs.readFile(file.absolute));dataParts=[];
  for(let start=0;start<decoded.length;start+=8*1024*1024){
   const bytes=zlib.brotliCompressSync(decoded.subarray(start,start+8*1024*1024),{params:{[zlib.constants.BROTLI_PARAM_QUALITY]:5}});
   const name=`Build/${digest(bytes).slice(0,32)}.part.br`;
   await fs.writeFile(path.join(root,name),bytes);dataParts.push(name);
  }
  const exact=path.resolve(file.absolute);
  if(!exact.startsWith(root+path.sep)||!exact.endsWith('.data.br'))throw Error('Unexpected generated data path');
  await fs.unlink(exact);
 }
 // Preparing the same output again retains its established ordered data-part manifest.
 if(!dataParts){try{dataParts=JSON.parse(await fs.readFile(path.join(root,'release.json'),'utf8')).dataParts;}catch{}}
 const listing=await files(root);
 if(listing.length>20000)throw Error('Cloudflare free static-asset file count exceeded');
 for(const file of listing){if(file.bytes>limit)throw Error(`Oversized asset ${file.path}`);file.sha256=digest(await fs.readFile(file.absolute));delete file.absolute;}
 if(dataParts)for(const part of dataParts)assert(listing.some(file=>file.path===part),'Data part missing');
 const deliveryRoot=path.join(path.dirname(fileURLToPath(import.meta.url)),'cloudflare');
 const delivery=digest(Buffer.concat(await Promise.all(['worker.mjs','wrangler.jsonc'].map(name=>fs.readFile(path.join(deliveryRoot,name)))))).slice(0,12);
 const version=digest(Buffer.from(JSON.stringify({listing,delivery}))).slice(0,16);
 const release={version,delivery,builtAt:new Date().toISOString(),engine:'Unity 6000.3.23f1',files:listing,...(dataParts?{dataParts}:{})};
 await fs.writeFile(path.join(root,'release.json'),JSON.stringify(release));
 const headers=[`/*\n  X-Content-Type-Options: nosniff\n  Referrer-Policy: strict-origin-when-cross-origin\n  X-Apocalypse-Release: ${version}`,
  '/\n  Cache-Control: no-store','/index.html\n  Cache-Control: no-store','/release.json\n  Cache-Control: no-store',
  '/Build/*\n  Cache-Control: public, max-age=31536000, immutable',
  '/Build/*.wasm.br\n  Content-Encoding: br\n  Content-Type: application/wasm',
  '/Build/*.js.br\n  Content-Encoding: br\n  Content-Type: application/javascript',
  '/Build/*.data.br\n  Content-Encoding: br\n  Content-Type: application/octet-stream',
  '/Build/*.part.br\n  Content-Encoding: br\n  Content-Type: application/octet-stream'];
 await fs.writeFile(path.join(root,'_headers'),headers.join('\n\n')+'\n');
 console.log(JSON.stringify({stage:'WEB_OUTPUT_VALIDATED',version,files:listing.length,bytes:listing.reduce((n,f)=>n+f.bytes,0),chunkedData:!!dataParts}));
 return release;
}
export async function verify(root,url){
 const local=JSON.parse(await fs.readFile(path.join(root,'release.json'),'utf8'));
 if(!/^https:\/\/constellation-apocalypse\.[a-z0-9-]+\.workers\.dev\/?$/.test(url))throw Error('Unexpected production host');
 let remote;
 for(let retry=0;retry<6;retry++){
  const response=await fetch(url+'/release.json?verify='+local.version,{cache:'no-store',signal:AbortSignal.timeout(30000)});
  if(response.ok){const candidate=await response.json();if(candidate.version===local.version){assert.match(response.headers.get('cache-control')??'',/no-store/);remote=candidate;break;}}
  await new Promise(resolve=>setTimeout(resolve,2000));
 }
 assert(remote,'Latest deployment did not become publicly available');
 let index;
 for(let retry=0;retry<6;retry++){
  index=await fetch(url+'/?verify='+local.version,{cache:'no-store',signal:AbortSignal.timeout(30000)});
  if(index.status===200&&index.headers.get('x-apocalypse-release')===local.version)break;
  await index.arrayBuffer();await new Promise(resolve=>setTimeout(resolve,2000));
 }
 assert.equal(index.status,200,'Public root must serve the game');assert.match(index.headers.get('cache-control')??'',/no-store/);
 assert.equal(index.headers.get('x-apocalypse-release'),local.version);
 assert((await index.text()).includes('APOCALYPSE_WEB'));
 for(const file of local.files){
  const response=await fetch(url+'/'+file.path,{method:'HEAD',signal:AbortSignal.timeout(30000)});
  assert.equal(response.status,200,`Missing public asset: ${file.path}`);
  if(file.path.endsWith('.br'))assert.equal(response.headers.get('content-encoding'),'br',file.path);
  if(file.path.endsWith('.wasm.br'))assert.match(response.headers.get('content-type')??'',/application\/wasm/);
  if(file.path.startsWith('Build/'))assert.match(response.headers.get('cache-control')??'',/immutable/);
  if(file.path.endsWith('.br')){
   const body=await fetch(url+'/'+file.path+'?delivery='+local.delivery,{signal:AbortSignal.timeout(60000)});
   assert.equal(body.status,200,file.path);
   assert.equal(Number(body.headers.get('content-length')),file.bytes,'Compressed byte length: '+file.path);
   const decoded=zlib.brotliDecompressSync(await fs.readFile(path.join(root,file.path)));
   assert.equal(digest(Buffer.from(await body.arrayBuffer())),digest(decoded),'Incorrect decoded public body: '+file.path);
  }
 }
 const projectRoot=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
 await fs.mkdir(path.join(projectRoot,'TestResults'),{recursive:true});
 await fs.writeFile(path.join(projectRoot,'TestResults/deployment.json'),JSON.stringify({stage:'PUBLIC_RELEASE_VERIFIED',url,version:local.version,verifiedAt:new Date().toISOString(),assetCount:local.files.length},null,2));
 console.log(`PUBLIC_RELEASE_VERIFIED ${url} ${local.version}`);
}
// Unity uses a temporary junction on Windows; ESM resolves its own URL to the real
// source path. Compare canonical paths so CLI execution cannot silently become a no-op.
if(process.argv[1]&&(await fs.realpath(process.argv[1]))===(await fs.realpath(fileURLToPath(import.meta.url)))){
 try{const [, ,command,root,url]=process.argv;if(command==='prepare')await prepare(root);else if(command==='verify')await verify(root,url);else throw Error('Expected prepare or verify');}
 catch(error){console.error('WEB_RELEASE_FAILED: '+error.message);process.exitCode=1;}
}
