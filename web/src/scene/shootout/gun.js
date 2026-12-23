// The gun in your hands. It gets longer, darker and better fitted out with every tier. Barrel along x, y is up.
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

const ROUNDED = {
  bevelEnabled: true,
  bevelThickness: 0.0035,
  bevelSize: 0.0035,
  bevelSegments: 4,
  curveSegments: 8,
};
/** What glows, by tier. */
const GLOW = [
  [2.4, 1.1, 0.3],
  [2.6, 1.3, 0.35],
  [0.5, 2.2, 2.6],
  [3.4, 0.5, 0.3],
];

/** One mesh for each material instead of a hundred small ones: a phone draws that many times faster. */
export function fuse(parts) {
  const byMaterial = new Map();
  for (const part of parts) {
    part.updateMatrix();
    const shape = (part.geometry.index ? part.geometry.toNonIndexed() : part.geometry.clone()).applyMatrix4(
      part.matrix,
    );
    byMaterial.set(part.material, [...(byMaterial.get(part.material) || []), shape]);
  }
  return [...byMaterial].map(([material, shapes]) => new THREE.Mesh(mergeGeometries(shapes), material));
}

/** Side views, as [along, up]. */
const UPPER = [
    [-0.148, 0.004],
    [-0.148, 0.026],
    [-0.136, 0.034],
    [0.104, 0.034],
    [0.112, 0.026],
    [0.112, 0.002],
  ],
  LOWER = [
    [-0.14, 0.002],
    [0.09, 0.002],
    [0.09, -0.024],
    [0.076, -0.034],
    [0.01, -0.034],
    [0.004, -0.026],
    [-0.052, -0.022],
    [-0.11, -0.022],
    [-0.14, -0.01],
  ],
  SHROUD = [
    [0.114, 0.026],
    [0.282, 0.024],
    [0.292, 0.014],
    [0.292, -0.012],
    [0.28, -0.024],
    [0.13, -0.027],
    [0.114, -0.02],
  ],
  STOCK = [
    [-0.3, 0.024],
    [-0.21, 0.02],
    [-0.21, -0.004],
    [-0.25, -0.018],
    [-0.272, -0.066],
    [-0.3, -0.07],
  ],
  GRIP = [
    [-0.106, -0.022],
    [-0.056, -0.024],
    [-0.064, -0.05],
    [-0.084, -0.108],
    [-0.126, -0.1],
    [-0.112, -0.052],
  ],
  MAGAZINE = [
    [0.016, 0],
    [0.068, 0],
    [0.074, -0.05],
    [0.092, -0.098],
    [0.042, -0.108],
    [0.022, -0.05],
  ];

function plate(corners, thickness, material) {
  const outline = new THREE.Shape(corners.map(([along, up]) => new THREE.Vector2(along, up))),
    depth = thickness - ROUNDED.bevelThickness * 2,
    shape = new THREE.ExtrudeGeometry(outline, { ...ROUNDED, depth });
  return new THREE.Mesh(shape.translate(0, 0, -depth / 2), material);
}

function tube(radius, length, [along, up, aside = 0], material, end = radius) {
  const mesh = new THREE.Mesh(new THREE.CylinderGeometry(end, radius, length, 28), material);
  mesh.rotation.z = -Math.PI / 2;
  mesh.position.set(along, up, aside);
  return mesh;
}

/** A small block with soft edges. */
function lug([length, tall, wide], [along, up, aside], material, slant = 0) {
  const [half, high] = [length / 2, tall / 2],
    edge = Math.min(0.0012, tall / 4, length / 4),
    outline = new THREE.Shape([
      new THREE.Vector2(-half + edge, -high + edge),
      new THREE.Vector2(half - edge, -high + edge),
      new THREE.Vector2(half - edge, high - edge),
      new THREE.Vector2(-half + edge, high - edge),
    ]),
    depth = Math.max(0.0004, wide - edge * 2),
    shape = new THREE.ExtrudeGeometry(outline, {
      depth,
      bevelThickness: edge,
      bevelSize: edge,
      bevelSegments: 2,
    }),
    mesh = new THREE.Mesh(shape.translate(0, 0, -depth / 2), material);
  mesh.position.set(along, up, aside);
  mesh.rotation.z = slant;
  return mesh;
}

function screw(along, up, side, material) {
  const mesh = new THREE.Mesh(new THREE.CylinderGeometry(0.0034, 0.0034, 0.002, 14), material);
  mesh.rotation.x = Math.PI / 2;
  mesh.position.set(along, up, side);
  return mesh;
}

/** How many shots are left, on a little screen at the back that faces whoever holds it. */
function buildCounter(tier) {
  const canvas = document.createElement('canvas');
  canvas.width = 128;
  canvas.height = 64;
  const texture = new THREE.CanvasTexture(canvas),
    [r, g, b] = GLOW[tier].map((value) => Math.min(255, value * 110)),
    screen = new THREE.Mesh(
      new THREE.PlaneGeometry(0.03, 0.015),
      new THREE.MeshBasicMaterial({ map: texture, color: new THREE.Color(1.7, 1.7, 1.7) }),
    );
  screen.rotation.set(0, -Math.PI / 2, 0);
  screen.show = (text) => {
    if (screen.text === text) return;
    screen.text = text;
    const context = canvas.getContext('2d');
    context.fillStyle = '#07090b';
    context.fillRect(0, 0, 128, 64);
    context.font = '700 56px system-ui';
    context.textAlign = 'center';
    context.fillStyle = `rgb(${r},${g},${b})`;
    context.fillText(text, 64, 52);
    texture.needsUpdate = true;
  };
  return screen;
}

/** Two posts to begin with. Better guns have a window with a dot of light in it. */
function buildSight(tier, { dark, glow }) {
  if (tier < 2)
    return [
      lug([0.012, 0.02, 0.005], [-0.1, 0.057, -0.009], dark),
      lug([0.012, 0.02, 0.005], [-0.1, 0.057, 0.009], dark),
      lug([0.02, 0.008, 0.026], [-0.1, 0.048, 0], dark),
      lug([0.01, 0.024, 0.004], [0.262, 0.04, 0], dark),
    ];
  const glass = new THREE.MeshStandardMaterial({
      color: '#7fb6c4',
      transparent: true,
      opacity: 0.16,
      roughness: 0.05,
      metalness: 0.2,
    }),
    lens = new THREE.Mesh(new THREE.PlaneGeometry(0.03, 0.03), glass);
  lens.rotation.y = -Math.PI / 2;
  lens.position.set(-0.012, 0.076, 0);
  return [
    lug([0.062, 0.014, 0.034], [-0.02, 0.052, 0], dark),
    lug([0.03, 0.036, 0.0035], [-0.014, 0.077, -0.0175], dark),
    lug([0.03, 0.036, 0.0035], [-0.014, 0.077, 0.0175], dark),
    lug([0.034, 0.0035, 0.0385], [-0.014, 0.0955, 0], dark),
    lug([0.0016, 0.0024, 0.0024], [-0.0135, 0.077, 0], glow),
    lens,
  ];
}

function buildBarrel(tier, { metal, darkest }) {
  const long = 0.02 * tier,
    parts = [
      tube(0.0082, 0.12 + long, [0.33 + long / 2, 0.006], darkest),
      tube(0.0118, 0.012, [0.302, 0.006], metal),
      tube(0.0132, 0.044, [0.402 + long, 0.006], darkest, 0.012),
      tube(0.0142, 0.006, [0.382 + long, 0.006], darkest),
      tube(0.0062, 0.003, [0.4246 + long, 0.006], new THREE.MeshBasicMaterial({ color: '#050505' })),
    ];
  for (let i = 0; i < 3; i++)
    parts.push(lug([0.005, 0.0285, 0.0285], [0.394 + long + i * 0.0105, 0.006, 0], darkest));
  return parts;
}

/** Rails, vents, screws, the bolt, the trigger and its guard. */
function buildDetails(tier, { metal, dark, darkest, glow }) {
  const parts = [],
    guard = new THREE.Mesh(new THREE.TorusGeometry(0.019, 0.0024, 8, 20, Math.PI), darkest);
  guard.rotation.z = Math.PI;
  guard.position.set(-0.03, -0.026, 0);
  parts.push(guard, lug([0.004, 0.018, 0.006], [-0.034, -0.032, 0], metal, 0.25));
  parts.push(
    lug([0.232, 0.005, 0.021], [-0.02, 0.0385, 0], dark),
    lug([0.16, 0.005, 0.02], [0.2, 0.0295, 0], dark),
  );
  for (let i = 0; i < 17; i++)
    parts.push(lug([0.0068, 0.0048, 0.023], [-0.128 + i * 0.0132, 0.0425, 0], darkest));
  for (let i = 0; i < 11; i++)
    parts.push(lug([0.0068, 0.0046, 0.0215], [0.128 + i * 0.0142, 0.0335, 0], darkest));
  for (const side of [-1, 1]) {
    for (let i = 0; i < 7; i++)
      parts.push(lug([0.0125, 0.0052, 0.0016], [0.14 + i * 0.0195, 0.011, side * 0.0192], darkest));
    for (let i = 0; i < 7; i++)
      parts.push(lug([0.0125, 0.0052, 0.0016], [0.14 + i * 0.0195, -0.004, side * 0.0192], darkest));
    parts.push(
      screw(-0.126, 0.012, side * 0.0195, metal),
      screw(0.074, -0.014, side * 0.0195, metal),
      screw(-0.064, -0.01, side * 0.0195, metal),
    );
    parts.push(lug([0.05, 0.0024, 0.0014], [-0.052, 0.0275, side * 0.0196], glow));
    parts.push(
      lug([0.048, 0.013, 0.0018], [0.034, 0.018, side * 0.0193], darkest),
      lug([0.04, 0.0065, 0.0024], [0.036, 0.019, side * 0.0193], metal),
    );
  }
  parts.push(
    tube(0.0095, 0.09, [-0.18, 0.01], darkest),
    lug([0.012, 0.007, 0.034], [-0.146, 0.03, 0], darkest),
  );
  if (tier > 2)
    parts.push(
      tube(0.0065, 0.13, [0.215, -0.034, 0], metal),
      lug([0.05, 0.016, 0.02], [0.262, -0.034, 0], dark),
    );
  return parts;
}

/** The magazine is on its own, so it can be pulled out. */
function buildMagazine({ dark, darkest, glow }) {
  const magazine = new THREE.Group(),
    parts = [];
  parts.push(plate(MAGAZINE, 0.026, dark), lug([0.058, 0.008, 0.031], [0.069, -0.106, 0], darkest, -0.2));
  for (const side of [-1, 1]) {
    for (let i = 0; i < 4; i++)
      parts.push(
        lug([0.034, 0.0028, 0.0014], [0.05 + i * 0.005, -0.052 - i * 0.012, side * 0.0133], darkest, -0.12),
      );
    parts.push(lug([0.0028, 0.034, 0.0014], [0.034, -0.03, side * 0.0133], glow, 0.08));
  }
  magazine.add(...fuse(parts));
  magazine.position.y = -0.026;
  return magazine;
}

export function buildGun(tier, { metal }) {
  const gun = new THREE.Group(),
    looks = {
      metal: metal('#8a9097', 0.42),
      body: metal(['#5b6066', '#4d5358', '#3a4046', '#24272b'][tier], 0.55, 0.75),
      dark: metal('#2b2e32', 0.62, 0.55),
      darkest: metal('#141618', 0.55, 0.6),
      glow: new THREE.MeshBasicMaterial({ color: new THREE.Color(...GLOW[tier]) }),
    };
  const parts = [
    plate(UPPER, 0.036, looks.body),
    plate(LOWER, 0.034, looks.dark),
    plate(SHROUD, 0.036, looks.dark),
    plate(STOCK, 0.028, looks.dark),
    plate(GRIP, 0.027, looks.darkest),
    ...buildBarrel(tier, looks),
    ...buildDetails(tier, looks),
    ...buildSight(tier, looks),
  ];
  gun.add(...fuse(parts));
  gun.magazine = buildMagazine(looks);
  gun.counter = buildCounter(tier);
  gun.counter.position.set(-0.1535, 0.018, 0);
  gun.muzzle = new THREE.Object3D();
  gun.muzzle.position.set(0.43 + 0.02 * tier, 0.006, 0);
  gun.add(gun.magazine, gun.counter, gun.muzzle);
  return gun;
}
