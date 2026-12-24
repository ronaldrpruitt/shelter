// The cabinet: one small stage of its own that photographs luxuries, and turns the one you are looking at.
import * as THREE from 'three';
import { RoomEnvironment } from 'three/examples/jsm/environments/RoomEnvironment.js';
import { GUNS } from '../content/guns.js';
import { LUXURY_LOOKS } from '../content/luxuries.js';
import { buildCollected } from './guns.js';
import { bottle, wineCase } from './cabinet/bottles.js';
import { BOXES } from './cabinet/boxes.js';
import { JEWELS } from './cabinet/jewels.js';
import { KEEPSAKES } from './cabinet/keepsakes.js';

const VIEW = 26, // degrees
  TURN = 0.55, // radians a second
  START = -0.5,
  SWAY = 0.75,
  THUMB = 200, // pixels
  REVEAL = 0.7, // seconds
  STILL_THERE = 400, // milliseconds: a redraw of the screen, not a new look
  ONE_OF_THE_LAST = 3;

/** Wine comes by the case, unless there is hardly any of it left. */
export const isCase = ({ kind, rarity }) => kind === 'Wine' && rarity < ONE_OF_THE_LAST;

/** Lying on its side in the air, a little nose up. */
function hungGun(item) {
  const gun = buildCollected(item),
    hung = new THREE.Group();
  gun.scale.setScalar(4);
  gun.rotation.z = 0.12;
  gun.updateMatrixWorld(true);
  gun.position.x = -new THREE.Box3().setFromObject(gun).getCenter(new THREE.Vector3()).x;
  return hung.add(gun);
}

function build(item) {
  if (GUNS[item.id]) return hungGun(item);
  const [shape, colour] = LUXURY_LOOKS[item.id];
  const make = KEEPSAKES[shape] || JEWELS[shape];
  if (make) return new THREE.Group().add(...make(colour));
  if (BOXES[shape]) return BOXES[shape](item, colour);
  return isCase(item) ? wineCase(item, LUXURY_LOOKS[item.id]) : bottle(item, LUXURY_LOOKS[item.id]);
}

function disposeOf(root) {
  root.traverse((part) => {
    if (!part.isMesh) return;
    part.geometry.dispose();
    for (const material of [part.material].flat()) {
      material.map?.dispose();
      material.dispose();
    }
  });
}

class Cabinet {
  constructor() {
    this.renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true, preserveDrawingBuffer: true });
    this.renderer.toneMapping = THREE.ACESFilmicToneMapping;
    this.renderer.toneMappingExposure = 1.1;
    this.scene = new THREE.Scene();
    const maker = new THREE.PMREMGenerator(this.renderer);
    this.scene.environment = maker.fromScene(new RoomEnvironment(), 0.03).texture;
    this.scene.environmentIntensity = 0.6;
    maker.dispose();
    const key = new THREE.DirectionalLight('#ffe2bd', 1.7),
      rim = new THREE.DirectionalLight('#ff9a5c', 1.4);
    key.position.set(-3, 5, 5);
    rim.position.set(4, 3, -4);
    this.turntable = new THREE.Group();
    this.scene.add(key, rim, this.turntable);
    this.camera = new THREE.PerspectiveCamera(VIEW, 1, 0.1, 60);
    this.thumbs = new Map();
    this.canvas = this.renderer.domElement;
  }

  #place(item) {
    for (const old of [...this.turntable.children]) {
      this.turntable.remove(old);
      disposeOf(old);
    }
    const thing = build(item);
    this.turntable.add(thing);
    this.turntable.rotation.y = START;
    this.turntable.scale.setScalar(1);
    this.turntable.updateMatrixWorld(true);
    const box = new THREE.Box3().setFromObject(thing),
      size = box.getSize(new THREE.Vector3());
    this.middle = (box.min.y + box.max.y) / 2;
    // wide enough for whichever way it is turned
    this.reach = { high: size.y, wide: Math.hypot(size.x, size.z) };
  }

  #frame(aspect) {
    const half = Math.tan(THREE.MathUtils.degToRad(VIEW / 2)),
      { high, wide } = this.reach,
      away = Math.max(high / 2 / half, wide / 2 / half / aspect) * 1.04 + wide / 6;
    this.camera.aspect = aspect;
    this.camera.position.set(0, this.middle + away * 0.16, away);
    this.camera.lookAt(0, this.middle, 0);
    this.camera.updateProjectionMatrix();
  }

  /** A still picture as a data URL. */
  picture(item) {
    if (this.thumbs.has(item.item)) return this.thumbs.get(item.item);
    this.stop();
    this.renderer.setPixelRatio(1);
    this.renderer.setSize(THUMB, THUMB, false);
    this.#place(item);
    this.#frame(1);
    this.renderer.render(this.scene, this.camera);
    const url = this.canvas.toDataURL();
    this.thumbs.set(item.item, url);
    return url;
  }

  /** Turns it in this element until `stop`, or until the element is gone. */
  show(item, element) {
    const start = performance.now(),
      isSame = this.shown === item.item && start - this.lastTurn < STILL_THERE;
    this.stop();
    if (!isSame) this.began = start;
    this.shown = item.item;
    // a box is worth seeing from the front
    this.sways = Boolean(BOXES[LUXURY_LOOKS[item.id]?.[0]]);
    const { clientWidth: width, clientHeight: height } = element;
    this.renderer.setPixelRatio(Math.min(2, devicePixelRatio));
    this.renderer.setSize(width, height, false);
    this.#place(item);
    this.#frame(width / height);
    element.append(this.canvas);
    const turn = (now) => {
      if (!element.isConnected) return this.stop();
      const time = (now - this.began) / 1000,
        grown = Math.min(1, Math.max(0, time) / REVEAL);
      const turned = this.sways ? Math.sin(time * TURN * 1.4) * SWAY : START + time * TURN;
      this.turntable.rotation.y = turned - (1 - grown) ** 3 * 4;
      this.turntable.scale.setScalar(Math.max(0.01, 1 - (1 - grown) ** 3));
      this.renderer.render(this.scene, this.camera);
      this.lastTurn = now;
      this.frame = requestAnimationFrame(turn);
    };
    this.frame = requestAnimationFrame(turn);
  }

  stop() {
    cancelAnimationFrame(this.frame);
    this.canvas.remove();
  }
}

let cabinet;
/** Made when first needed: most games go a while without one. */
export const theCabinet = () => (cabinet ??= new Cabinet());
