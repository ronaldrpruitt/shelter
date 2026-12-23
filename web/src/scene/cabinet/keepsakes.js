// Things that stand for something: finds from trips, and what your own people make.
import * as THREE from 'three';
import { Humanoid } from '../crew/humanoid.js';
import { makeHeavyRifle } from '../crew/gear.js';
import { cloth, crystal, gold, steel, stone, wood } from './materials.js';

const mesh = (geometry, material) => new THREE.Mesh(geometry, material);
const plinth = () => {
  const base = mesh(new THREE.CylinderGeometry(0.85, 0.95, 0.22, 48), wood('#3a2418'));
  base.position.y = 0.11;
  return base;
};

/** The same bumps every time, so a stone does not change between looks. */
const bump = (x, y, z) => Math.sin(x * 7.1 + y * 3.3) * Math.cos(z * 5.7 - y * 4.1);

function roughen(geometry, amount) {
  const at = geometry.attributes.position,
    point = new THREE.Vector3();
  for (let i = 0; i < at.count; i++) {
    point.fromBufferAttribute(at, i);
    point.multiplyScalar(1 + bump(point.x, point.y, point.z) * amount);
    at.setXYZ(i, point.x, point.y, point.z);
  }
  geometry.computeVertexNormals();
  return geometry;
}

function gem(colour) {
  const stoneCut = mesh(roughen(new THREE.IcosahedronGeometry(0.85, 1), 0.16), crystal(colour));
  stoneCut.scale.set(0.8, 1.15, 0.75);
  stoneCut.position.y = 1.2;
  return [plinth(), stoneCut];
}

function pearls(colour) {
  const bowl = mesh(
      new THREE.LatheGeometry(
        [
          [0, 0],
          [0.5, 0],
          [1, 0.5],
          [1.05, 0.52],
          [0.95, 0.52],
          [0, 0.12],
        ].map(([x, y]) => new THREE.Vector2(x, y)),
        48,
      ),
      wood('#4a2c1a'),
    ),
    shared = steel(colour),
    parts = [bowl];
  for (let i = 0; i < 46; i++) {
    const out = Math.sqrt(i / 46) * 0.8,
      turn = i * 2.4,
      ball = mesh(new THREE.SphereGeometry(0.11 + (i % 3) * 0.015, 20, 14), shared);
    ball.position.set(Math.cos(turn) * out, 0.62 - out * 0.12, Math.sin(turn) * out);
    parts.push(ball);
  }
  return parts;
}

function slab(colour) {
  const piece = mesh(roughen(new THREE.CylinderGeometry(0.95, 0.95, 0.2, 40, 1), 0.09), steel(colour));
  piece.rotation.set(Math.PI / 2, 0, 0.3);
  piece.position.y = 1.12;
  if (colour === '#a4573a') piece.material = stone(colour);
  return [plinth(), piece];
}

function flag(colour) {
  const sheet = new THREE.PlaneGeometry(1.5, 0.95, 24, 12),
    at = sheet.attributes.position;
  for (let i = 0; i < at.count; i++) {
    const share = (at.getX(i) + 0.75) / 1.5;
    at.setZ(i, Math.sin(share * 7) * 0.12 * share);
    at.setY(i, at.getY(i) - share * share * 0.18);
  }
  sheet.computeVertexNormals();
  const pole = mesh(new THREE.CylinderGeometry(0.035, 0.035, 2.5, 16), steel()),
    canvas = mesh(sheet, cloth(colour));
  pole.position.set(-0.6, 1.45, 0);
  canvas.position.set(0.17, 2.15, 0);
  return [plinth().translateX(-0.3), pole, canvas];
}

function wheel(colour) {
  const parts = [plinth()],
    turning = new THREE.Group(),
    metal = steel(colour);
  turning.add(mesh(new THREE.CylinderGeometry(0.95, 0.95, 0.6, 48, 1, true).rotateX(Math.PI / 2), metal));
  metal.side = THREE.DoubleSide;
  for (let i = 0; i < 24; i++) {
    const tread = mesh(new THREE.BoxGeometry(0.05, 0.07, 0.62), metal);
    tread.position.set(Math.cos((i * Math.PI) / 12) * 0.97, Math.sin((i * Math.PI) / 12) * 0.97, 0);
    tread.rotation.z = (i * Math.PI) / 12 + Math.PI / 2;
    turning.add(tread);
  }
  for (let i = 0; i < 6; i++) {
    const spoke = mesh(new THREE.BoxGeometry(0.07, 0.92, 0.1), metal);
    spoke.position.set(Math.cos((i * Math.PI) / 3) * 0.48, Math.sin((i * Math.PI) / 3) * 0.48, 0);
    spoke.rotation.z = (i * Math.PI) / 3 + Math.PI / 2;
    turning.add(spoke);
  }
  turning.add(mesh(new THREE.CylinderGeometry(0.16, 0.16, 0.5, 24).rotateX(Math.PI / 2), metal));
  turning.position.y = 1.2;
  return [...parts, turning];
}

/** Long stem, small bowl near the end, feathers hanging from the middle. */
function pipe(colour) {
  const stem = mesh(new THREE.BoxGeometry(2.7, 0.11, 0.15), wood(colour)),
    bowl = mesh(
      new THREE.LatheGeometry(
        [
          [0.1, -0.12],
          [0.17, 0],
          [0.15, 0.3],
          [0.21, 0.42],
          [0.12, 0.42],
          [0.08, 0.1],
        ].map(([x, y]) => new THREE.Vector2(x, y)),
        32,
      ),
      stone('#8f3b2a'),
    ),
    parts = [stem, bowl];
  bowl.position.set(1.12, 0.06, 0);
  for (const x of [-0.5, -0.36, -0.22]) {
    const wrap = mesh(new THREE.BoxGeometry(0.08, 0.14, 0.18), cloth('#c9a24a'));
    wrap.position.set(x, 0, 0);
    parts.push(wrap);
  }
  for (const [x, lean] of [
    [-0.5, 0.25],
    [-0.36, 0],
    [-0.22, -0.25],
  ]) {
    const feather = mesh(
      new THREE.CircleGeometry(0.5, 24).scale(0.16, 1, 1),
      cloth(lean ? '#efe6d4' : '#b0392a'),
    );
    feather.position.set(x - lean * 0.5, -0.55, 0.05);
    feather.rotation.z = -lean;
    parts.push(feather);
  }
  for (const part of parts) part.position.y += 1.25;
  return parts;
}

function vase(colour) {
  const outline = [
      [0.01, 0],
      [0.4, 0],
      [0.72, 0.6],
      [0.62, 1.2],
      [0.28, 1.65],
      [0.26, 1.8],
      [0.46, 2.1],
    ].map(([x, y]) => new THREE.Vector3(x, y, 0)),
    line = new THREE.CatmullRomCurve3(outline).getPoints(60).map((p) => new THREE.Vector2(p.x, p.y)),
    blown = crystal(colour);
  Object.assign(blown, { flatShading: false, side: THREE.DoubleSide, transparent: true, opacity: 0.88 });
  return [mesh(new THREE.LatheGeometry(line, 64), blown)];
}

/** The base as a small bronze: domes, tunnels and a mast. */
function dome() {
  const metal = gold(),
    parts = [plinth().translateY(0)],
    places = [
      [0, 0, 0.36],
      [0.52, 0.12, 0.2],
      [-0.45, 0.3, 0.22],
      [-0.2, -0.5, 0.18],
      [0.4, -0.42, 0.15],
    ];
  for (const [x, z, size] of places) {
    const shell = mesh(new THREE.SphereGeometry(size, 32, 16, 0, Math.PI * 2, 0, Math.PI / 2), metal),
      way = mesh(new THREE.CapsuleGeometry(0.05, Math.hypot(x, z), 4, 12), metal);
    shell.position.set(x, 0.22, z);
    way.rotation.set(Math.PI / 2, 0, Math.atan2(-x, z), 'YXZ');
    way.rotation.set(0, 0, 0);
    way.lookAt(x, 0, z);
    way.rotateX(Math.PI / 2);
    way.position.set(x / 2, 0.25, z / 2);
    parts.push(shell, way);
  }
  const mast = mesh(new THREE.CylinderGeometry(0.012, 0.02, 0.8, 12), metal);
  mast.position.set(0.1, 0.9, 0);
  parts.push(mast);
  return parts;
}

const gilded = (root) => {
  const metal = gold();
  root.traverse((part) => {
    if (part.isMesh) part.material = metal;
  });
  return root;
};

function rifle() {
  const gun = gilded(makeHeavyRifle());
  gun.scale.setScalar(4.2);
  gun.position.y = 1.15;
  const stand = [-0.5, 0.5].map((x) => {
    const post = mesh(new THREE.BoxGeometry(0.08, 0.85, 0.3), wood('#3a2418'));
    post.position.set(x, 0.6, 0);
    return post;
  });
  const foot = mesh(new THREE.BoxGeometry(1.7, 0.16, 0.7), wood('#3a2418'));
  foot.position.y = 0.1;
  return [foot, ...stand, gun];
}

function robot() {
  const figure = new Humanoid({ armour: 1, weapon: 0, levels: [0] });
  figure.act?.('attention', 1);
  gilded(figure.body.parent);
  figure.scale.multiplyScalar(2.6 / new THREE.Box3().setFromObject(figure).getSize(new THREE.Vector3()).y);
  figure.position.y = 0.22;
  figure.rotation.y = -Math.PI / 2;
  return [plinth(), figure];
}

export const KEEPSAKES = { gem, pearls, slab, flag, wheel, pipe, vase, dome, rifle, robot };
