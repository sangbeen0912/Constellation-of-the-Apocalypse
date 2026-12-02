// Unity has already encoded .br files. Cloudflare's normal response encoding
// would compress them again even when _headers specifies Content-Encoding.
// https://developers.cloudflare.com/workers/runtime-apis/response/
let sizesPromise;
function sizes(request,env){
 if(!sizesPromise)sizesPromise=env.ASSETS.fetch(new Request(new URL('/release.json',request.url)))
  .then(r=>{if(!r.ok)throw Error('Release manifest unavailable');return r.json();})
  .then(release=>new Map(release.files.map(file=>['/'+file.path,file.bytes])))
  .catch(error=>{sizesPromise=undefined;throw error;});
 return sizesPromise;
}
export default {
 async fetch(request,env,context){
  const response=await env.ASSETS.fetch(request);
  if(!new URL(request.url).pathname.endsWith('.br')||!response.ok)return response;
  const headers=new Headers(response.headers);headers.set('Content-Encoding','br');
  const options={status:response.status,statusText:response.statusText,headers,encodeBody:'manual'};
  const length=(await sizes(request,env)).get(new URL(request.url).pathname);
  if(response.status===200&&Number.isSafeInteger(length)){
   headers.set('Content-Length',String(length));
   if(request.method==='HEAD')return new Response(null,options);
   // Stream with a known size instead of buffering large files in Worker memory.
   const stream=new FixedLengthStream(length);
   context.waitUntil(response.body.pipeTo(stream.writable));
   return new Response(stream.readable,options);
  }
  return new Response(response.body,options);
 }
};
