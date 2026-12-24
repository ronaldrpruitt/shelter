// Where a maglev line ends: an arched glass hall over the beam, open at both ends, with a platform on either side.
import * as THREE from 'three';
import { LIGHT } from './maglev.js';

const LENGTH = 12,
  RADIUS = 3.3, // metres from the beam to the glass
  RIBS = 4,
  PLATFORM = { wide: 1.7, thick: 0.3, from: 1.45 },
  LIFT = { radius: 0.85, above: 2.4 };

const GLASS = new THREE.MeshStandardMaterial({
    color: '#a9cfe0',
    metalness: 0.4,
    roughness: 0.08,
    transparent: true,
    opacity: 0.24,
    side: THREE.DoubleSide,
    depthWrite: false,
  }),
  FRAME = new THREE.MeshStandardMaterial({ color: '#e8e6e1', metalness: 0.25, roughness: 0.35 }),
  FLOOR = new THREE.MeshStandardMaterial({ color: '#3a3e43', metalness: 0.4, roughness: 0.5 });

const hallShape = new THREE.CylinderGeometry(
    RADIUS,
    RADIUS,
    LENGTH,
    28,
    1,
    true,
    -Math.PI / 2,
    Math.PI,
  ).rotateX(-Math.PI / 2),
  ribShape = new THREE.TorusGeometry(RADIUS, 0.12, 6, 28, Math.PI),
  lampShape = new THREE.TorusGeometry(RADIUS + 0.09, 0.055, 5, 28, Math.PI),
  floorShape = new THREE.BoxGeometry(PLATFORM.wide, PLATFORM.thick, LENGTH),
  edgeShape = new THREE.BoxGeometry(0.07, 0.08, LENGTH),
  shaftShape = new THREE.CylinderGeometry(LIFT.radius, LIFT.radius, 1, 12, 1, true).translate(0, 0.5, 0),
  capShape = new THREE.CylinderGeometry(LIFT.radius * 0.9, LIFT.radius * 1.12, 0.22, 12),
  cabinShape = new THREE.CylinderGeometry(LIFT.radius * 0.8, LIFT.radius * 0.8, 0.2, 12).translate(
    0,
    -0.1,
    0,
  ),
  bandShape = new THREE.TorusGeometry(LIFT.radius * 1.03, 0.045, 5, 24).rotateX(Math.PI / 2),
  legShape = new THREE.CylinderGeometry(0.2, 0.38, 1, 6).translate(0, -0.5, 0);

/** A glass lift on the outside, down to the ground: [metres aside, metres along]. */
function addLift(add, drop) {
  const x = PLATFORM.from + PLATFORM.wide + LIFT.radius,
    z = -LENGTH / 2 + 2.4,
    height = drop + LIFT.above;
  const shaft = add(shaftShape, GLASS, x, -drop, z);
  shaft.scale.y = height;
  shaft.renderOrder = 3;
  add(capShape, FRAME, x, LIFT.above, z);
  add(capShape, FLOOR, x, -drop, z);
  add(cabinShape, FRAME, x, 0, z);
  for (const y of [0.05, 2]) add(bandShape, LIGHT, x, y, z);
}

/** Its middle on top of the beam, lying along z. `drop` is how far down the ground is. */
export function makeStation(drop) {
  const station = new THREE.Group(),
    add = (shape, material, x, y, z) => {
      const mesh = new THREE.Mesh(shape, material);
      mesh.position.set(x, y, z);
      mesh.castShadow = material === FRAME || material === FLOOR;
      station.add(mesh);
      return mesh;
    };
  add(hallShape, GLASS, 0, 0, 0).renderOrder = 3;
  for (let i = 0; i < RIBS; i++) {
    const z = (i / (RIBS - 1) - 0.5) * LENGTH;
    add(ribShape, FRAME, 0, 0, z);
    if (i === 0 || i === RIBS - 1) add(lampShape, LIGHT, 0, 0, z);
  }
  for (const side of [-1, 1]) {
    const middle = side * (PLATFORM.from + PLATFORM.wide / 2);
    add(floorShape, FLOOR, middle, -PLATFORM.thick / 2, 0);
    add(edgeShape, LIGHT, side * PLATFORM.from, 0.02, 0);
    for (const z of [-LENGTH / 3, LENGTH / 3])
      add(legShape, FRAME, middle, -PLATFORM.thick, z).scale.y = drop + 3;
  }
  addLift(add, drop);
  return station;
}

export const STATION_LENGTH = LENGTH;
