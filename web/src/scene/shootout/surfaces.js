// What cloth, leather and worn metal look like from an arm's length: small textures painted once, and a sky to reflect.
import * as THREE from 'three';
import { rng } from '../noise.js';

const SIZE = 256;

function paintTexture(draw, { isColour = false, repeat = 1 } = {}) {
  const canvas = document.createElement('canvas');
  canvas.width = canvas.height = SIZE;
  draw(canvas.getContext('2d'), rng(9));
  const texture = new THREE.CanvasTexture(canvas);
  texture.wrapS = texture.wrapT = THREE.RepeatWrapping;
  texture.repeat.setScalar(repeat);
  texture.anisotropy = 8;
  if (isColour) texture.colorSpace = THREE.SRGBColorSpace;
  return texture;
}

const grey = (value, opacity = 1) => `rgba(${value},${value},${value},${opacity})`;

function speckle(context, random, count, size, opacity) {
  for (let i = 0; i < count; i++) {
    context.fillStyle = grey(random() * 255, opacity);
    context.fillRect(random() * SIZE, random() * SIZE, size, size);
  }
}

/** Threads over and under each other. */
function weave(context, random) {
  context.fillStyle = grey(128);
  context.fillRect(0, 0, SIZE, SIZE);
  for (let y = 0; y < SIZE; y += 4)
    for (let x = 0; x < SIZE; x += 4) {
      const isOver = (x + y) % 8 === 0;
      context.fillStyle = grey(isOver ? 165 + random() * 35 : 80 + random() * 35);
      context.fillRect(x, y, isOver ? 4 : 3, isOver ? 3 : 4);
    }
}

function leather(context, random) {
  context.fillStyle = grey(140);
  context.fillRect(0, 0, SIZE, SIZE);
  for (let i = 0; i < 900; i++) {
    const [x, y, radius] = [random() * SIZE, random() * SIZE, 2 + random() * 4];
    context.strokeStyle = grey(70, 0.35);
    context.beginPath();
    context.arc(x, y, radius, 0, 6.3);
    context.stroke();
  }
  speckle(context, random, 5000, 1, 0.2);
}

/** Mostly even, with long fine scratches and rubbed patches. */
function wear(context, random) {
  context.fillStyle = grey(190);
  context.fillRect(0, 0, SIZE, SIZE);
  for (let i = 0; i < 26; i++) {
    const [x, y, radius] = [random() * SIZE, random() * SIZE, 12 + random() * 40],
      patch = context.createRadialGradient(x, y, 0, x, y, radius);
    patch.addColorStop(0, grey(random() < 0.5 ? 120 : 235, 0.3));
    patch.addColorStop(1, grey(190, 0));
    context.fillStyle = patch;
    context.fillRect(0, 0, SIZE, SIZE);
  }
  speckle(context, random, 9000, 1, 0.13);
  for (let i = 0; i < 70; i++) {
    const [x, y, turn] = [random() * SIZE, random() * SIZE, (random() - 0.5) * 0.7],
      length = 6 + random() * 46;
    context.strokeStyle = grey(random() < 0.6 ? 255 : 90, 0.25 + random() * 0.4);
    context.lineWidth = 0.6 + random() * 0.6;
    context.beginPath();
    context.moveTo(x, y);
    context.lineTo(x + Math.cos(turn) * length, y + Math.sin(turn) * length);
    context.stroke();
  }
}

/** Dust that settled in the cloth. */
function dirt(context, random) {
  context.fillStyle = '#fff';
  context.fillRect(0, 0, SIZE, SIZE);
  for (let i = 0; i < 60; i++) {
    const [x, y, radius] = [random() * SIZE, random() * SIZE, 10 + random() * 46],
      patch = context.createRadialGradient(x, y, 0, x, y, radius);
    patch.addColorStop(0, `rgba(176,112,74,${0.1 + random() * 0.2})`);
    patch.addColorStop(1, 'rgba(176,112,74,0)');
    context.fillStyle = patch;
    context.fillRect(0, 0, SIZE, SIZE);
  }
}

/** The last light over the hills, for metal to shine in. */
function sunsetReflection(renderer) {
  const scene = new THREE.Scene(),
    shell = new THREE.SphereGeometry(10, 32, 16),
    colours = [],
    { position } = shell.attributes,
    [ground, glow, sky] = [
      new THREE.Color('#3a1a0e'),
      new THREE.Color('#f2a868'),
      new THREE.Color('#7d6a66'),
    ];
  for (let i = 0; i < position.count; i++) {
    const up = position.getY(i) / 10,
      towardSun = Math.max(0, position.getX(i) / 10) ** 3,
      colour = up < 0 ? ground.clone() : glow.clone().lerp(sky, Math.min(1, up * 2.4));
    if (up > -0.05 && up < 0.5) colour.multiplyScalar(1 + towardSun * 5);
    colours.push(colour.r, colour.g, colour.b);
  }
  shell.setAttribute('color', new THREE.Float32BufferAttribute(colours, 3));
  scene.add(new THREE.Mesh(shell, new THREE.MeshBasicMaterial({ vertexColors: true, side: THREE.BackSide })));
  const generator = new THREE.PMREMGenerator(renderer),
    { texture } = generator.fromScene(scene, 0.02);
  generator.dispose();
  return texture;
}

let made = null;

/** Every surface there is, made the first time somebody asks. */
export function surfaces(renderer) {
  if (made) return made;
  const envMap = sunsetReflection(renderer),
    scratched = paintTexture(wear, { repeat: 5 }),
    dusty = paintTexture(dirt, { isColour: true }),
    metal = (color, roughness, metalness = 0.85) =>
      new THREE.MeshStandardMaterial({
        color,
        roughness,
        metalness,
        envMap,
        envMapIntensity: 0.9,
        roughnessMap: scratched,
        bumpMap: scratched,
        bumpScale: 0.25,
      }),
    cloth = (color, bump, options = {}) =>
      new THREE.MeshStandardMaterial({
        color,
        roughness: 0.92,
        metalness: 0,
        envMap,
        envMapIntensity: 0.35,
        bumpMap: paintTexture(bump, { repeat: 3 }),
        bumpScale: 1.1,
        map: dusty,
        ...options,
      });
  made = { metal, cloth, weave, leather, envMap };
  return made;
}
