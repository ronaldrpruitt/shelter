// What people and robots carry: a crate of supplies, or a gun.
import * as THREE from 'three';

function box(width, height, depth, colour, roughness, metalness) {
  const mesh = new THREE.Mesh(
    new THREE.BoxGeometry(width, height, depth),
    new THREE.MeshStandardMaterial({ color: colour, roughness, metalness }),
  );
  mesh.castShadow = true;
  return mesh;
}

export function makeCrate() {
  const body = box(0.15, 0.13, 0.235, '#b9b5ac', 0.6, 0),
    band = box(0.156, 0.022, 0.241, '#54585c', 0.6, 0.7),
    strap = box(0.153, 0.136, 0.05, '#b4572a', 0.6, 0),
    crate = new THREE.Group();
  band.position.y = 0.03;
  for (const part of [body, band, strap]) part.receiveShadow = true;
  crate.add(body, band, strap);
  crate.visible = false;
  return crate;
}

/** Side views, as [along, up], of a gun lying with its barrel to the right. */
const RECEIVER = [
    [-0.1, 0.03],
    [0.09, 0.03],
    [0.12, 0.012],
    [0.12, -0.026],
    [-0.02, -0.026],
    [-0.1, -0.014],
  ],
  STOCK = [
    [-0.23, 0.026],
    [-0.1, 0.022],
    [-0.1, -0.006],
    [-0.2, -0.046],
    [-0.23, -0.046],
  ],
  GRIP = [
    [-0.075, -0.014],
    [-0.04, -0.02],
    [-0.062, -0.085],
    [-0.095, -0.08],
  ],
  MAGAZINE = [
    [0.005, -0.024],
    [0.055, -0.024],
    [0.085, -0.1],
    [0.04, -0.108],
  ];

/** A flat piece with sharp edges, cut to a side view. */
export function plate(corners, thickness, colour) {
  const outline = new THREE.Shape(corners.map(([along, up]) => new THREE.Vector2(along, up))),
    shape = new THREE.ExtrudeGeometry(outline, {
      depth: thickness,
      bevelSize: 0.004,
      bevelThickness: 0.004,
      bevelSegments: 1,
    }),
    mesh = new THREE.Mesh(
      shape.translate(0, 0, -thickness / 2),
      new THREE.MeshStandardMaterial({ color: colour, roughness: 0.42, metalness: 0.55 }),
    );
  mesh.castShadow = true;
  return mesh;
}

function placed(mesh, x, y) {
  mesh.position.set(x, y, 0);
  return mesh;
}

const DARK = '#24272b',
  DARKEST = '#15171a';

/** An angular gun with a square muzzle. `stripe` says whose it is. */
function makeGun(stripe) {
  const gun = new THREE.Group();
  gun.add(
    plate(RECEIVER, 0.036, '#43484e'),
    plate(STOCK, 0.024, DARK),
    plate(GRIP, 0.022, DARKEST),
    plate(MAGAZINE, 0.024, DARK),
    placed(box(0.15, 0.034, 0.044, DARK, 0.5, 0.4), 0.18, 0),
    placed(box(0.1, 0.013, 0.013, DARKEST, 0.4, 0.7), 0.29, 0.004),
    placed(box(0.05, 0.008, 0.052, stripe, 0.5, 0.3), 0.16, 0.014),
  );
  return gun;
}

export function makeRifle(enemy) {
  const rifle = new THREE.Group();
  rifle.add(makeGun(enemy ? '#b3301c' : '#c86a2c'));
  rifle.children[0].scale.setScalar(0.8);
  rifle.visible = false;
  return rifle;
}

/** Bigger, with a sight and a muzzle brake. Only a robot can lift it. */
export function makeHeavyRifle() {
  const rifle = makeGun('#a8201a');
  rifle.add(
    placed(box(0.045, 0.028, 0.034, DARKEST, 0.4, 0.7), 0.35, 0.004),
    placed(box(0.16, 0.01, 0.016, DARKEST, 0.5, 0.5), 0, 0.042),
    placed(box(0.05, 0.024, 0.02, DARKEST, 0.4, 0.6), -0.01, 0.058),
  );
  return rifle;
}
