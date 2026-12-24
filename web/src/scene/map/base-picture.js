// Their base as a scout photographed it from the hills.
import * as THREE from 'three';
import { FULL_TURN } from '../maths.js';
import { instanced, spawn, standing } from '../models/spawn.js';
import { rng } from '../noise.js';
import { basePlan, PLOT } from '../outpost/plans.js';
import { shared } from '../shared.js';
import { photograph } from './picture.js';

const SIZE = 640, // pixels
  ROCKS = 150,
  ROCKS_REACH = 75, // metres
  ROOM = 9, // metres round a building that are free of rocks
  LABEL_BELOW = 3, // percent
  LABELS = { left: 14, right: 86, bottom: 84 }; // percent: how near the edge one may be
const pictures = {};
let shade = null;

/** A soft dark patch, so that a building stands on the ground. */
function shadeUnder(x, z) {
  if (!shade) {
    const canvas = document.createElement('canvas');
    canvas.width = canvas.height = 64;
    const context = canvas.getContext('2d'),
      fade = context.createRadialGradient(32, 32, 10, 32, 32, 32);
    fade.addColorStop(0, 'rgb(30 12 6 / 0.75)');
    fade.addColorStop(1, 'rgb(30 12 6 / 0)');
    context.fillStyle = fade;
    context.fillRect(0, 0, 64, 64);
    const map = new THREE.CanvasTexture(canvas);
    shade = {
      geometry: new THREE.PlaneGeometry(17, 13).rotateX(-Math.PI / 2),
      material: new THREE.MeshBasicMaterial({ map, transparent: true, depthWrite: false }),
    };
  }
  const patch = new THREE.Mesh(shade.geometry, shade.material);
  patch.position.set(x + 2, 0.06, z - 1.5);
  return patch;
}

function addRocks(group, places, seed) {
  const random = rng(seed),
    lists = { Rock1: [], Pebble: [] };
  for (let i = 0; i < ROCKS; i++) {
    const x = (random() - 0.5) * 2 * ROCKS_REACH,
      z = (random() - 0.5) * 2 * ROCKS_REACH,
      name = i % 7 ? 'Pebble' : 'Rock1',
      size = name === 'Pebble' ? 0.3 + random() * 0.6 : 0.8 + random() * 2;
    if (places.some((place) => Math.hypot(place.x - x, place.z - z) < ROOM)) continue;
    lists[name].push(standing(x, -size * 0.2, z, random() * FULL_TURN, size));
  }
  for (const [name, list] of Object.entries(lists)) if (list.length) group.add(instanced(name, list));
}

/** Where a label goes, in percent. Never so near the edge that it is cut off. */
function labelAt(position, camera) {
  const point = position.clone().project(camera),
    x = (point.x + 1) * 50,
    y = (1 - point.y) * 50 + LABEL_BELOW;
  return { x: Math.min(LABELS.right, Math.max(LABELS.left, x)), y: Math.min(LABELS.bottom, y) };
}

/** The gravel of the hills, laid out flat. */
function groundTexture() {
  const map = shared.uGravelC.value.clone();
  map.colorSpace = THREE.SRGBColorSpace;
  map.wrapS = map.wrapT = THREE.RepeatWrapping;
  map.repeat.set(26, 26);
  return map;
}

function buildBase(buildings) {
  const group = new THREE.Group(),
    ground = new THREE.Mesh(
      new THREE.PlaneGeometry(400, 400).rotateX(-Math.PI / 2),
      new THREE.MeshStandardMaterial({ map: groundTexture(), color: '#c08a6c', roughness: 1 }),
    ),
    at = {};
  group.add(ground);
  for (const [name, x, z, turn] of basePlan(buildings)) {
    const model = spawn(name);
    model.position.set(x, 0, z);
    model.rotation.y = turn;
    group.add(model);
  }
  for (const { name, x, y } of buildings.filter((building) => building.name !== 'Wall')) {
    at[name] = new THREE.Vector3(x * PLOT, 0, y * PLOT);
    group.add(shadeUnder(x * PLOT, y * PLOT));
  }
  addRocks(group, Object.values(at), buildings.length * 97 + 5);
  return { group, at };
}

/** The picture, and where on it the label of each building goes. */
export function basePicture(world, id, buildings) {
  const name = `${id} ${buildings.map((b) => b.name + (b.down ? '-' : '')).join()}`;
  if (pictures[name]) return pictures[name];
  const { group, at } = buildBase(buildings),
    spots = {};
  const frame = (camera) => {
    if (buildings.some((building) => building.name === 'Wall')) camera.position.set(0, 132, 108);
    else camera.position.set(0, 100, 82);
    camera.lookAt(0, 0, 3);
    camera.updateMatrixWorld();
    for (const [building, position] of Object.entries(at)) spots[building] = labelAt(position, camera);
  };
  return (pictures[name] = { url: photograph(world, group, frame, SIZE), spots });
}
