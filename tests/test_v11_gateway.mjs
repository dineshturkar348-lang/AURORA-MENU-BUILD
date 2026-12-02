import http from 'node:http';
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { setTimeout as sleep } from 'node:timers/promises';

const here=dirname(fileURLToPath(import.meta.url));
const script=resolve(here,'../license-gateway/server.mjs');
const env = { ...process.env, AURORA_API_KEY: 'dummy-admin', AURORA_API_SECRET:'dummy-secret',
              AURORA_AUTH_MODE:'x-api-key-secret', AURORA_START_ON_FIRST_VALIDATE:'0',
              AURORA_ALLOW_HTTP_UPSTREAM_FOR_TEST:'1', AURORA_BIND:'127.0.0.1' };
const expectedKey='AUR-DEMO-1234', hash='a'.repeat(64);
let responseMode='valid', requests=[];
const upstream=http.createServer(async(req,res)=>{
  const chunks=[];for await (const chunk of req)chunks.push(chunk);
  const body=JSON.parse(Buffer.concat(chunks).toString('utf8'));
  requests.push({path:req.url,headers:req.headers,body});
  let data;
  if(responseMode==='unverified') data={success:true,valid:false,error:'ip_not_verified'};
  else if(responseMode==='mismatch') data={success:true,valid:false,error:'device_mismatch'};
  else if(responseMode==='legacy') data={success:true,valid:true,status:'active',expires_at:new Date(Date.now()+86400000).toISOString()};
  else data={success:true,valid:true,status:'active',device_bound:true,expires_at:new Date(Date.now()+86400000).toISOString()};
  res.setHeader('content-type','application/json');res.end(JSON.stringify(data));
});
await new Promise(r=>upstream.listen(0,'127.0.0.1',r));
const upstreamPort=upstream.address().port;
const gatewayPort=39000+Math.floor(Math.random()*1000);
let gateway=spawn('node',[script],{env:{...env,AURORA_API_BASE:`http://127.0.0.1:${upstreamPort}`,AURORA_PORT:String(gatewayPort)},stdio:'ignore'});
const url=`http://127.0.0.1:${gatewayPort}`;
async function post(body){const r=await fetch(url+'/v1/validate',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify(body)});return {code:r.status,...await r.json()};}
try {
  let live=false;
  for(let i=0;i<60;i++) {try{const r=await fetch(url+'/health');if(r.ok){live=true;break;}}catch{}await sleep(100);}
  assert(live,'Gateway did not start');
  let r=await post({key:expectedKey}); assert.equal(r.code,400);
  assert.equal(requests.length,0,'No upstream call without device hash');
  r=await post({key:expectedKey,device_hash:hash});assert.equal(r.valid,true);
  assert.equal(r.code,200);
  assert.equal(r.device_bound,true,'Gateway must forward verified device-bound proof to iOS menu');
  assert.equal(requests.at(-1).path,'/api/v1/validate-device');
  assert.equal(requests.at(-1).body.device_hash,hash);
  assert.equal(requests.at(-1).headers['x-api-key'],'dummy-admin');
  assert.equal(requests.at(-1).headers['x-api-secret'],'dummy-secret');
  responseMode='mismatch';r=await post({key:expectedKey,device_hash:hash});assert.equal(r.valid,false);assert.equal(r.error,'device_mismatch');
  assert.notEqual(r.device_bound,true,'Rejected keys cannot report device binding');
  responseMode='unverified';r=await post({key:expectedKey,device_hash:hash});assert.equal(r.error,'ip_not_verified');
  responseMode='legacy';r=await post({key:expectedKey,device_hash:hash});assert.equal(r.code,502);assert.equal(r.error,'missing_device_proof');
  assert.notEqual(r.device_bound,true,'Legacy response must never be upgraded to verified');
  process.stdout.write('PASS: V11.1 gateway proof forwarding and 1-device/IP/legacy-denial regression\n');
}finally{gateway.kill('SIGTERM');await new Promise(r=>upstream.close(r));}
