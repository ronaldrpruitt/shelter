// Two hands on a gun, in the glove of a pressure suit or the shell of a robot. Laid out in the gun's own space: the
// barrel points along x, y is up, z is to the right.
import * as THREE from 'three';
import { sculpt, sleeve } from './sculpture.js';

const CELL = 0.0024;
const SOFT = { person: 1, robot: 0.35 }; // how far the parts of a hand melt into each other

/** A finger through a row of points, thinner towards the tip. */
const finger = (points, thick, soft) =>
  points
    .slice(1)
    .map((point, i) => [
      points[i],
      point,
      thick * (1 - i * 0.07),
      thick * (0.95 - i * 0.07),
      i ? 0.003 * soft : 0.007 * soft,
    ]);

/** Round the grip, with one finger on the trigger. */
function rightHand(soft) {
  const sticks = [
    [[-0.112, -0.036, 0.006], [-0.13, -0.086, 0.01], 0.02, 0.021, 0.01],
    [[-0.106, -0.042, 0.018], [-0.12, -0.088, 0.02], 0.017, 0.017, 0.012 * soft],
    [[-0.126, -0.066, 0.012], [-0.17, -0.1, 0.028], 0.0235, 0.0265, 0.016 * soft],
    ...finger(
      [
        [-0.122, -0.036, -0.006],
        [-0.102, -0.014, -0.0255],
        [-0.077, -0.008, -0.029],
        [-0.055, -0.009, -0.028],
      ],
      0.0125,
      soft,
    ),
    ...finger(
      [
        [-0.106, -0.034, 0.026],
        [-0.07, -0.027, 0.029],
        [-0.04, -0.034, 0.023],
        [-0.028, -0.043, 0.008],
      ],
      0.0105,
      soft,
    ),
  ];
  for (let i = 0; i < 3; i++) {
    const down = -0.053 - i * 0.0195,
      back = -i * 0.0075;
    sticks.push(
      ...finger(
        [
          [-0.112 + back, down, 0.026],
          [-0.072 + back, down + 0.002, 0.026],
          [-0.05 + back, down, 0.004],
          [-0.066 + back, down - 0.002, -0.0195],
          [-0.082 + back, down - 0.003, -0.021],
        ],
        0.0108 - i * 0.0004,
        soft,
      ),
    );
  }
  return sticks;
}

/** Under the barrel, thumb along the near side and fingers up the far one. */
function leftHand(soft) {
  const sticks = [
    [[0.158, -0.056, -0.012], [0.226, -0.054, -0.008], 0.02, 0.018, 0.01],
    [[0.156, -0.058, 0.01], [0.23, -0.056, 0.012], 0.017, 0.016, 0.012 * soft],
    [[0.166, -0.058, -0.012], [0.112, -0.082, -0.04], 0.0235, 0.0265, 0.018 * soft],
    ...finger(
      [
        [0.15, -0.056, -0.026],
        [0.18, -0.043, -0.0345],
        [0.21, -0.031, -0.034],
        [0.234, -0.025, -0.031],
      ],
      0.0132,
      soft,
    ),
  ];
  for (let i = 0; i < 4; i++) {
    const x = 0.236 - i * 0.0212;
    sticks.push(
      ...finger(
        [
          [x - 0.004, -0.055, 0.018],
          [x, -0.04, 0.036],
          [x + 0.002, -0.014, 0.0375],
          [x + 0.001, 0.005, 0.031],
        ],
        0.0106 - (i === 3 ? 0.001 : 0),
        soft,
      ),
    );
  }
  return sticks;
}

/** Cloth gathers near the wrist and the elbow, and lies smoother in between. */
function folded(thin, thick, isRobot) {
  return (share, angle) => {
    const shape = thin + (thick - thin) * share ** 0.8;
    if (isRobot) return shape * (1 + 0.05 * Math.sin(share * Math.PI));
    const gather = 0.35 + 0.65 * Math.abs(share - 0.45) * 2,
      wander = Math.sin(angle * 2 + share * 9) * 1.3 + Math.sin(angle * 3 - share * 5) * 0.7,
      ridge = Math.sin(share * 46 + wander) * 0.5 + Math.sin(share * 27 - wander * 1.6 + 1) * 0.5;
    return (
      shape +
      gather * 0.0024 * (ridge > 0 ? ridge ** 0.7 : ridge * 0.8) +
      Math.sin(angle * 3 + share * 6) * 0.0009
    );
  };
}

/** A padded ring: fuller in the middle than at its edges. */
const padded = (radius, fullness) => (share) => radius + fullness * Math.sin(share * Math.PI) ** 0.45;

const between = (from, to, share) => from.map((value, i) => value + (to[i] - value) * share);

function buildArm(sticks, wrist, elbow, { hand, cloth, trim, rubber, isRobot }) {
  const arm = new THREE.Group(),
    add = (shape, material) => arm.add(new THREE.Mesh(shape, material)),
    ring = (from, to, radius, fullness, material) =>
      add(
        sleeve(between(wrist, elbow, from), between(wrist, elbow, to), padded(radius, fullness), {
          along: 14,
        }),
        material,
      );
  add(sculpt(sticks, CELL), hand);
  add(sleeve(between(wrist, elbow, 0.06), elbow, folded(0.0315, 0.05, isRobot)), cloth);
  // the cuff of the glove, the seal it locks onto, and a stripe further up
  ring(-0.12, 0.09, 0.0275, 0.004, hand);
  ring(0.05, 0.15, 0.0335, 0.0042, rubber);
  ring(0.145, 0.185, 0.034, 0.0038, trim);
  if (!isRobot) ring(0.44, 0.52, 0.0425, 0.0024, trim);
  return arm;
}

/** `look`: { humanoid, armour } from the rules. Answers { right, left }. */
export function buildArms({ humanoid = false, armour = 0 }, { metal, cloth, weave, leather }) {
  const soft = humanoid ? SOFT.robot : SOFT.person,
    shell = ['#d9d7d0', '#b98a34', '#a97b2c', '#15171a'][armour],
    materials = humanoid
      ? {
          isRobot: true,
          hand: metal('#2a2d31', 0.5),
          cloth: metal(shell, 0.45, 0.7),
          trim: metal('#8b9096', 0.35),
          rubber: metal('#0f1113', 0.7, 0.3),
        }
      : {
          hand: cloth('#5d6165', leather, { roughness: 0.78 }),
          cloth: cloth('#d8d2c5', weave),
          trim: cloth('#c4602b', weave),
          rubber: cloth('#26282b', leather, { roughness: 0.6 }),
        };
  return {
    right: buildArm(rightHand(soft), [-0.162, -0.094, 0.025], [-0.42, -0.25, 0.115], materials),
    left: buildArm(leftHand(soft), [0.12, -0.079, -0.036], [-0.12, -0.225, -0.175], materials),
  };
}
