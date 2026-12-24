// What is screwed onto a collected gun: sights, muzzles, and whatever holds its shots.
import * as THREE from 'three';
import { lug, plate, screw, tube } from '../shootout/gun-parts.js';

const BLACK = new THREE.MeshBasicMaterial({ color: '#050505' });

const ironSight = ({ dark }, { top, back, front }) => [
  lug([0.01, 0.012, 0.004], [back, top + 0.006, -0.007], dark),
  lug([0.01, 0.012, 0.004], [back, top + 0.006, 0.007], dark),
  lug([0.008, 0.013, 0.003], [front, top + 0.006, 0], dark),
];

const lens = (width, at) => {
  const glass = new THREE.MeshStandardMaterial({
      color: '#7fb6c4',
      transparent: true,
      opacity: 0.18,
      roughness: 0.05,
      metalness: 0.2,
    }),
    pane = new THREE.Mesh(new THREE.PlaneGeometry(width, width), glass);
  pane.rotation.y = -Math.PI / 2;
  pane.position.set(...at);
  return pane;
};

/** A small window with a point of light in it. */
const dotSight = ({ dark, glow }, { top, middle }) => [
  lug([0.05, 0.01, 0.026], [middle, top + 0.004, 0], dark),
  lug([0.024, 0.03, 0.003], [middle, top + 0.022, -0.0145], dark),
  lug([0.024, 0.03, 0.003], [middle, top + 0.022, 0.0145], dark),
  lug([0.028, 0.003, 0.032], [middle, top + 0.038, 0], dark),
  lug([0.0016, 0.0022, 0.0022], [middle, top + 0.022, 0], glow),
  lens(0.026, [middle, top + 0.022, 0]),
];

/** A telescope in two rings, eight-sided at both ends. */
const scopeSight = ({ dark, darkest, trim }, { top, middle }) => {
  const up = top + 0.028;
  return [
    tube(0.0095, 0.15, [middle, up], darkest),
    tube(0.0125, 0.034, [middle - 0.075, up], darkest, 0.0145),
    tube(0.0165, 0.05, [middle + 0.085, up], darkest, 0.0185),
    tube(
      0.0162,
      0.001,
      [middle + 0.1106, up],
      new THREE.MeshStandardMaterial({ color: '#27435a', roughness: 0.05, metalness: 0.9 }),
    ),
    tube(0.0122, 0.001, [middle - 0.0925, up], BLACK),
    tube(0.0189, 0.003, [middle + 0.104, up], trim),
    lug([0.014, 0.02, 0.014], [middle, up + 0.012, 0], dark),
    ...[-0.04, 0.04].map((x) => lug([0.013, 0.03, 0.024], [middle + x, top + 0.016, 0], dark)),
  ];
};

export function sightOf(parts, looks, places) {
  if (parts.includes('scope')) return scopeSight(looks, places);
  return parts.includes('dot') ? dotSight(looks, places) : ironSight(looks, places);
}

/** What the barrel ends in. Square-shouldered, and always with a dark opening. */
export function muzzleOf(parts, { darkest, metal }, x, radius) {
  const bore = (at) => tube(radius * 0.6, 0.002, [at, 0.006], BLACK);
  if (parts.includes('muffler'))
    return {
      end: x + 0.1,
      parts: [
        plate(
          [
            [x - 0.004, -0.009],
            [x - 0.004, 0.021],
            [x + 0.1, 0.021],
            [x + 0.1, -0.009],
          ],
          0.028,
          darkest,
        ),
        ...[0.015, 0.035, 0.055, 0.075].map((far) =>
          lug([0.0035, 0.031, 0.0305], [x + far, 0.006, 0], metal),
        ),
        bore(x + 0.105),
      ],
    };
  if (parts.includes('brake'))
    return {
      end: x + 0.05,
      parts: [
        plate(
          [
            [x - 0.002, -0.01],
            [x - 0.002, 0.022],
            [x + 0.05, 0.026],
            [x + 0.05, -0.014],
          ],
          0.044,
          darkest,
        ),
        ...[0.012, 0.028].map((far) => lug([0.006, 0.018, 0.05], [x + far, 0.006, 0], BLACK)),
        bore(x + 0.055),
      ],
    };
  return {
    end: x,
    parts: [lug([0.014, radius * 2.7, radius * 2.7], [x - 0.007, 0.006, 0], darkest), bore(x + 0.0006)],
  };
}

const BOX = [
    [0.016, 0],
    [0.066, 0],
    [0.07, -0.05],
    [0.078, -0.088],
    [0.028, -0.092],
    [0.02, -0.05],
  ],
  CURVED = [
    [0.012, 0],
    [0.064, 0],
    [0.074, -0.045],
    [0.102, -0.1],
    [0.058, -0.122],
    [0.026, -0.058],
  ];

/** What gets pulled out to load it. Its top is where the gun takes it. */
export function magazineOf(parts, { dark, darkest, trim }) {
  if (parts.includes('drum'))
    return [
      new THREE.Mesh(
        new THREE.CylinderGeometry(0.046, 0.046, 0.04, 40).rotateX(Math.PI / 2).translate(0.045, -0.044, 0),
        dark,
      ),
      new THREE.Mesh(
        new THREE.CylinderGeometry(0.018, 0.018, 0.046, 6).rotateX(Math.PI / 2).translate(0.045, -0.044, 0),
        trim,
      ),
      lug([0.046, 0.02, 0.026], [0.043, -0.004, 0], darkest),
    ];
  if (parts.includes('curved'))
    return [plate(CURVED, 0.025, dark), lug([0.05, 0.007, 0.029], [0.082, -0.112, 0], darkest, -0.46)];
  return [plate(BOX, 0.024, dark), lug([0.055, 0.007, 0.028], [0.053, -0.091, 0], darkest, -0.08)];
}

/** The trigger with its guard, and a few screws. */
export function triggerOf({ darkest, metal }) {
  const guard = new THREE.Mesh(new THREE.TorusGeometry(0.019, 0.0024, 8, 20, Math.PI), darkest);
  guard.rotation.z = Math.PI;
  guard.position.set(-0.03, -0.024, 0);
  return [guard, lug([0.004, 0.018, 0.006], [-0.034, -0.03, 0], metal, 0.25)];
}

/** Grooves, a line of inlay and screws on both sides. Better guns have more of it. */
export function finishOf({ trim, darkest, metal }, { from, to, up, side, grade }) {
  const long = to - from;
  return [-1, 1].flatMap((hand) => [
    lug([long * 0.5, 0.0024, 0.0014], [from + long * 0.42, up, hand * side], trim),
    screw(from + 0.012, up - 0.012, hand * side, metal),
    screw(to - 0.012, up - 0.014, hand * side, metal),
    ...Array.from({ length: 5 }, (_, i) =>
      lug([0.0025, 0.014, 0.0014], [from + 0.006 + i * 0.0055, up + 0.002, hand * side], darkest),
    ),
    ...Array.from({ length: grade * 3 }, (_, i) =>
      lug(
        [0.006, 0.006, 0.0014],
        [from + long * 0.3 + i * 0.012, up - 0.011, hand * side],
        trim,
        Math.PI / 4,
      ),
    ),
  ]);
}
