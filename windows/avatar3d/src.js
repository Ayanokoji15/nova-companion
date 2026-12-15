import * as THREE from 'three';
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js';
import {VRMLoaderPlugin, VRMUtils} from '@pixiv/three-vrm';
import {AvatarMotion} from './motion.js';

const host = window.chrome?.webview;
const status = document.querySelector('#status');
const send = (type, detail = '') => host?.postMessage({type, detail});
let state = {mood: 'idle', level: 0, motion: true, quality: 1, framing: 0, paused: false};
let renderer, vrm, head, chest, bounds, pose;
let loadId = 0, frame = 0, last = 0;
let materials = [], lastTint = '';

const scene = new THREE.Scene();
const camera = new THREE.PerspectiveCamera(33, 1, .01, 30);
const gaze = new THREE.Object3D();
scene.add(gaze);
scene.add(new THREE.HemisphereLight(0xfff6ff, 0xdbbde9, 1.55));
function light(color, intensity, x, y, z) {
  const lamp = new THREE.DirectionalLight(color, intensity);
  lamp.position.set(x, y, z);
  scene.add(lamp);
}
light(0xfff4ea, 1.22, 1.5, 2.1, 4);
light(0xe8e2ff, .7, -2, 1.6, 3);
light(0xc7baff, 1.12, 0, 2.5, -2);

function size() {
  const w = Math.max(1, innerWidth), h = Math.max(1, innerHeight);
  const scale = [1, 1.6, 2][state.quality];
  renderer.setPixelRatio(Math.min(scale, Math.sqrt(2400000 / (w * h))));
  renderer.setSize(w, h, false);
  camera.aspect = w / h;
  frameCamera();
  if (vrm && state.paused) renderer.render(scene, camera);
}

function frameCamera() {
  if (!bounds) return;
  const {center, height, width, depth, hp, top} = bounds;
  const full = state.framing === 1 || !hp;
  const verticalTan = Math.tan(THREE.MathUtils.degToRad(camera.fov * .5));
  const portraitHeight = Math.max(height * .30, hp ? (top - hp.y) * 1.7 : 0);
  const target = full ? center.clone() : new THREE.Vector3(hp.x, top - portraitHeight * .57, hp.z);
  const viewHeight = full ? height * 1.07 : portraitHeight;
  const viewWidth = full ? Math.max(width, height * .35) * 1.12 : height * .26;
  const distance = Math.max(viewHeight, viewWidth / camera.aspect) / (2 * verticalTan)
    + (full ? depth * .5 : height * .055);
  camera.position.set(target.x, target.y, target.z + distance);
  camera.lookAt(target);
  camera.far = Math.max(20, distance + height * 2);
  camera.updateProjectionMatrix();
  document.body.classList.toggle('full', full);
  if (full) {
    camera.updateMatrixWorld();
    const floor = new THREE.Vector3(center.x, top - height, center.z).project(camera);
    document.body.style.setProperty('--floor', (1 - floor.y) * 50 + 1.3 + '%');
  }
}

function restPose() {
  const bone = name => vrm.humanoid.getNormalizedBoneNode(name);
  head = bone('head');
  chest = bone('chest');
  for (const side of ['left', 'right']) {
    // Normalized VRM bones start in a T-pose, with the left arm on screen right.
    const sign = side === 'left' ? 1 : -1;
    const arm = bone(side + 'UpperArm');
    const elbow = bone(side + 'LowerArm');
    if (arm) arm.rotation.z = sign * 1.31;
    if (elbow) elbow.rotation.set(0, -sign * .29, sign * .19);
    const leg = bone(side + 'UpperLeg');
    if (leg) leg.rotation.z = -sign * .04;
    const hand = bone(side + 'Hand');
    if (hand) hand.rotation.x = -sign * .35;
    for (const finger of ['Index', 'Middle', 'Ring', 'Little']) {
      const joint = bone(side + finger + 'Proximal');
      if (joint) joint.rotation.z = sign * .22;
    }
  }
  vrm.update(0);
  vrm.scene.updateMatrixWorld(true);
  const box = new THREE.Box3().setFromObject(vrm.scene, true);
  const dims = box.getSize(new THREE.Vector3());
  bounds = {
    center: box.getCenter(new THREE.Vector3()), height: Math.max(.1, dims.y),
    width: dims.x, depth: dims.z, hp: head?.getWorldPosition(new THREE.Vector3()), top: box.max.y
  };
  frameCamera();
  if (vrm.lookAt) vrm.lookAt.target = gaze;
}

function collectMaterials() {
  materials = [];
  lastTint = '';
  const found = new Set();
  vrm.scene.traverse(obj => {
    for (const mat of (Array.isArray(obj.material) ? obj.material : [obj.material])) {
      if (!mat?.color?.isColor || found.has(mat)) continue;
      found.add(mat);
      materials.push({mat, original: mat.color.clone(), name: mat.name || 'Material ' + (materials.length + 1)});
    }
  });
  host?.postMessage({type: 'materials', names: materials.map(x => x.name.slice(0, 80))});
}

function applyTint() {
  const tintKey = state.material + ':' + state.tint;
  if (tintKey === lastTint) return;
  lastTint = tintKey;
  for (const m of materials) m.mat.color.copy(m.original);
  const m = materials[state.material];
  const colors = ['', '#e8a4c3', '#c4b2ff', '#87d9e1', '#c69b80'];
  if (m && colors[state.tint]) m.mat.color.multiply(new THREE.Color(colors[state.tint]));
}

function cleanup(model) {
  if (!model) return;
  scene.remove(model.scene);
  VRMUtils.deepDispose(model.scene);
}

async function loadModel() {
  const id = ++loadId;
  status.textContent = 'Carregando modelo VRM...';
  const loader = new GLTFLoader();
  loader.register(parser => new VRMLoaderPlugin(parser));
  try {
    const gltf = await loader.loadAsync('./model.vrm?revision=' + id);
    const next = gltf.userData.vrm;
    if (!next) {
      VRMUtils.deepDispose(gltf.scene);
      throw Error('O arquivo não contém um avatar VRM válido.');
    }
    if (id !== loadId) { cleanup(next); return; }
    cleanup(vrm);
    vrm = next;
    pose = new AvatarMotion();
    VRMUtils.rotateVRM0(vrm);
    scene.add(vrm.scene);
    restPose();
    collectMaterials();
    draw(0);
    status.textContent = '';
    send('loaded');
    schedule();
  } catch (e) {
    if (id !== loadId) return;
    status.textContent = 'Modelo indisponível. Selecione um VRM em Configurações.';
    send('error', String(e).slice(0, 180));
  }
}

function expression(name, value) {
  const em = vrm.expressionManager;
  if (em?.getExpression(name)) em.setValue(name, value);
}

function draw(delta) {
  pose.step(delta, state);
  expression('blink', pose.blink);
  expression('happy', pose.smile);
  expression('aa', pose.aa);
  expression('ou', pose.ou);
  expression('ih', pose.ih);
  if (head) head.rotation.set(pose.pitch, pose.yaw, pose.roll);
  if (chest) chest.rotation.x = pose.breath;
  gaze.position.copy(camera.position);
  if (bounds.hp) {
    const distance = camera.position.z - bounds.hp.z;
    gaze.position.x += pose.gazeX * distance;
    gaze.position.y = bounds.hp.y + bounds.height * .04 + pose.gazeY * distance;
  }
  applyTint();
  vrm.update(delta);
  renderer.render(scene, camera);
}

function schedule() {
  if (state.paused || document.hidden || !vrm) {
    cancelAnimationFrame(frame);
    last = frame = 0;
  } else if (!frame) {
    frame = requestAnimationFrame(tick);
  }
}

function tick(now) {
  frame = 0;
  schedule();
  if (!frame) return;
  const interval = state.quality === 0 ? 1000 / 30 : 1000 / 60;
  if (now - last < interval - 1) return;
  const dt = last ? Math.min(.06, (now - last) / 1000) : 0;
  last = now;
  draw(dt);
}

try {
  renderer = new THREE.WebGLRenderer({antialias: true, alpha: true, powerPreference: 'low-power'});
  renderer.outputColorSpace = THREE.SRGBColorSpace;
  renderer.toneMapping = THREE.ACESFilmicToneMapping;
  renderer.toneMappingExposure = 1.02;
  document.body.prepend(renderer.domElement);
  size();
  renderer.domElement.addEventListener('webglcontextlost', e => {
    e.preventDefault();
    state.paused = true;
    schedule();
    send('error', 'Contexto gráfico perdido');
  });
  addEventListener('resize', size);
  document.addEventListener('visibilitychange', schedule);
  host?.addEventListener('message', e => {
    const m = e.data;
    if (m?.type === 'load') loadModel();
    if (m?.type !== 'state') return;
    const previous = state;
    state = {...state, ...m};
    if (previous.quality !== state.quality) size();
    else if (previous.framing !== state.framing) {
      frameCamera();
      if (vrm && state.paused) renderer.render(scene, camera);
    }
    schedule();
  });
  status.textContent = 'Importe um modelo VRM para começar.';
  send('ready');
} catch (e) {
  status.textContent = 'Aceleração 3D indisponível.';
  send('error', String(e).slice(0, 180));
}
addEventListener('pagehide', () => {
  cancelAnimationFrame(frame);
  cleanup(vrm);
  renderer?.dispose();
});
