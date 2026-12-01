import {spawn} from 'node:child_process';
import {createInterface} from 'node:readline';
const [entry,target]=process.argv.slice(2);
if(!entry||!target) throw new Error('Expected REA launcher and managed fixture');
const proc=spawn(process.execPath,[entry,'mcp'],{stdio:['pipe','pipe','pipe'],windowsHide:true});
proc.stderr.resume();
const lines=createInterface({input:proc.stdout,crlfDelay:Infinity});
let id=0;const pending=new Map();
const timer=setTimeout(()=>{proc.kill();process.exitCode=1;for(const p of pending.values())p.reject(new Error('MCP timeout'));},120000);
proc.on('error',e=>{for(const p of pending.values())p.reject(e);});
proc.on('exit',()=>{for(const p of pending.values())p.reject(new Error('REA exited'));});
lines.on('line',line=>{try{const m=JSON.parse(line);const p=pending.get(m.id);if(p){pending.delete(m.id);m.error?p.reject(new Error('MCP error')):p.resolve(m.result);}}catch{}});
function request(method,params){return new Promise((resolve,reject)=>{const n=++id;pending.set(n,{resolve,reject});proc.stdin.write(JSON.stringify({jsonrpc:'2.0',id:n,method,params})+'\n');});}
try{
 const init=await request('initialize',{protocolVersion:'2025-11-25',capabilities:{},clientInfo:{name:'nova-ci',version:'1'}});
 if(init.protocolVersion!=='2025-11-25')throw new Error('Protocol mismatch');
 proc.stdin.write(JSON.stringify({jsonrpc:'2.0',method:'notifications/initialized'})+'\n');
 let cursor,found=false;for(let i=0;i<8;i++){const list=await request('tools/list',cursor?{cursor}:{});if(list.tools?.some(t=>t.name==='inspect_managed_artifact')){found=true;break;}cursor=list.nextCursor;if(!cursor)break;}
 if(!found)throw new Error('Missing static managed tool');
 const r=await request('tools/call',{name:'inspect_managed_artifact',arguments:{path:target,detail:'summary'}});
 if(r.isError||!r.structuredContent||typeof r.structuredContent!=='object')throw new Error('No structured managed evidence');
 console.log('REA MCP initialize, discovery and static managed fixture passed.');
}finally{clearTimeout(timer);lines.close();proc.stdin.end();proc.kill();}
