// The body of a robot: smooth shells over dark joints, and a black glass face. Every part follows one
// bone. It lands white, turns gold as armour closes over it, and ends up black all over.
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { egg, loft } from './sculpt.js';
import { BONE } from './skeleton.js';

const JOINT = '#1c1e21',
  GLASS = '#050607',
  BLACK = '#15171a',
  RED = '#a8201a',
  /** The shells themselves, by level of armour. */
  SHELLS = ['#e9e9e6', '#d9ab4e', '#c08a2c', '#0d0e10'],
  /** How much like metal those are. */
  METALNESS = [0.1, 0.62, 0.7, 0.45],
  /** The first plates to go on: a shade darker than the shells. */
  PLATES = ['', '#8a6426', '#7a5518', '#15171a'],
  SHELL = 'shell', // these two stand for whichever of those it is
  PLATE = 'plate';

export const satin = (bone, shape, colour = SHELL) => ({ bone, shape, colour, isGlossy: false }),
  glossy = (bone, shape, colour = GLASS) => ({ bone, shape, colour, isGlossy: true });

/** The same parts on the left and the right. `make(side, sign)` lists them for one side. */
export const bothSides = (make) => [...make('L', -1), ...make('R', 1)];

const trunk = () => [
  satin(
    'hips',
    loft(
      [
        [0.87, 0.062, 0.075, 0, 0],
        [0.93, 0.085, 0.125, 0, 0],
        [0.99, 0.076, 0.112, 0, 0],
      ],
      2.4,
    ),
  ),
  satin(
    'torso',
    loft(
      [
        [0.99, 0.066, 0.092, 0, 0],
        [1.08, 0.064, 0.09, 0, 0],
        [1.2, 0.078, 0.118, 0, 0],
      ],
      2.3,
    ),
    JOINT,
  ),
  satin(
    'torso',
    loft(
      [
        [1.17, 0.082, 0.12, 0, 0],
        [1.26, 0.1, 0.15, 0.004, 0],
        [1.36, 0.112, 0.178, 0.006, 0],
        [1.44, 0.1, 0.186, 0, 0],
        [1.485, 0.07, 0.13, -0.004, 0],
      ],
      2.6,
    ),
  ),
  glossy('torso', egg([0.03, 0.026, 0.045], [0.092, 1.4, 0])),
  satin(
    'torso',
    loft(
      [
        [1.22, 0.04, 0.08, -0.085, 0],
        [1.34, 0.05, 0.11, -0.09, 0],
        [1.43, 0.036, 0.09, -0.08, 0],
      ],
      2.8,
    ),
    JOINT,
  ),
  satin(
    'torso',
    loft([
      [1.48, 0.044, 0.046, 0, 0],
      [1.58, 0.036, 0.036, 0.006, 0],
    ]),
    JOINT,
  ),
];

const head = () => [
  satin(
    'head',
    loft([
      [1.585, 0.048, 0.044, 0.022, 0],
      [1.63, 0.08, 0.066, 0.02, 0],
      [1.7, 0.099, 0.08, 0.012, 0],
      [1.765, 0.09, 0.075, 0.006, 0],
      [1.805, 0.058, 0.05, 0.002, 0],
    ]),
  ),
  glossy('head', egg([0.077, 0.101, 0.071], [0.047, 1.692, 0])),
];

const FINGERS = [-0.024, -0.008, 0.008, 0.024];

const arm = (side, sign) => [
  satin(
    'arm' + side,
    loft([
      [1.21, 0.034, 0.033, -0.014, sign * 0.332],
      [1.3, 0.044, 0.042, -0.006, sign * 0.305],
      [1.39, 0.054, 0.05, 0, sign * 0.262],
      [1.45, 0.052, 0.048, 0, sign * 0.23],
    ]),
  ),
  satin('fore' + side, egg([0.037, 0.04, 0.036], [-0.02, 1.17, sign * 0.35]), JOINT),
  satin(
    'fore' + side,
    loft([
      [0.94, 0.027, 0.025, -0.012, sign * 0.374],
      [1.03, 0.038, 0.035, -0.016, sign * 0.37],
      [1.12, 0.043, 0.039, -0.02, sign * 0.36],
    ]),
  ),
  satin(
    'fore' + side,
    loft([
      [0.835, 0.03, 0.014, -0.004, sign * 0.378],
      [0.88, 0.034, 0.017, -0.006, sign * 0.376],
      [0.925, 0.021, 0.019, -0.01, sign * 0.375],
    ]),
    JOINT,
  ),
  ...FINGERS.map((x) =>
    satin(
      'fore' + side,
      loft([
        [0.758, 0.006, 0.006, x + 0.006, sign * 0.37],
        [0.83, 0.008, 0.008, x, sign * 0.378],
      ]),
      JOINT,
    ),
  ),
  satin(
    'fore' + side,
    loft([
      [0.815, 0.007, 0.007, 0.046, sign * 0.362],
      [0.87, 0.009, 0.009, 0.026, sign * 0.37],
    ]),
    JOINT,
  ),
];

const leg = (side, sign) => [
  satin('thigh' + side, egg([0.062, 0.066, 0.052], [0, 0.915, sign * 0.112]), JOINT),
  satin(
    'thigh' + side,
    loft([
      [0.58, 0.046, 0.043, 0.028, sign * 0.138],
      [0.7, 0.06, 0.055, 0.02, sign * 0.132],
      [0.83, 0.073, 0.064, 0.008, sign * 0.12],
      [0.885, 0.066, 0.054, 0.002, sign * 0.114],
    ]),
  ),
  satin('shin' + side, egg([0.044, 0.05, 0.041], [0.028, 0.522, sign * 0.14]), JOINT),
  satin('shin' + side, egg([0.022, 0.044, 0.032], [0.066, 0.522, sign * 0.14])),
  satin(
    'shin' + side,
    loft([
      [0.18, 0.029, 0.028, 0.004, sign * 0.158],
      [0.3, 0.042, 0.038, 0.002, sign * 0.152],
      [0.41, 0.054, 0.045, 0.01, sign * 0.146],
      [0.47, 0.045, 0.04, 0.02, sign * 0.142],
    ]),
  ),
  satin('foot' + side, egg([0.034, 0.042, 0.033], [0, 0.135, sign * 0.16]), JOINT),
  satin(
    'foot' + side,
    loft(
      [
        [0.03, 0.122, 0.046, 0.045, sign * 0.162],
        [0.055, 0.115, 0.046, 0.042, sign * 0.162],
        [0.085, 0.062, 0.036, 0.012, sign * 0.161],
      ],
      2.6,
    ),
    JOINT,
  ),
];

const frame = () => [...trunk(), ...head(), ...bothSides(arm), ...bothSides(leg)];

/** What each level of armour closes over, on top of the levels before it. */
const ARMOUR = [
  () => [
    satin(
      'torso',
      loft(
        [
          [1.25, 0.06, 0.115, 0.055, 0],
          [1.35, 0.075, 0.155, 0.058, 0],
          [1.44, 0.056, 0.14, 0.05, 0],
        ],
        2.8,
      ),
      PLATE,
    ),
    ...bothSides((side, sign) => [
      satin(
        'arm' + side,
        loft([
          [1.385, 0.06, 0.056, 0, sign * 0.27],
          [1.45, 0.06, 0.055, 0, sign * 0.24],
          [1.475, 0.05, 0.05, 0, sign * 0.222],
        ]),
        PLATE,
      ),
      satin(
        'shin' + side,
        loft(
          [
            [0.21, 0.03, 0.036, 0.024, sign * 0.157],
            [0.33, 0.042, 0.046, 0.03, sign * 0.151],
            [0.44, 0.04, 0.046, 0.04, sign * 0.145],
          ],
          2.5,
        ),
        PLATE,
      ),
    ]),
  ],
  () => [
    satin(
      'torso',
      loft(
        [
          [1.2, 0.05, 0.105, -0.12, 0],
          [1.33, 0.066, 0.14, -0.13, 0],
          [1.45, 0.045, 0.11, -0.115, 0],
        ],
        3,
      ),
      BLACK,
    ),
    satin(
      'head',
      loft([
        [1.745, 0.1, 0.087, -0.004, 0],
        [1.79, 0.082, 0.072, -0.008, 0],
      ]),
      BLACK,
    ),
    ...bothSides((side, sign) => [
      satin(
        'thigh' + side,
        loft(
          [
            [0.64, 0.045, 0.054, 0.045, sign * 0.14],
            [0.75, 0.056, 0.066, 0.042, sign * 0.135],
            [0.85, 0.05, 0.062, 0.03, sign * 0.128],
          ],
          2.5,
        ),
        BLACK,
      ),
      satin(
        'fore' + side,
        loft(
          [
            [0.97, 0.034, 0.028, -0.014, sign * 0.392],
            [1.05, 0.047, 0.038, -0.016, sign * 0.388],
            [1.13, 0.05, 0.036, -0.02, sign * 0.378],
          ],
          2.5,
        ),
        BLACK,
      ),
      satin('hips', egg([0.06, 0.09, 0.024], [0, 0.9, sign * 0.166]), BLACK),
    ]),
  ],
  () => [
    satin(
      'torso',
      loft(
        [
          [1.465, 0.09, 0.105, -0.012, 0],
          [1.515, 0.082, 0.088, -0.02, 0],
        ],
        2.4,
      ),
      BLACK,
    ),
    glossy(
      'torso',
      loft(
        [
          [1.33, 0.02, 0.05, 0.123, 0],
          [1.4, 0.02, 0.075, 0.118, 0],
        ],
        2.6,
      ),
      RED,
    ),
    satin(
      'head',
      loft(
        [
          [1.595, 0.066, 0.056, 0.045, 0],
          [1.628, 0.08, 0.071, 0.044, 0],
        ],
        2.4,
      ),
      BLACK,
    ),
    satin('head', egg([0.075, 0.03, 0.008], [-0.012, 1.825, 0]), RED),
    ...bothSides((side, sign) => [
      satin(
        'arm' + side,
        loft(
          [
            [1.4, 0.07, 0.05, 0, sign * 0.288],
            [1.455, 0.082, 0.066, 0, sign * 0.262],
            [1.485, 0.07, 0.06, 0, sign * 0.235],
          ],
          2.5,
        ),
        BLACK,
      ),
      glossy('arm' + side, egg([0.05, 0.012, 0.012], [0, 1.425, sign * 0.337]), RED),
      satin('shin' + side, egg([0.036, 0.07, 0.05], [0.074, 0.53, sign * 0.142]), BLACK),
    ]),
  ],
];

const block = (size, at) => new THREE.BoxGeometry(...size).translate(...at).toNonIndexed();
const cannonBlock = (size, at, colour) => satin('foreR', indexed(block(size, at)), colour);

/** Boxes have to be counted the way the smooth shapes are, or the two cannot be joined. */
function indexed(shape) {
  return shape.setIndex([...Array(shape.attributes.position.count).keys()]);
}

/** Two square barrels in an armoured housing over the right forearm, pointing the way it does. */
const cannon = () => [
  cannonBlock([0.12, 0.24, 0.11], [0.02, 1.02, 0.385], BLACK),
  cannonBlock([0.05, 0.16, 0.13], [0.03, 1.04, 0.385], '#24272b'),
  cannonBlock([0.03, 0.24, 0.026], [0.035, 0.82, 0.358], JOINT),
  cannonBlock([0.03, 0.24, 0.026], [0.035, 0.82, 0.412], JOINT),
  cannonBlock([0.05, 0.04, 0.1], [0.035, 0.75, 0.385], '#24272b'),
  cannonBlock([0.124, 0.012, 0.114], [0.02, 0.94, 0.385], RED),
];

/** Two rounded tanks on the back, with a nozzle under each. */
const jetpack = () => [
  satin('torso', egg([0.05, 0.13, 0.085], [-0.17, 1.33, 0]), '#24272b'),
  ...bothSides((side, sign) => [
    satin(
      'torso',
      loft(
        [
          [1.13, 0.034, 0.034, -0.2, sign * 0.1],
          [1.17, 0.056, 0.056, -0.2, sign * 0.1],
          [1.42, 0.058, 0.058, -0.2, sign * 0.1],
          [1.49, 0.03, 0.03, -0.2, sign * 0.1],
        ],
        2,
      ),
      '#c9ccd0',
    ),
    satin(
      'torso',
      loft(
        [
          [1.05, 0.046, 0.046, -0.2, sign * 0.1],
          [1.13, 0.024, 0.024, -0.2, sign * 0.1],
        ],
        2,
      ),
      JOINT,
    ),
  ]),
];

/** One part, ready to be joined to the others: every point has its colour and follows a single bone. */
function tiePart({ bone, shape }, colour) {
  const { count } = shape.attributes.position,
    { r, g, b } = new THREE.Color(colour),
    colours = new Float32Array(count * 3),
    bones = new Uint8Array(count * 4),
    weights = new Float32Array(count * 4);
  for (let i = 0; i < count; i++) {
    colours.set([r, g, b], i * 3);
    bones[i * 4] = BONE[bone];
    weights[i * 4] = 1;
  }
  shape.deleteAttribute('uv');
  shape.setAttribute('color', new THREE.BufferAttribute(colours, 3));
  shape.setAttribute('skinIndex', new THREE.BufferAttribute(bones, 4));
  shape.setAttribute('skinWeight', new THREE.BufferAttribute(weights, 4));
  return shape;
}

function build(armour, hasCannon, hasJetpack) {
  const parts = [...frame(), ...ARMOUR.slice(0, armour).flatMap((plates) => plates())];
  if (hasCannon) parts.push(...cannon());
  if (hasJetpack) parts.push(...jetpack());
  const paints = { [SHELL]: SHELLS[armour], [PLATE]: PLATES[armour] };
  return joined(parts, ({ colour }) => paints[colour] ?? colour);
}

/** `paint(part)` says what colour each part is. Two groups, one for each of the materials. */
function joined(parts, paint) {
  const join = (wanted) => mergeGeometries(parts.filter(wanted).map((part) => tiePart(part, paint(part))));
  return mergeGeometries([join((part) => !part.isGlossy), join((part) => part.isGlossy)], true);
}

/** A bare frame with shells from anywhere, and whatever else was bolted on. `shellColour(bone)` paints the shells. */
export const patchedGeometry = (shellColour, extras, unit) =>
  joined([...frame(), ...extras], ({ bone, colour }) =>
    colour === SHELL ? shellColour(bone) : colour,
  ).scale(1 / unit, 1 / unit, 1 / unit);

const built = new Map();

/** The whole robot as one shape. `unit` is how many model units there are to one of the mesh. */
export function bodyGeometry({ armour, hasCannon, hasJetpack }, unit) {
  const key = `${armour}|${hasCannon}|${hasJetpack}`;
  if (!built.has(key))
    built.set(key, build(armour, hasCannon, hasJetpack).scale(1 / unit, 1 / unit, 1 / unit));
  return built.get(key);
}

export const glass = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.08, metalness: 0.35 }),
  shells = METALNESS.map(
    (metalness) => new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.34, metalness }),
  );

/** In the order of the groups: the shells, and the parts that shine. */
export const bodyMaterials = (armour) => [shells[armour], glass];
