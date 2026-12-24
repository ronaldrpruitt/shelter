// Gold and stones, on dark cloth.
import * as THREE from 'three';
import { crystal, gold, lacquer, steel, cloth } from './materials.js';

const mesh = (geometry, material, at = [0, 0, 0]) => {
  const made = new THREE.Mesh(geometry, material);
  made.position.set(...at);
  return made;
};
const pad = (size = 1) =>
  mesh(new THREE.CylinderGeometry(size, size * 1.06, 0.16, 48), cloth('#241c26'), [0, 0.08, 0]);
const isGold = (colour) => new THREE.Color(colour).r > 0.7;
const cutStone = (size, colour) => new THREE.Mesh(new THREE.OctahedronGeometry(size, 1), crystal(colour));

function ring(colour) {
  const band = mesh(new THREE.TorusGeometry(0.62, 0.095, 24, 80), gold(), [0, 0.86, 0]);
  if (isGold(colour)) return [pad(0.9), band];
  const gem = cutStone(0.27, colour);
  gem.position.set(0, 1.6, 0);
  gem.scale.y = 0.75;
  const claws = [0, 1, 2, 3].map((i) => {
    const turn = (i * Math.PI) / 2 + Math.PI / 4;
    return mesh(new THREE.BoxGeometry(0.05, 0.26, 0.05), gold(), [
      Math.cos(turn) * 0.17,
      1.52,
      Math.sin(turn) * 0.17,
    ]);
  });
  return [pad(0.9), band, gem, ...claws];
}

/** Links along a loop, every other one on its side. */
function links(curve, count, size) {
  const metal = gold();
  return Array.from({ length: count }, (_, i) => {
    const share = i / count,
      link = mesh(new THREE.TorusGeometry(size, size * 0.3, 10, 24).scale(1.35, 1, 1), metal);
    link.position.copy(curve.getPointAt(share));
    link.lookAt(link.position.clone().add(new THREE.Vector3(0, 1, 0)));
    const along = curve.getTangentAt(share);
    link.quaternion.setFromUnitVectors(new THREE.Vector3(1, 0, 0), along);
    link.rotateX(i % 2 ? Math.PI / 2 : 0);
    return link;
  });
}

const loop = (width, deep, up) =>
  new THREE.CatmullRomCurve3(
    Array.from({ length: 16 }, (_, i) => {
      const turn = (i * Math.PI) / 8;
      return new THREE.Vector3(Math.cos(turn) * width, up + Math.sin(turn * 3) * 0.02, Math.sin(turn) * deep);
    }),
    true,
  );

const chain = () => [
  pad(1.15),
  ...links(loop(0.9, 0.7, 0.24), 34, 0.075),
  ...links(loop(0.52, 0.4, 0.25), 20, 0.075),
];

function coins() {
  const metal = gold();
  return [
    pad(0.9),
    ...[-0.34, 0.34].flatMap((x) => [
      mesh(new THREE.CylinderGeometry(0.3, 0.3, 0.09, 40).rotateX(Math.PI / 2.6), metal, [x, 0.5, 0.1]),
      mesh(new THREE.TorusGeometry(0.24, 0.02, 10, 40).rotateX(-Math.PI / 7.6), metal, [x, 0.52, 0.16]),
      mesh(new THREE.BoxGeometry(0.07, 0.07, 0.36), metal, [x, 0.4, -0.12]),
      mesh(new THREE.BoxGeometry(0.26, 0.09, 0.09), metal, [x, 0.34, -0.3]),
    ]),
  ];
}

function watch() {
  const face = new THREE.Group(),
    hand = (long, turn) => {
      const pointer = mesh(
        new THREE.BoxGeometry(0.035, long, 0.015).translate(0, long / 2, 0),
        lacquer('#1a1410'),
        [0, 0, 0.11],
      );
      pointer.rotation.z = turn;
      return pointer;
    };
  face.add(
    mesh(new THREE.CylinderGeometry(0.7, 0.7, 0.18, 64).rotateX(Math.PI / 2), gold()),
    mesh(
      new THREE.CylinderGeometry(0.6, 0.6, 0.02, 64).rotateX(Math.PI / 2),
      lacquer('#efe6d2'),
      [0, 0, 0.092],
    ),
    mesh(new THREE.TorusGeometry(0.64, 0.045, 14, 64), gold(), [0, 0, 0.09]),
    mesh(new THREE.TorusGeometry(0.13, 0.03, 12, 32), gold(), [0, 0.9, 0]),
    mesh(new THREE.CylinderGeometry(0.06, 0.06, 0.12, 20), gold(), [0, 0.74, 0]),
    hand(0.32, -0.9),
    hand(0.48, 0.7),
  );
  for (let i = 0; i < 12; i++) {
    const turn = (i * Math.PI) / 6,
      mark = mesh(new THREE.BoxGeometry(0.025, 0.09, 0.01), lacquer('#1a1410'), [
        Math.sin(turn) * 0.5,
        Math.cos(turn) * 0.5,
        0.106,
      ]);
    mark.rotation.z = -turn;
    face.add(mark);
  }
  face.position.y = 0.92;
  face.rotation.x = -0.14;
  return [pad(0.85), face];
}

function pendant(colour) {
  const curve = new THREE.CatmullRomCurve3(
      [
        [-0.55, 2.1, 0],
        [-0.42, 1.6, 0.02],
        [0, 1.12, 0.04],
        [0.42, 1.6, 0.02],
        [0.55, 2.1, 0],
      ].map((p) => new THREE.Vector3(...p)),
    ),
    gem = cutStone(0.32, colour);
  gem.position.set(0, 0.68, 0.04);
  gem.scale.set(0.85, 1.15, 0.6);
  return [
    ...links(curve, 26, 0.05),
    gem,
    mesh(new THREE.TorusGeometry(0.34, 0.045, 14, 48).scale(0.9, 1.15, 1), gold(), [0, 0.68, 0.04]),
    mesh(new THREE.TorusGeometry(0.06, 0.02, 10, 20), gold(), [0, 1.1, 0.04]),
  ];
}

/** Five bars, stacked three and two. */
function bars() {
  const outline = new THREE.Shape(
      [
        [-0.24, 0],
        [0.24, 0],
        [0.18, 0.26],
        [-0.18, 0.26],
      ].map(([x, y]) => new THREE.Vector2(x, y)),
    ),
    bar = new THREE.ExtrudeGeometry(outline, {
      depth: 1.2,
      bevelSize: 0.02,
      bevelThickness: 0.02,
      bevelSegments: 3,
    }).translate(0, 0, -0.6),
    metal = gold();
  return [
    [-0.54, 0.02],
    [0, 0.02],
    [0.54, 0.02],
    [-0.27, 0.32],
    [0.27, 0.32],
  ].map(([x, y]) => mesh(bar.clone(), metal, [x, y, 0]));
}

function crown(colour) {
  const metal = gold(),
    parts = [
      pad(1.02),
      mesh(new THREE.TorusGeometry(0.78, 0.05, 14, 80).rotateX(Math.PI / 2), metal, [0, 0.34, 0]),
    ];
  metal.color.set(colour);
  for (let i = -4; i <= 4; i++) {
    const turn = i * 0.3 + Math.PI / 2,
      tall = 0.85 - Math.abs(i) * 0.13,
      [x, z] = [Math.cos(turn) * 0.78, Math.sin(turn) * 0.78],
      leaf = mesh(new THREE.ConeGeometry(0.1, tall, 4), metal, [x, 0.34 + tall / 2, z]),
      gem = cutStone(0.075, i % 2 ? '#dfe9f2' : '#b7d4ea');
    leaf.rotation.y = -turn;
    gem.position.set(x * 1.06, 0.42, z * 1.06);
    parts.push(
      leaf,
      gem,
      mesh(new THREE.SphereGeometry(0.045, 16, 12), steel('#f2ead8'), [x, 0.36 + tall, z]),
    );
  }
  return parts;
}

export const JEWELS = { ring, chain, coins, watch, pendant, bars, crown };
