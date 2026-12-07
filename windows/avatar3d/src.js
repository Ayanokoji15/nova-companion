import * as THREE from 'three';
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js';
import {VRMLoaderPlugin,VRMUtils} from '@pixiv/three-vrm';
const host=window.chrome?.webview;
const status=document.querySelector('#status');
const send=(type,detail='')=>host?.postMessage({type,detail});
let renderer,vrm=null,head=null,paused=false,state={mood:'idle',level:0,motion:true,quality:1,framing:0};
let loadId=0,frame=0,last=0,elapsed=0;let blinkAt=-10,nextBlink=1.5,doubleBlink=false;const pose={x:0,y:0,happy:0};let bounds=null,mouth=0,materials=[],lastTint='';const gaze=new THREE.Object3D();
const scene=new THREE.Scene();scene.add(gaze);
scene.background=new THREE.Color('#211d32');
const camera=new THREE.PerspectiveCamera(33,1,.03,30);
camera.position.set(0,1.45,2);
const clock=new THREE.Clock();
scene.add(new THREE.HemisphereLight(0xf6f2ff,0xaaa1c5,1.2));
const key=new THREE.DirectionalLight(0xfff7f2,.82);key.position.set(1.5,2.1,4);scene.add(key);
const fill=new THREE.DirectionalLight(0xe8e2ff,.7);fill.position.set(-2,1.6,3);scene.add(fill);
const rim=new THREE.DirectionalLight(0xd5cfff,.6);rim.position.set(0,2.5,-2);scene.add(rim);
function size(){if(!renderer)return;renderer.setPixelRatio(Math.min(devicePixelRatio,state.quality===0?1:state.quality===2?2:1.35));renderer.setSize(Math.max(1,innerWidth),Math.max(1,innerHeight),false);camera.aspect=Math.max(1,innerWidth)/Math.max(1,innerHeight);camera.updateProjectionMatrix();frameCamera();}
function cleanup(model){if(!model)return;scene.remove(model.scene);VRMUtils.deepDispose(model.scene);}
async function loadModel(){
 const id=++loadId;
 status.textContent='Carregando modelo VRM...';
 const loader=new GLTFLoader();
 loader.register(parser=>new VRMLoaderPlugin(parser));
 try{
  const gltf=await loader.loadAsync('./model.vrm?revision='+id);
  const next=gltf.userData.vrm;
  if(!next){VRMUtils.deepDispose(gltf.scene);throw Error('O arquivo não contém um avatar VRM válido.');}
  if(id!==loadId){cleanup(next);return;}
  cleanup(vrm);vrm=next;mouth=0;
  VRMUtils.rotateVRM0(vrm);
  scene.add(vrm.scene);
  head=vrm.humanoid.getNormalizedBoneNode('head');
  for(const side of ['left','right']){
   const arm=vrm.humanoid.getNormalizedBoneNode(side+'UpperArm');
   const elbow=vrm.humanoid.getNormalizedBoneNode(side+'LowerArm');
   if(!arm||!elbow)continue;
   let sign=side==='left'?-1:1;
   const elbowPosition=new THREE.Vector3();
   arm.rotation.z=sign*1.15;
   const firstY=elbow.getWorldPosition(elbowPosition).y;
   arm.rotation.z=-sign*1.15;
   // The shoulder axes may differ between VRM rigs. Keep the lower elbow position.
   if(elbow.getWorldPosition(elbowPosition).y<firstY)sign=-sign;
   arm.rotation.z=sign*1.15;
   elbow.rotation.z=sign*.12;
  }
  vrm.update(0);vrm.scene.updateMatrixWorld(true);
  const box=new THREE.Box3().setFromObject(vrm.scene);
  const center=box.getCenter(new THREE.Vector3());const dims=box.getSize(new THREE.Vector3());const height=Math.max(.1,dims.y);
  bounds={center,height,width:dims.x,depth:dims.z,hp:head?.getWorldPosition(new THREE.Vector3()),top:box.max.y};frameCamera();
  materials=[];lastTint='';const found=new Set();vrm.scene.traverse(obj=>{for(const mat of (Array.isArray(obj.material)?obj.material:[obj.material])){if(mat?.color?.isColor&&!found.has(mat)){found.add(mat);materials.push({mat,original:mat.color.clone(),name:mat.name||'Material '+(materials.length+1)});}}});
  if(vrm.lookAt){gaze.position.copy(camera.position);vrm.lookAt.target=gaze;}
  vrm.update(0);host?.postMessage({type:'materials',names:materials.map(x=>x.name.slice(0,80))});
  status.textContent='';send('loaded');
 }catch(e){if(id===loadId){status.textContent='Modelo indisponível. Selecione um VRM em Configurações.';send('error',String(e).slice(0,180));}}
}
function frameCamera(){
 if(!bounds)return;
 const {center,height,width,depth,hp,top}=bounds;
 const full=state.framing===1||!hp;
 const aspect=Math.max(.1,camera.aspect);
 const verticalTan=Math.tan(THREE.MathUtils.degToRad(camera.fov*.5));
 // Fit both axes with breathing room; never zoom into the face on a narrow sidebar.
 const portraitHeight=height*.44;
 const target=full?center.clone():new THREE.Vector3(hp.x,top-portraitHeight*.54,hp.z);
 const viewHeight=full?height*1.15:portraitHeight;
 const viewWidth=full?Math.max(width,height*.35)*1.12:height*.48;
 const distance=Math.max(viewHeight/(2*verticalTan),viewWidth/(2*verticalTan*aspect))+(full?depth*.5:height*.055);
 camera.position.copy(target).add(new THREE.Vector3(0,0,distance));camera.lookAt(target);
 camera.near=.01;camera.far=Math.max(20,height*15);camera.updateProjectionMatrix();
}
function expression(name,value){const em=vrm?.expressionManager;if(em?.getExpression(name))em.setValue(name,THREE.MathUtils.clamp(value,0,1));}
function tick(now){
 frame=requestAnimationFrame(tick);
 if(paused||!renderer||document.hidden){clock.getDelta();return;}
 const interval=state.quality===0?33.3:16.7;if(now-last<interval-1)return;last=now;
 const delta=Math.min(.06,clock.getDelta());elapsed+=delta;
 if(vrm){
 const motion=state.motion!==false;
 const speaking=state.mood==='speaking',listening=state.mood==='listening',thinking=state.mood==='thinking';
 // piscar irregular (2–6 s), com piscada dupla ocasional
 if(elapsed>=nextBlink){blinkAt=elapsed;nextBlink=elapsed+2.2+Math.random()*3.6;doubleBlink=Math.random()<.18;}
 const pulse=t=>Math.max(0,1-Math.abs(t-.1)/.1),since=elapsed-blinkAt;
 expression('blink',motion?Math.max(pulse(since),doubleBlink?pulse(since-.28):0):0);
 // pose suavizada entre estados (sem saltos ao mudar de humor)
 const ease=1-Math.exp(-delta*4);
 pose.x+=((thinking?.035:0)-pose.x)*ease;pose.y+=((thinking?-.1:listening?.04:0)-pose.y)*ease;
 pose.happy+=((state.mood==='happy'?.28:state.mood==='idle'?.08:listening?.12:0)-pose.happy)*ease;
 expression('happy',pose.happy);
 expression('relaxed',0);
 // O secundário usa apenas aa, com o RMS da reprodução medido pelo host.
 const open=Math.min(.85,Math.max(0,state.level*5.5));
 mouth=speaking?THREE.MathUtils.lerp(mouth,open,1-Math.exp(-delta*(open>mouth?18:9))):0;
 const viseme=state.secondary?0:mouth;
 const sh=(f,p)=>.5+.5*Math.sin(elapsed*f+p);
 expression('aa',state.secondary?mouth:mouth*(.7+.3*sh(7.3,0)));
 expression('ih',viseme*.3*sh(5.1,1.7));
 expression('ou',viseme*.3*sh(4.3,3.1));
 expression('ee',viseme*.2*sh(6.2,2.2));
 expression('oh',viseme*.22*sh(3.7,4.4));
 if(head){head.rotation.x=motion?pose.x+Math.sin(elapsed*.9)*.012:0;head.rotation.y=motion?pose.y+Math.sin(elapsed*.55)*.035:0;head.rotation.z=motion?Math.sin(elapsed*.7)*.018:0;}
 const chest=vrm.humanoid.getNormalizedBoneNode('chest');if(chest)chest.rotation.x=motion?Math.sin(elapsed*1.55)*.009:0;
 gaze.position.copy(camera.position);if(motion){gaze.position.x+=Math.sin(elapsed*.31)*.035;gaze.position.y+=Math.sin(elapsed*.43)*.018;}
 const tintKey=state.material+':'+state.tint;if(tintKey!==lastTint){lastTint=tintKey;for(const m of materials)m.mat.color.copy(m.original);const m=materials[state.material];const colors=['','#e8a4c3','#c4b2ff','#87d9e1','#c69b80'];if(m&&colors[state.tint])m.mat.color.multiply(new THREE.Color(colors[state.tint]));}
 vrm.update(delta);
 }
 renderer.render(scene,camera);
}
try{
 renderer=new THREE.WebGLRenderer({antialias:true,alpha:false,powerPreference:'low-power'});
 renderer.outputColorSpace=THREE.SRGBColorSpace;
 renderer.toneMapping=THREE.ACESFilmicToneMapping;renderer.toneMappingExposure=1.02;
 document.body.prepend(renderer.domElement);size();renderer.domElement.addEventListener('webglcontextlost',e=>{e.preventDefault();paused=true;send('error','Contexto gráfico perdido');});
 addEventListener('resize',size);
 host?.addEventListener('message',e=>{
 const m=e.data;if(!m||typeof m!=='object')return;
 if(m.type==='state'){const q=state.quality,f=state.framing;state={...state,...m};paused=!!m.paused;if(q!==state.quality)size();if(f!==state.framing)frameCamera();}
 else if(m.type==='load')loadModel();
 });
 frame=requestAnimationFrame(tick);status.textContent='Importe um modelo VRM para começar.';send('ready');
}catch(e){status.textContent='Aceleração 3D indisponível.';send('error',String(e).slice(0,180));}
addEventListener('pagehide',()=>{cancelAnimationFrame(frame);cleanup(vrm);renderer?.dispose();});