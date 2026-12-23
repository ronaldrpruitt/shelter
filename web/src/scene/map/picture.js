// Small pictures of the models, so buildings can be recognised instead of read about.
import * as THREE from 'three';
import { models } from '../models/registry.js';
import { Astronaut } from '../crew/astronaut.js';
import { spawn } from '../models/spawn.js';

const SMALL = 220; // pixels
const pictures = {},
  studios = {}; // by size

function makeStudio(size) {
  const scene = new THREE.Scene(),
    sun = new THREE.DirectionalLight('#fff0dc', 4.2),
    sky = new THREE.HemisphereLight('#d8c8c0', '#7a4a34', 1.3),
    target = new THREE.WebGLRenderTarget(size, size, { samples: 4 });
  sun.position.set(-3, 4, 5);
  scene.add(sun, sky);
  target.texture.colorSpace = THREE.SRGBColorSpace;
  return {
    scene,
    target,
    camera: new THREE.PerspectiveCamera(24, 1, 0.1, 200),
    size,
    pixels: new Uint8Array(size * size * 4),
  };
}

/** Points the camera at the part of a model that is above the ground. */
function frameModel(camera, subject, scale) {
  const box = new THREE.Box3(),
    position = subject.solid.geometry.attributes.position,
    point = new THREE.Vector3();
  for (let i = 0; i < position.count; i += 3)
    box.expandByPoint(point.fromBufferAttribute(position, i).multiplyScalar(scale));
  box.min.y = Math.max(0, box.min.y);
  const centre = box.getCenter(new THREE.Vector3()),
    radius = box.getSize(point).length() / 2;
  camera.position.set(centre.x + radius * 2.2, centre.y + radius * 2.1, centre.z + radius * 3.6);
  camera.lookAt(centre);
}

/** Draws the studio with the game's own renderer, and leaves everything as it was. */
function shoot(world, studio) {
  const { renderer } = world,
    { scene, camera, target, pixels, size } = studio,
    shadowsDue = renderer.shadowMap.needsUpdate,
    haze = world.uFog(0),
    alpha = renderer.getClearAlpha(),
    colour = renderer.getClearColor(new THREE.Color());
  renderer.setRenderTarget(target);
  renderer.setClearColor(0, 0);
  renderer.clear();
  renderer.render(scene, camera);
  renderer.readRenderTargetPixels(target, 0, 0, size, size, pixels);
  renderer.setRenderTarget(null);
  renderer.setClearColor(colour, alpha);
  world.uFog(haze);
  renderer.shadowMap.needsUpdate = shadowsDue;
}

/** The graphics card gives rows from the bottom up; a canvas wants them from the top down. */
function toDataUrl({ pixels, size }) {
  const canvas = document.createElement('canvas');
  canvas.width = canvas.height = size;
  const row = size * 4; // bytes
  const context = canvas.getContext('2d'),
    image = context.createImageData(size, size);
  for (let y = 0; y < size; y++) {
    const source = (size - 1 - y) * row;
    image.data.set(pixels.subarray(source, source + row), y * row);
  }
  context.putImageData(image, 0, 0);
  return canvas.toDataURL();
}

/** Photographs one thing by itself. `frame` points the camera at it. */
export function photograph(world, subject, frame, size = SMALL) {
  const studio = (studios[size] ??= makeStudio(size));
  studio.scene.environment = world.scene.environment;
  studio.scene.environmentIntensity = 0.6;
  frame(studio.camera);
  studio.scene.add(subject);
  shoot(world, studio);
  studio.scene.remove(subject);
  return toDataUrl(studio);
}

/** A picture of a model as a data URL, or '' when there is no such model. */
export function picture(world, name) {
  if (pictures[name] || !models[name]) return pictures[name] || '';
  const subject = spawn(name);
  return (pictures[name] = photograph(world, subject, (camera) =>
    frameModel(camera, subject, models[name].scale),
  ));
}

/** What the people of each colony wear. */
const COLOURS = {
  vostok: [0.6, 0.17, 0.14],
  tianlong: [0.75, 0.5, 0.14],
  aurora: [0.2, 0.46, 0.62],
  meridian: [0.2, 0.5, 0.4],
  baikal: [0.24, 0.3, 0.58],
  solace: [0.62, 0.42, 0.55],
  kestrel: [0.66, 0.34, 0.14],
  halcyon: [0.36, 0.56, 0.6],
  ironwood: [0.32, 0.4, 0.2],
  cassini: [0.46, 0.28, 0.55],
};
const CHEST = 0.62,
  ARMS_LENGTH = 1.02;

/** Head and shoulders of a leader: of another colony, or, without a name, of yours. They face each other. */
export function portrait(world, colony) {
  const name = `leader ${colony}`;
  if (pictures[name]) return pictures[name];
  const person = new Astronaut(1),
    side = colony ? -1 : 1;
  if (colony) person.wear(colony, COLOURS[colony] || COLOURS.vostok);
  person.act(colony ? 'armsCrossed' : 'attention', 1);
  return (pictures[name] = photograph(world, person, (camera) => {
    camera.position.set(ARMS_LENGTH, CHEST + 0.08, side * 0.62);
    camera.lookAt(0, CHEST, 0);
  }));
}
