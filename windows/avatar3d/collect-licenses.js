import fs from 'node:fs';import path from 'node:path';
const target='dist/licenses';fs.mkdirSync(target,{recursive:true});
const seen=new Set();
function scan(root){
 if(!fs.existsSync(root))return;
 for(const entry of fs.readdirSync(root,{withFileTypes:true})){
  if(!entry.isDirectory()||entry.name.startsWith('.'))continue;
  const dir=path.join(root,entry.name);
  if(entry.name.startsWith('@')){scan(dir);continue;}
  const pkg=path.join(dir,'package.json');
  if(!fs.existsSync(pkg))continue;
  const meta=JSON.parse(fs.readFileSync(pkg,'utf8'));const key=meta.name+'@'+meta.version;
  if(!seen.has(key)){seen.add(key);const prefix=key.replace(/[^a-zA-Z0-9._-]/g,'_');
   for(const name of fs.readdirSync(dir)){if(/^(licen[cs]e|copying|notice)(\.|$)/i.test(name)&&fs.statSync(path.join(dir,name)).isFile())fs.copyFileSync(path.join(dir,name),path.join(target,prefix+'-'+name));}
  }
  scan(path.join(dir,'node_modules'));
 }
}
scan('node_modules');
fs.writeFileSync(path.join(target,'packages.txt'),[...seen].sort().join('\n')+'\n');
