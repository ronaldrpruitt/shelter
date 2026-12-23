// Boxes, tins and pressed tea.
import * as THREE from 'three';
import { gold, label, lacquer, stone, wood } from './materials.js';

const mesh = (geometry, material) => new THREE.Mesh(geometry, material);

function lying(item, width, depth, height) {
  const sheet = mesh(new THREE.PlaneGeometry(width, depth), label(item, width / depth));
  sheet.rotation.x = -Math.PI / 2;
  sheet.position.y = height;
  return sheet;
}

/** An open cigar box, with the lid standing up behind. */
function cigars(item, colour) {
  const group = new THREE.Group(),
    cedar = wood('#9a5a30'),
    base = mesh(new THREE.BoxGeometry(2.6, 0.5, 1.7), cedar),
    lid = mesh(new THREE.BoxGeometry(2.6, 1.7, 0.08), cedar),
    leaf = stone('#4b2d1a'),
    band = lacquer(colour),
    picture = mesh(new THREE.PlaneGeometry(2.3, 1.4), label(item, 2.3 / 1.4));
  base.position.y = 0.25;
  lid.position.set(0, 1.28, -0.98);
  lid.rotation.x = -0.18;
  picture.position.set(0, 1.28, -0.935);
  picture.rotation.x = -0.18;
  group.add(base, lid, picture);
  for (let i = 0; i < 10; i++) {
    const x = -1.1 + i * 0.245,
      roll = mesh(new THREE.CapsuleGeometry(0.112, 1.25, 6, 16), leaf),
      ring = mesh(new THREE.CylinderGeometry(0.117, 0.117, 0.18, 20), band);
    for (const part of [roll, ring]) part.rotation.x = Math.PI / 2;
    roll.position.set(x, 0.55, 0);
    ring.position.set(x, 0.55, 0.35);
    group.add(roll, ring);
  }
  return group;
}

function tin(item, colour) {
  const group = new THREE.Group(),
    body = mesh(new THREE.CylinderGeometry(1, 1, 0.55, 64), lacquer(colour)),
    rim = mesh(new THREE.TorusGeometry(1, 0.045, 12, 64), gold()),
    top = mesh(new THREE.CircleGeometry(0.86, 64), label(item, 1));
  body.position.y = 0.28;
  rim.rotation.x = Math.PI / 2;
  rim.position.y = 0.55;
  top.rotation.x = -Math.PI / 2;
  top.position.y = 0.562;
  group.add(body, rim, top);
  group.rotation.x = 0.75;
  return new THREE.Group().add(group);
}

/** A disc of tea on its wrapper, leaning back. */
function cake(item, colour) {
  const group = new THREE.Group(),
    disc = mesh(new THREE.CylinderGeometry(1.05, 1.15, 0.3, 64), stone(colour)),
    wrapper = mesh(new THREE.CircleGeometry(0.62, 48), label(item, 1));
  wrapper.rotation.x = -Math.PI / 2;
  wrapper.position.y = 0.156;
  group.add(disc, wrapper);
  group.rotation.x = 1.05;
  return new THREE.Group().add(group);
}

function chest(item, colour) {
  const group = new THREE.Group(),
    body = mesh(new THREE.BoxGeometry(2.3, 0.7, 1.6), lacquer(colour)),
    lid = mesh(new THREE.BoxGeometry(2.36, 0.16, 1.66), lacquer(colour)),
    ribbon = mesh(new THREE.BoxGeometry(2.4, 0.9, 0.18), gold());
  body.position.y = 0.35;
  lid.position.y = 0.77;
  ribbon.position.set(0, 0.43, -0.45);
  group.add(body, lid, ribbon, lying(item, 1.9, 0.85, 0.856).translateY(-0.28));
  group.rotation.x = 0.5;
  return new THREE.Group().add(group);
}

export const BOXES = { cigars, tin, cake, chest };
