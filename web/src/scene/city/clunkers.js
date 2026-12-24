// Old robots: the frame of a robot under shells from half a dozen others, one eye flickering, and a limp.
import * as THREE from 'three';
import { Figure } from '../crew/figure.js';
import { bothSides, glass, patchedGeometry, satin } from '../crew/humanoidBody.js';
import { egg, loft } from '../crew/sculpt.js';
import { BONE } from '../crew/skeleton.js';
import { photograph } from '../map/picture.js';
import { rng } from '../noise.js';

/** Paint that has seen better days. */
const SHELLS = ['#b9ad95', '#8c8f86', '#7d5a3c', '#a5643a', '#5f7476', '#9b8f4e', '#6b4a45', '#c4bdae'],
  RUST = '#6e4028',
  EYE = new THREE.Color(3.2, 1.7, 0.5),
  DIM = new THREE.Color(0.25, 0.12, 0.05);
const worn = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.72, metalness: 0.35 });

const box = (size, at) => {
  const shape = new THREE.BoxGeometry(...size).translate(...at);
  shape.deleteAttribute('uv');
  return shape;
};

/** What each kind has bolted on, by the number of its job. */
const TOOLS = [
  // sweeper: a dust tank on the back, and brushes for feet
  () => [
    satin('torso', egg([0.09, 0.15, 0.12], [-0.15, 1.3, 0]), '#8a8573'),
    ...bothSides((side, sign) => [
      satin('foot' + side, box([0.27, 0.05, 0.14], [0.05, 0.03, sign * 0.162]), '#3a352c'),
    ]),
  ],
  // hauler: broad shoulders and a carrying frame
  () => [
    satin('torso', box([0.03, 0.5, 0.36], [-0.16, 1.32, 0]), RUST),
    satin('torso', box([0.2, 0.03, 0.38], [-0.25, 1.09, 0]), RUST),
    ...bothSides((side, sign) => [
      satin('arm' + side, egg([0.085, 0.07, 0.075], [0, 1.44, sign * 0.26]), '#a5643a'),
    ]),
  ],
  // picker: a basket in front
  () => [
    satin('hips', box([0.17, 0.12, 0.26], [0.17, 0.98, 0]), '#6d6a3a'),
    satin('hips', box([0.13, 0.03, 0.22], [0.17, 1.05, 0]), '#5f9a3c'),
  ],
  // welder: a mask that folds down, and a bottle on the back
  () => [
    satin('head', egg([0.05, 0.075, 0.085], [0.075, 1.79, 0]), '#a5643a'),
    satin('torso', egg([0.05, 0.17, 0.05], [-0.16, 1.32, 0.05]), '#9b3b2a'),
  ],
  // lookout: a tall aerial and big ears
  () => [
    satin('head', box([0.012, 0.3, 0.012], [-0.02, 1.95, 0.05]), '#33363a'),
    satin('head', egg([0.02, 0.02, 0.02], [-0.02, 2.11, 0.05]), '#c9341f'),
    ...bothSides((side, sign) => [satin('head', egg([0.03, 0.05, 0.022], [0.01, 1.7, sign * 0.095]), RUST)]),
  ],
];

const numberOf = (id) => [...String(id)].reduce((sum, letter) => (sum * 31 + letter.charCodeAt(0)) >>> 0, 7);

export class ClunkerFigure extends Figure {
  /** `clunker` is the rules' record of it: the same one always looks the same. */
  constructor({ id, job }) {
    super();
    const random = rng(numberOf(id)),
      any = () => SHELLS[Math.floor(random() * SHELLS.length)],
      main = any(),
      colours = {},
      shellOf = (bone) => (colours[bone] ??= random() < 0.55 ? main : any());
    this.setBody(patchedGeometry(shellOf, [...TOOLS[job](), this.dent(random)], this.unit), [worn, glass]);
    this.addEyes(random() < 0.5 ? -1 : 1);
    this.limp = 0.1 + random() * 0.16;
  }

  /** A patch riveted over a hole. */
  dent(random) {
    const side = random() < 0.5 ? -1 : 1;
    return satin(
      'torso',
      loft(
        [
          [1.27, 0.012, 0.04, 0.1, side * 0.07],
          [1.34, 0.012, 0.045, 0.108, side * 0.08],
        ],
        3,
      ),
      RUST,
    );
  }

  addEyes(bad) {
    const head = this.bones[BONE.head];
    this.eyes = [-1, 1].map((side) => {
      const eye = new THREE.Mesh(
        egg([0.007, 0.013, 0.016], [0, 0, 0]),
        new THREE.MeshBasicMaterial({ color: EYE.clone(), fog: false }),
      );
      eye.position.set(0.1, 0.135, side * 0.03).divideScalar(this.unit);
      eye.scale.setScalar(1 / this.unit);
      eye.isBad = side === bad;
      head.add(eye);
      return eye;
    });
  }

  act(name, dt, speed) {
    super.act(name, dt, speed);
    const isOut = Math.sin(this.beat * 13) + Math.sin(this.beat * 4.1) > 0.7;
    for (const { isBad, material } of this.eyes) material.color.copy(isBad && isOut ? DIM : EYE);
    // it never stands quite straight
    this.bones[BONE.torso].rotation.x += this.limp * 0.6;
    this.bones[BONE.head].rotation.x -= this.limp * 0.8;
  }
}

const pictures = {};

/** Its portrait, as a data URL. */
export function clunkerPicture(world, clunker) {
  if (pictures[clunker.id]) return pictures[clunker.id];
  const figure = new ClunkerFigure(clunker),
    stand = new THREE.Group();
  figure.act('', 1);
  figure.scale.setScalar(1 / 0.42);
  figure.rotation.y = -Math.PI / 2 + 0.45;
  stand.add(figure);
  stand.updateMatrixWorld(true);
  return (pictures[clunker.id] = photograph(
    world,
    stand,
    (camera) => {
      camera.position.set(0, 1.5, 3.5);
      camera.lookAt(0, 1.26, 0);
    },
    360,
  ));
}
