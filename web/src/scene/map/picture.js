// Small pictures of the models, so buildings can be recognised instead of read about.
import * as THREE from 'three';
import { models } from '../models/registry.js';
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
