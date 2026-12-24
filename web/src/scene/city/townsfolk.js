// People of the city, in their everyday clothes: jackets, boots, and something against the dust.
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { Figure } from '../crew/figure.js';
import { egg, loft } from '../crew/sculpt.js';
import { BONE } from '../crew/skeleton.js';
import { smoothstep } from '../maths.js';
import { rng } from '../noise.js';

const COATS = [
    '#7d4630',
    '#4c5a62',
    '#6b6a48',
    '#a98f6a',
    '#5c2f33',
    '#2f4a4d',
    '#b9b2a2',
    '#8a5a2c',
    '#3c3f55',
  ],
  TROUSERS = ['#2b2a2c', '#3d352e', '#4a4640', '#26303a'],
  SKINS = ['#f0c6a2', '#d9a077', '#b67a51', '#8a5636', '#5f3a25'],
  HAIRS = ['#1b1512', '#3a2417', '#6e4a2a', '#9a8f86', '#7a2f1c'],
  TRIMS = ['#4fd0ff', '#ffb04f', '#ff6a4a', '#8dffb0'],
  LEATHER = '#2a1f19',
  RUBBER = '#1d1e20',
  LENS = '#120d08';

// --------------------------------------------------- which bones move what ---
const only = (bone) => () => [[bone, 1]];
const mix = (upper, lower, share) => [
  [upper, 1 - share],
  [lower, share],
];
const sleeveOf = (side) => (y) => mix('arm' + side, 'fore' + side, smoothstep(1.25, 1.09, y));
const trouserOf = (side) => (y) => {
  if (y > 0.8) return mix('thigh' + side, 'hips', smoothstep(0.86, 0.97, y));
  return mix('thigh' + side, 'shin' + side, smoothstep(0.62, 0.43, y));
};
const trunk = (y) => mix('torso', 'hips', smoothstep(1.06, 0.93, y));

const cloth = (shape, colour, bones) => ({ shape, colour, bones, look: 0 }),
  shiny = (shape, colour, bones) => ({ shape, colour, bones, look: 1 }),
  lit = (shape, colour, bones) => ({ shape, colour, bones, look: 2 });
const both = (make) => [...make('L', -1), ...make('R', 1)];

// ----------------------------------------------------------- the clothes ---
const jacket = (coat, trim) => [
  cloth(
    loft(
      [
        [0.83, 0.115, 0.168, 0, 0],
        [0.92, 0.116, 0.165, 0, 0],
        [1.08, 0.1, 0.148, 0, 0],
        [1.24, 0.12, 0.172, 0.002, 0],
        [1.37, 0.124, 0.192, 0, 0],
        [1.455, 0.096, 0.165, -0.006, 0],
        [1.5, 0.066, 0.092, -0.008, 0],
      ],
      2.35,
    ),
    coat,
    trunk,
  ),
  cloth(
    loft([
      [1.46, 0.078, 0.092, 0, 0],
      [1.52, 0.074, 0.08, 0.004, 0],
      [1.565, 0.078, 0.08, 0.008, 0],
    ]),
    LEATHER,
    only('torso'),
  ),
  cloth(
    loft([
      [0.955, 0.12, 0.17, 0, 0],
      [0.99, 0.116, 0.165, 0, 0],
    ]),
    LEATHER,
    trunk,
  ),
  lit(
    new THREE.BoxGeometry(0.008, 0.2, 0.01).translate(0.123, 1.3, 0.075).toNonIndexed(),
    trim,
    only('torso'),
  ),
];

const arms = (coat, glove) =>
  both((side, sign) => [
    cloth(
      loft([
        [0.9, 0.04, 0.038, -0.006, sign * 0.284],
        [1.02, 0.047, 0.044, -0.014, sign * 0.282],
        [1.14, 0.052, 0.05, -0.02, sign * 0.276],
        [1.28, 0.058, 0.056, -0.008, sign * 0.256],
        [1.4, 0.068, 0.064, 0, sign * 0.229],
        [1.455, 0.058, 0.056, 0, sign * 0.21],
      ]),
      coat,
      sleeveOf(side),
    ),
    cloth(
      loft([
        [0.765, 0.034, 0.014, 0.008, sign * 0.282],
        [0.83, 0.042, 0.018, 0, sign * 0.285],
        [0.9, 0.03, 0.026, -0.006, sign * 0.285],
      ]),
      glove,
      only('fore' + side),
    ),
    cloth(egg([0.012, 0.034, 0.012], [0.046, 0.84, sign * 0.28]), glove, only('fore' + side)),
  ]);

const legs = (colour) =>
  both((side, sign) => [
    cloth(
      loft([
        [0.24, 0.048, 0.046, 0.002, sign * 0.156],
        [0.38, 0.058, 0.052, 0.006, sign * 0.149],
        [0.52, 0.058, 0.054, 0.022, sign * 0.14],
        [0.7, 0.074, 0.068, 0.014, sign * 0.128],
        [0.86, 0.088, 0.078, 0.004, sign * 0.1],
        [0.94, 0.082, 0.07, 0, sign * 0.084],
      ]),
      colour,
      trouserOf(side),
    ),
    cloth(
      loft([
        [0.12, 0.052, 0.046, 0, sign * 0.16],
        [0.26, 0.058, 0.054, 0, sign * 0.156],
        [0.33, 0.062, 0.058, 0, sign * 0.152],
      ]),
      LEATHER,
      only('shin' + side),
    ),
    cloth(
      loft(
        [
          [0.022, 0.128, 0.05, 0.045, sign * 0.162],
          [0.06, 0.12, 0.05, 0.042, sign * 0.162],
          [0.1, 0.07, 0.046, 0.012, sign * 0.161],
          [0.14, 0.052, 0.046, 0, sign * 0.16],
        ],
        2.5,
      ),
      LEATHER,
      only('foot' + side),
    ),
  ]);

const head = (skin) => [
  cloth(
    loft([
      [1.5, 0.042, 0.044, 0.002, 0],
      [1.6, 0.042, 0.042, 0.012, 0],
    ]),
    skin,
    only('head'),
  ),
  cloth(
    loft([
      [1.59, 0.034, 0.03, 0.05, 0],
      [1.625, 0.066, 0.05, 0.03, 0],
      [1.67, 0.086, 0.064, 0.016, 0],
      [1.72, 0.094, 0.071, 0.006, 0],
      [1.77, 0.09, 0.069, 0, 0],
      [1.812, 0.058, 0.047, -0.004, 0],
    ]),
    skin,
    only('head'),
  ),
  ...both((_, sign) => [cloth(egg([0.018, 0.027, 0.009], [0.005, 1.695, sign * 0.071]), skin, only('head'))]),
];

// ------------------------------------------------- hats, hair and masks ---
const hair = (colour) => [
  cloth(
    loft([
      [1.6, 0.04, 0.05, -0.052, 0],
      [1.68, 0.068, 0.074, -0.034, 0],
      [1.75, 0.09, 0.078, -0.014, 0],
      [1.8, 0.082, 0.066, -0.006, 0],
      [1.825, 0.05, 0.042, -0.006, 0],
    ]),
    colour,
    only('head'),
  ),
];
const hat = (colour) => [
  cloth(egg([0.2, 0.012, 0.175], [0.004, 1.775, 0]), colour, only('head')),
  cloth(
    loft([
      [1.775, 0.1, 0.082, 0, 0],
      [1.84, 0.092, 0.074, 0, 0],
      [1.875, 0.07, 0.05, 0, 0],
    ]),
    colour,
    only('head'),
  ),
  cloth(
    loft([
      [1.785, 0.103, 0.085, 0, 0],
      [1.8, 0.102, 0.084, 0, 0],
    ]),
    LEATHER,
    only('head'),
  ),
];
const hood = (colour) => [
  cloth(
    loft([
      [1.49, 0.1, 0.13, -0.02, 0],
      [1.57, 0.085, 0.1, -0.036, 0],
      [1.67, 0.092, 0.094, -0.034, 0],
      [1.76, 0.108, 0.093, -0.012, 0],
      [1.82, 0.09, 0.072, -0.004, 0],
      [1.845, 0.05, 0.04, -0.01, 0],
    ]),
    colour,
    only('head'),
  ),
];
const COVERS = [hat, hair, hood, hair];

const goggles = () => [
  cloth(
    loft([
      [1.7, 0.099, 0.079, 0.004, 0],
      [1.728, 0.1, 0.08, 0.003, 0],
    ]),
    RUBBER,
    only('head'),
  ),
  ...both((_, sign) => [
    cloth(egg([0.018, 0.026, 0.03], [0.094, 1.714, sign * 0.034]), RUBBER, only('head')),
    shiny(egg([0.014, 0.019, 0.023], [0.103, 1.714, sign * 0.034]), LENS, only('head')),
  ]),
];
const mask = () => [
  cloth(
    loft([
      [1.592, 0.03, 0.032, 0.066, 0],
      [1.635, 0.044, 0.044, 0.068, 0],
      [1.675, 0.03, 0.034, 0.078, 0],
    ]),
    RUBBER,
    only('head'),
  ),
  ...both((_, sign) => [
    cloth(egg([0.022, 0.022, 0.016], [0.092, 1.62, sign * 0.044]), '#55595d', only('head')),
  ]),
];
const scarf = (colour) => [
  cloth(
    loft([
      [1.5, 0.094, 0.108, 0.004, 0],
      [1.555, 0.1, 0.1, 0.014, 0],
      [1.615, 0.09, 0.08, 0.022, 0],
      [1.655, 0.09, 0.07, 0.022, 0],
    ]),
    colour,
    only('head'),
  ),
];
const satchel = () => [
  cloth(
    new THREE.BoxGeometry(0.17, 0.15, 0.06).translate(-0.02, 0.9, 0.2).toNonIndexed(),
    '#4a3524',
    only('hips'),
  ),
];

// ------------------------------------------------------ putting it together ---
const indexed = (shape) =>
  shape.index ? shape : shape.setIndex([...Array(shape.attributes.position.count).keys()]);

function tie({ shape, colour, bones }) {
  const { position } = indexed(shape).attributes,
    { r, g, b } = new THREE.Color(colour),
    colours = [],
    index = [],
    weight = [];
  for (let i = 0; i < position.count; i++) {
    const [[first, much], [second, rest] = ['hips', 0]] = bones(position.getY(i));
    colours.push(r, g, b);
    index.push(BONE[first], BONE[second], 0, 0);
    weight.push(much, rest, 0, 0);
  }
  shape.deleteAttribute('uv');
  shape.setAttribute('color', new THREE.Float32BufferAttribute(colours, 3));
  shape.setAttribute('skinIndex', new THREE.Uint8BufferAttribute(index, 4));
  shape.setAttribute('skinWeight', new THREE.Float32BufferAttribute(weight, 4));
  return shape;
}

const materials = [
  new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.86 }),
  new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.06, metalness: 0.7 }),
  new THREE.MeshBasicMaterial({ vertexColors: true }),
];
materials[2].color.setScalar(1.9);

/** Somebody made up from a number: the same number is always the same person. */
function outfit(seed) {
  const random = rng(seed * 7919 + 13),
    any = (list) => list[Math.floor(random() * list.length)],
    coat = any(COATS),
    cover = COVERS[seed % COVERS.length],
    coverColour = { [hat.name]: LEATHER, [hair.name]: any(HAIRS), [hood.name]: coat }[cover.name];
  return [
    ...jacket(coat, any(TRIMS)),
    ...arms(coat, random() < 0.6 ? LEATHER : '#4a4640'),
    ...legs(any(TROUSERS)),
    ...head(any(SKINS)),
    ...cover(coverColour),
    ...goggles(),
    ...(random() < 0.5 ? mask() : scarf(any(COATS))),
    ...(random() < 0.4 ? satchel() : []),
  ];
}

const bodies = new Map();

function bodyFor(seed, unit) {
  if (!bodies.has(seed)) {
    const parts = outfit(seed).map((part) => ({ look: part.look, shape: tie(part) })),
      ofLook = (look) => mergeGeometries(parts.filter((p) => p.look === look).map((p) => p.shape));
    bodies.set(seed, mergeGeometries([0, 1, 2].map(ofLook), true).scale(1 / unit, 1 / unit, 1 / unit));
  }
  return bodies.get(seed);
}

const HANG = 0.06; // radians

export class Townsman extends Figure {
  constructor(seed) {
    super();
    this.setBody(bodyFor(seed, this.unit), materials);
  }

  /** Without a pressure suit the arms hang closer to the body. */
  act(name, dt, speed) {
    super.act(name, dt, speed);
    this.bones[BONE.armL].rotation.x -= HANG;
    this.bones[BONE.armR].rotation.x += HANG;
  }
}
