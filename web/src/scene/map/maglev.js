// The train between our colonies: a faceted hull with a low, wide nose, floating on one slim beam.
import * as THREE from 'three';

const WHITE = '#e8e6e1',
  GRAPHITE = '#2a2d31';

const HULL = new THREE.MeshStandardMaterial({ color: WHITE, metalness: 0.25, roughness: 0.32, side: 2 }),
  BELLY = new THREE.MeshStandardMaterial({ color: GRAPHITE, metalness: 0.5, roughness: 0.5, side: 2 }),
  GLASS = new THREE.MeshStandardMaterial({ color: '#07090c', metalness: 0.85, roughness: 0.12, side: 2 }),
  ACCENT = new THREE.MeshStandardMaterial({ color: '#d8602a', metalness: 0.3, roughness: 0.4, side: 2 });
/** Bright enough to glow, and lit the same day and night. */
export const LIGHT = new THREE.MeshBasicMaterial({ color: new THREE.Color(0.75, 1.9, 2.5), side: 2 });
const LAMP = new THREE.MeshBasicMaterial({ color: new THREE.Color(3, 2.9, 2.6), side: 2 });

/** One side of the hull, from the skirt that reaches round the beam up to the middle of the roof: [x, y]. */
const OUTLINE = [
  [1.45, -1.05],
  [1.95, -0.85],
  [2.22, 0.05],
  [2.25, 0.2],
  [2.35, 0.75],
  [2.08, 1.95],
  [1.3, 2.75],
  [0, 2.95],
];
/** What each band between two of those points is made of. */
const BANDS = [BELLY, BELLY, LIGHT, HULL, GLASS, HULL, HULL];
const SIDE_GLASS = 4,
  ROOF = 6;

/** A carriage is drawn this many times too big, and made smaller at the end: next to a house it is a small tram. */
const SCALE = 0.5,
  DRAWN_LENGTH = 13;
/** In metres. */
export const CAR_LENGTH = DRAWN_LENGTH * SCALE;
const NOSE_LENGTH = 7.5,
  NOSE_STEPS = 14,
  CANOPY = [0.12, 0.66], // the part of the nose with glass over the top
  SIDE_WINDOW_ENDS = 0.42;

/** The outline this far into the nose, 0 to 1: it comes down to a low, broad edge. */
function outlineAt(t) {
  const drop = 1 - 0.93 * t ** 1.75,
    narrow = 1 - 0.36 * t ** 2.4;
  return OUTLINE.map(([x, y]) => [x * narrow, y > 0 ? y * drop : y * (1 - 0.45 * t ** 2)]);
}

/** A smooth skin through one band of neighbouring sections: creased where bands meet, never along them. */
function skin(sections, band, side) {
  const positions = [],
    index = [];
  sections.forEach(({ z, points }, i) => {
    for (const [x, y] of [points[band], points[band + 1]]) positions.push(x * side, y, z);
    if (!i) return;
    const here = i * 2;
    index.push(here - 2, here - 1, here, here - 1, here + 1, here);
  });
  const geometry = new THREE.BufferGeometry();
  geometry.setAttribute('position', new THREE.Float32BufferAttribute(positions, 3));
  geometry.setIndex(side > 0 ? index : index.reverse());
  geometry.computeVertexNormals();
  return geometry;
}

function materialAt(band, t) {
  if (band === SIDE_GLASS && t > SIDE_WINDOW_ENDS) return HULL;
  if (band >= ROOF - 1 && t > CANOPY[0] && t <= CANOPY[1]) return GLASS;
  return BANDS[band];
}

/** Every band of a stretch of hull, split wherever its material changes. */
function addHull(car, sections) {
  for (let band = 0; band < BANDS.length; band++) {
    let from = 0;
    for (let i = 1; i < sections.length; i++) {
      const material = materialAt(band, sections[i].t),
        isLast = i === sections.length - 1;
      if (!isLast && materialAt(band, sections[i + 1].t) === material) continue;
      for (const side of [-1, 1]) {
        const mesh = new THREE.Mesh(skin(sections.slice(from, i + 1), band, side), material);
        mesh.castShadow = material !== LIGHT;
        car.add(mesh);
      }
      from = i;
    }
  }
}

function box(material, [width, height, length], [x, y, z]) {
  const mesh = new THREE.Mesh(new THREE.BoxGeometry(width, height, length), material);
  mesh.position.set(x, y, z);
  return mesh;
}

/** One carriage, its middle at 0. `hasNose` puts the driver's end on the front of it, at +z. */
function makeCar(hasNose) {
  const car = new THREE.Group(),
    half = DRAWN_LENGTH / 2,
    straight = hasNose ? half - NOSE_LENGTH : half - 0.3,
    sections = [
      { z: -half + 0.3, t: 0, points: OUTLINE },
      { z: straight, t: 0, points: OUTLINE },
    ];
  if (hasNose)
    for (let i = 1; i <= NOSE_STEPS; i++) {
      const t = i / NOSE_STEPS;
      sections.push({ z: straight + t * NOSE_LENGTH, t, points: outlineAt(t) });
    }
  addHull(car, sections);
  // doors in the colour of the colony, and the dark joint to the next carriage
  for (const side of [-1, 1]) car.add(box(ACCENT, [0.05, 1.7, 1.1], [side * 2.24, 1.05, -half + 2.4]));
  car.add(box(BELLY, [3.7, 3, 0.9], [0, 0.9, -half]));
  if (hasNose) {
    car.add(box(LAMP, [2.5, 0.16, 0.14], [0, 0.02, half]));
    car.add(box(BELLY, [2.7, 0.75, 0.3], [0, -0.42, half - 0.16]));
  } else car.add(box(BELLY, [3.7, 3, 0.9], [0, 0.9, half]));
  return car;
}

/** So many carriages, back to front. The last one looks the other way: it never has to turn round. */
export function makeTrain(count) {
  const back = new THREE.Group(),
    last = makeCar(true);
  last.rotation.y = Math.PI;
  back.add(last);
  const cars = [back, ...Array.from({ length: count - 2 }, () => makeCar(false)), makeCar(true)];
  for (const car of cars) car.scale.setScalar(SCALE);
  return cars;
}
