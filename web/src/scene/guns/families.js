// How each family of collected guns is put together. The grip and the trigger are always in the same place, so any
// hand fits any of them.
import * as THREE from 'three';
import { lug, plate, tube } from '../shootout/gun-parts.js';
import { finishOf, magazineOf, muzzleOf, sightOf, triggerOf } from './fittings.js';

const GRIP = [
    [-0.106, -0.018],
    [-0.054, -0.02],
    [-0.063, -0.05],
    [-0.084, -0.108],
    [-0.126, -0.1],
    [-0.112, -0.052],
  ],
  RECEIVER = [
    [-0.148, 0.002],
    [-0.144, 0.028],
    [-0.128, 0.034],
    [0.1, 0.034],
    [0.11, 0.024],
    [0.11, -0.022],
    [0.004, -0.024],
    [-0.05, -0.022],
    [-0.13, -0.02],
  ],
  STOCK = [
    [-0.31, 0.024],
    [-0.148, 0.02],
    [-0.144, -0.014],
    [-0.2, -0.026],
    [-0.29, -0.07],
    [-0.314, -0.066],
  ],
  FOREND = [
    [0.112, 0.02],
    [0.27, 0.018],
    [0.282, 0.008],
    [0.276, -0.018],
    [0.13, -0.028],
    [0.112, -0.022],
  ];

/** A short gun: a slide over a frame, and a magazine in the grip. */
function pistol(parts, looks, grade) {
  const muzzle = muzzleOf(parts, looks, 0.104, 0.0085);
  return {
    end: muzzle.end,
    solid: [
      plate(
        [
          [-0.112, 0.004],
          [-0.108, 0.03],
          [0.082, 0.032],
          [0.092, 0.022],
          [0.092, 0.002],
        ],
        0.027,
        looks.body,
      ),
      plate(
        [
          [-0.112, 0.001],
          [0.084, 0.001],
          [0.084, -0.015],
          [0, -0.018],
          [-0.054, -0.023],
          [-0.118, -0.016],
        ],
        0.024,
        looks.dark,
      ),
      plate(GRIP, 0.028, looks.grip),
      tube(0.0075, 0.03, [0.09, 0.006], looks.darkest),
      ...triggerOf(looks),
      ...sightOf(parts, looks, { top: 0.034, back: -0.098, front: 0.078, middle: -0.045 }),
      ...finishOf(looks, { from: -0.1, to: 0.085, up: 0.018, side: 0.0142, grade }),
      ...muzzle.parts,
    ],
    magazine: [
      lug([0.044, 0.008, 0.03], [-0.105, -0.082, 0], looks.darkest, 0.18),
      lug([0.03, 0.06, 0.018], [-0.09, -0.045, 0], looks.metal, -0.24),
    ],
  };
}

function sixShots(looks) {
  const wheel = new THREE.Mesh(
    new THREE.CylinderGeometry(0.0235, 0.0235, 0.05, 12).rotateZ(Math.PI / 2).translate(-0.006, 0.004, 0),
    looks.metal,
  );
  return [
    wheel,
    ...Array.from({ length: 6 }, (_, i) => {
      const turn = (i * Math.PI) / 3;
      return tube(
        0.0055,
        0.0525,
        [-0.006, 0.004 + Math.sin(turn) * 0.0145, Math.cos(turn) * 0.0145],
        looks.trim,
      );
    }),
  ];
}

/** Six shots in a wheel, under an open frame. */
function revolver(parts, looks, grade) {
  const muzzle = muzzleOf([], looks, 0.17, 0.0085);
  return {
    end: 0.17,
    solid: [
      plate(
        [
          [-0.104, 0.002],
          [-0.092, 0.032],
          [0.034, 0.038],
          [0.034, 0.03],
          [-0.034, 0.027],
          [-0.034, -0.02],
          [-0.1, -0.02],
        ],
        0.02,
        looks.body,
      ),
      plate(
        [
          [-0.05, -0.016],
          [0.034, -0.02],
          [0.044, -0.012],
          [0.034, -0.026],
          [-0.05, -0.027],
        ],
        0.018,
        looks.body,
      ),
      plate(
        [
          [0.024, -0.02],
          [0.024, 0.034],
          [0.158, 0.026],
          [0.158, 0.014],
          [0.06, -0.008],
        ],
        0.017,
        looks.body,
      ),
      tube(0.0092, 0.14, [0.096, 0.006], looks.dark),
      plate(
        [
          [-0.112, 0.012],
          [-0.1, 0.036],
          [-0.09, 0.034],
          [-0.094, 0.01],
        ],
        0.007,
        looks.metal,
      ),
      plate(GRIP, 0.028, looks.grip),
      ...triggerOf(looks),
      ...sightOf(parts, looks, { top: 0.034, back: -0.08, front: 0.148, middle: -0.02 }),
      ...finishOf(looks, { from: 0.036, to: 0.13, up: 0.02, side: 0.0092, grade }),
      ...muzzle.parts,
    ],
    magazine: sixShots(looks),
  };
}

const shoulderGun = (looks) => [
  plate(RECEIVER, 0.034, looks.body),
  plate(STOCK, 0.027, looks.grip),
  lug([0.007, 0.09, 0.031], [-0.313, -0.02, 0], looks.darkest),
  plate(GRIP, 0.027, looks.grip),
  ...triggerOf(looks),
];

function rifle(parts, looks, grade) {
  const muzzle = muzzleOf(parts, looks, 0.42, 0.0082),
    second = parts.includes('over')
      ? [
          tube(0.012, 0.17, [0.33, -0.022], looks.darkest),
          lug([0.014, 0.05, 0.03], [0.36, -0.008, 0], looks.metal),
        ]
      : [];
  return {
    end: muzzle.end,
    solid: [
      ...shoulderGun(looks),
      plate(FOREND, 0.034, looks.grip),
      tube(0.0082, 0.16, [0.34, 0.006], looks.darkest),
      tube(0.0055, 0.1, [0.31, 0.022], looks.metal),
      lug([0.012, 0.024, 0.016], [0.35, 0.016, 0], looks.dark),
      ...second,
      ...sightOf(parts, looks, { top: 0.034, back: -0.11, front: 0.35, middle: -0.02 }),
      ...finishOf(looks, { from: -0.12, to: 0.1, up: 0.016, side: 0.0172, grade }),
      ...muzzle.parts,
    ],
    magazine: magazineOf(parts, looks),
  };
}

/** Long and thin, with a bolt and two legs folded under it. */
function long(parts, looks, grade) {
  const muzzle = muzzleOf(parts, looks, 0.62, 0.0088),
    handle = lug([0.007, 0.008, 0.036], [-0.05, 0.014, 0.034], looks.metal);
  return {
    end: muzzle.end,
    solid: [
      ...shoulderGun(looks),
      plate(
        [
          [-0.29, 0.04],
          [-0.17, 0.038],
          [-0.17, 0.018],
          [-0.29, 0.02],
        ],
        0.02,
        looks.grip,
      ),
      plate(
        [
          [0.112, 0.014],
          [0.34, 0.01],
          [0.35, 0],
          [0.33, -0.016],
          [0.13, -0.028],
          [0.112, -0.022],
        ],
        0.032,
        looks.grip,
      ),
      tube(0.0105, 0.34, [0.45, 0.006], looks.darkest, 0.0088),
      handle,
      lug([0.014, 0.014, 0.014], [-0.054, 0.008, 0.054], looks.darkest),
      ...[-1, 1].flatMap((side) => [
        lug([0.17, 0.006, 0.006], [0.39, -0.018, side * 0.013], looks.metal, 0.03),
        lug([0.018, 0.01, 0.01], [0.474, -0.016, side * 0.013], looks.darkest),
      ]),
      ...sightOf(parts, looks, { top: 0.034, back: -0.11, front: 0.58, middle: 0 }),
      ...finishOf(looks, { from: -0.12, to: 0.1, up: 0.012, side: 0.0172, grade }),
      ...muzzle.parts,
    ],
    magazine: [
      plate(
        [
          [0.016, 0],
          [0.076, 0],
          [0.074, -0.034],
          [0.02, -0.03],
        ],
        0.024,
        looks.dark,
      ),
    ],
  };
}

/** Wide barrels, and a pump where the other hand goes. */
function scatter(parts, looks, grade) {
  const isTwin = parts.includes('twin'),
    aside = isTwin ? [-0.0135, 0.0135] : [0],
    barrels = aside.flatMap((z) => [
      tube(0.013, 0.27, [0.245, 0.01, z], looks.dark),
      tube(0.0145, 0.008, [0.378, 0.01, z], looks.metal),
      tube(0.0105, 0.002, [0.3822, 0.01, z], new THREE.MeshBasicMaterial({ color: '#050505' })),
    ]),
    under = isTwin
      ? []
      : [
          tube(0.0095, 0.2, [0.215, -0.017], looks.metal),
          lug([0.012, 0.05, 0.03], [0.322, -0.004, 0], looks.darkest),
        ];
  return {
    end: 0.384,
    solid: [
      ...shoulderGun(looks),
      ...barrels,
      ...under,
      plate(
        [
          [0.146, -0.006],
          [0.258, -0.006],
          [0.264, -0.022],
          [0.25, -0.034],
          [0.154, -0.036],
          [0.142, -0.022],
        ],
        0.036,
        looks.grip,
      ),
      ...Array.from({ length: 7 }, (_, i) =>
        lug([0.004, 0.02, 0.0405], [0.162 + i * 0.014, -0.02, 0], looks.darkest),
      ),
      ...sightOf(parts, looks, { top: 0.034, back: -0.11, front: 0.36, middle: -0.02 }),
      ...finishOf(looks, { from: -0.12, to: 0.1, up: 0.016, side: 0.0172, grade }),
    ],
    magazine: parts.includes('drum')
      ? magazineOf(parts, looks)
      : [
          plate(
            [
              [0.02, 0.004],
              [0.08, 0.004],
              [0.076, -0.008],
              [0.026, -0.008],
            ],
            0.02,
            looks.metal,
          ),
        ],
  };
}

/** Coils between two rails that never quite meet, and a cell that glows. */
function energy(parts, looks, grade) {
  const coils = Array.from({ length: 6 }, (_, i) => {
    const coil = new THREE.Mesh(
      new THREE.TorusGeometry(0.0145 - i * 0.0008, 0.0032, 8, 24),
      i % 2 ? looks.glow : looks.metal,
    );
    coil.rotation.y = Math.PI / 2;
    coil.position.set(0.292 + i * 0.017, 0.006, 0);
    return coil;
  });
  return {
    end: 0.43,
    solid: [
      ...shoulderGun(looks),
      plate(FOREND, 0.036, looks.dark),
      plate(
        [
          [0.1, 0.036],
          [0.4, 0.034],
          [0.43, 0.026],
          [0.4, 0.024],
          [0.27, 0.024],
          [0.1, 0.026],
        ],
        0.016,
        looks.body,
      ),
      plate(
        [
          [0.27, -0.012],
          [0.4, -0.012],
          [0.43, -0.014],
          [0.4, -0.023],
          [0.27, -0.022],
        ],
        0.016,
        looks.body,
      ),
      tube(0.006, 0.13, [0.335, 0.006], looks.glow),
      ...coils,
      ...[-1, 1].map((side) => lug([0.09, 0.012, 0.002], [0.2, 0, side * 0.0182], looks.glow)),
      ...sightOf(parts, looks, { top: 0.036, back: -0.11, front: 0.38, middle: -0.02 }),
      ...finishOf(looks, { from: -0.12, to: 0.1, up: 0.016, side: 0.0172, grade }),
    ],
    magazine: [
      plate(
        [
          [0.012, 0.002],
          [0.08, 0.002],
          [0.074, -0.04],
          [0.02, -0.04],
        ],
        0.03,
        looks.dark,
      ),
      lug([0.044, 0.016, 0.032], [0.046, -0.018, 0], looks.glow),
    ],
  };
}

export const FAMILY_SHAPES = {
  pistol: (parts, ...rest) => (parts.includes('wheel') ? revolver : pistol)(parts, ...rest),
  rifle,
  long,
  scatter,
  energy,
};
