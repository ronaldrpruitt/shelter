// What hangs under an armed drone: two flat launchers with two missiles each, and a short gun on a ball.
import * as THREE from 'three';
import { mats } from '../models/materials.js';
import { Hull, PAINTS, at } from '../models/hull.js';

const { armour, grey, dark, orange, heat, blue } = PAINTS;
const LOW = -0.16, // metres: just under the body
  OUT = 0.62,
  TUBES = [-0.13, 0.13];

function launcher(hull, side) {
  const z = side * OUT;
  hull.box(armour, 0.78, 0.2, 0.6, 0, LOW, z);
  hull.box(orange, 0.12, 0.205, 0.605, -0.2, LOW, z);
  // both ends are open, and the back slopes in
  for (const end of [-1, 1]) hull.box(dark, 0.06, 0.15, 0.54, end * 0.38, LOW, z);
  hull.box(dark, 0.5, 0.03, 0.44, -0.06, LOW + 0.11, z);
  // an arm from the body holds it
  for (const x of [-0.14, 0.14])
    hull.beam(grey, at(x * 0.6, LOW + 0.16, side * 0.06), at(x, LOW + 0.1, z), 0.07);
  hull.box(blue, 0.4, 0.025, 0.02, 0.05, LOW + 0.06, z + side * 0.305);
}

/** The gun: wide and flat, with vents along it. */
function gun(hull) {
  hull.add(new THREE.SphereGeometry(0.17, 14, 10), dark, 0.12, LOW - 0.08, 0);
  hull.box(armour, 0.46, 0.13, 0.24, 0.3, LOW - 0.16, 0);
  hull.box(grey, 0.34, 0.07, 0.05, 0.64, LOW - 0.16, -0.06);
  hull.box(grey, 0.34, 0.07, 0.05, 0.64, LOW - 0.16, 0.06);
  for (const x of [0.2, 0.3, 0.4]) hull.box(heat, 0.03, 0.02, 0.18, x, LOW - 0.092, 0);
}

let shape = null;

function solidShape() {
  if (shape) return shape;
  const hull = new Hull();
  launcher(hull, -1);
  launcher(hull, 1);
  gun(hull);
  return (shape = hull.finish());
}

/** A light at both ends of each missile. `show(left)` puts out the ones that are gone. */
export function makeArmament() {
  const { scale, solid } = solidShape(),
    group = new THREE.Group(),
    body = new THREE.Mesh(solid, mats.live),
    tip = new THREE.CircleGeometry(0.07, 16).rotateY(Math.PI / 2),
    material = new THREE.MeshBasicMaterial({ color: new THREE.Color(2.2, 0.75, 0.2) });
  body.scale.setScalar(scale);
  body.castShadow = true;
  group.add(body);
  const tips = TUBES.flatMap((z) =>
    [-1, 1].map((side) => {
      const missile = new THREE.Group(),
        back = new THREE.Mesh(tip, material),
        front = new THREE.Mesh(tip, material);
      front.position.x = 0.415;
      back.position.x = -0.415;
      back.rotation.y = Math.PI;
      missile.position.set(0, LOW, side * OUT + z);
      missile.add(front, back);
      group.add(missile);
      return missile;
    }),
  );
  return { group, show: (left) => tips.forEach((missile, i) => (missile.visible = i < left)) };
}
