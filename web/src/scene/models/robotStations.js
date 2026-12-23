// Where robots charge and are repaired, in three sizes: the single stall that lands with you, the robot bay,
// and the two-storey hall it becomes. All are open to the front, so you can see who is in.
import * as THREE from 'three';
import { bar, drawnOut, Kit, paint, slab, tube } from './kit.js';
import { models } from './registry.js';

const shell = paint('#d9d5cb', { metal: 0.15, rough: 0.5 }),
  frame = paint('#33363a', { metal: 0.6, rough: 0.45 }),
  floor = paint('#6d675f', { rough: 0.85 }),
  orange = paint('#c4532a', { metal: 0.1, rough: 0.55 }),
  glow = paint('#4fc8ff', { glow: 1 }),
  lamp = paint('#ffd9a0', { glow: 0.95 });

const FLOOR = 0.06,
  SEAM_GAP = 0.6;

/** What stands where. `stalls` are metres to either side; the arm is by the last one. */
const DOCK = { width: 1.9, stalls: [-0.25] },
  BAY = { width: 4.7, stalls: [-1.65, -0.55, 0.55, 1.65] },
  HALL = { width: 6, stalls: [-2.2, -1.1, 0, 1.1, 2.2] };
const UNDER_ROOF = { back: -0.74, stand: 0 },
  IN_HALL = { back: -1.5, stand: -0.6 },
  UPSTAIRS = 2.2;

/** Points along a smooth line through [z, y] points. */
const curve = (points, count) =>
  new THREE.CatmullRomCurve3(points.map(([z, y]) => new THREE.Vector3(0, y, z)))
    .getPoints(count)
    .map(({ y, z }) => [z, y]);

/** From the foot of a post, up behind the robots and out over them, as [z, y]. */
const RIB = curve(
  [
    [-0.92, 0],
    [-0.96, 0.8],
    [-0.86, 1.42],
    [-0.4, 1.68],
    [0.85, 1.9],
  ],
  30,
);
const OVERHEAD = RIB.filter(([, y]) => y > 1.3);

/** The back and roof of the hall. */
const HULL = curve(
  [
    [-1.9, 0],
    [-1.96, 1.6],
    [-1.86, 3],
    [-1.35, 3.8],
    [-0.3, 4.15],
    [1.5, 4.02],
  ],
  34,
);

const alongLine = (line, x, lift = 0) => line.map(([z, y]) => [x, y + lift, z]);
const lifted = (line, lift) => line.map(([z, y]) => [z, y + lift]);
/** The same line a little further from the middle of the building. */
const outside = (line, by) => line.map(([z, y]) => [z - (z < -1 ? by : 0), y + (y > 2 ? by : 0)]);

/** The panel a robot leans back on, and the ring on the floor in front of it. */
function addCharger(kit, x, y, { back, stand }) {
  kit.add(slab(0.78, 0.98, 0.07), shell, x, y + 0.62, back + 0.03);
  kit.add(slab(0.2, 0.8, 0.03, 0.09), frame, x, y + 0.62, back + 0.1);
  for (const side of [-0.2, 0.2])
    kit.add(new THREE.CapsuleGeometry(0.014, 0.66, 3, 6), glow, x + side, y + 0.62, back + 0.12);
  kit.add(new THREE.TorusGeometry(0.33, 0.014, 6, 32).rotateX(Math.PI / 2), glow, x, y + 0.008, stand);
}

/** Beside the last stall, reaching over whoever stands there. */
function addRepairArm(kit, { stalls }, { stand }) {
  const x = stalls.at(-1),
    elbow = [x + 0.56, 0.75, stand - 0.42],
    wrist = [x + 0.5, 1.2, stand - 0.3];
  kit.add(new THREE.CylinderGeometry(0.11, 0.14, 0.16, 18), frame, x + 0.5, 0.14, stand - 0.42);
  kit.add(tube([[x + 0.5, 0.2, stand - 0.42], elbow, wrist, [x + 0.24, 1.18, stand - 0.12]], 0.042), orange);
  for (const joint of [elbow, wrist]) kit.add(new THREE.SphereGeometry(0.07, 14, 10), frame, ...joint);
  kit.add(new THREE.SphereGeometry(0.035, 10, 8), glow, x + 0.22, 1.16, stand - 0.1);
}

/** A roof held up from behind, with a row of stalls under it. */
function openShelter(plan) {
  const kit = new Kit(),
    { width, stalls } = plan,
    side = width / 2 - 0.15,
    ribs = width > 3 ? [-side, 0, side] : [-side, side],
    seams = Math.floor(side / SEAM_GAP);
  kit.add(new THREE.BoxGeometry(width, FLOOR + 0.3, 1.9), floor, 0, FLOOR / 2 - 0.15);
  kit.add(drawnOut([...lifted(OVERHEAD, 0.05), ...lifted(OVERHEAD, 0.09).reverse()], width), shell);
  kit.add(bar(width - 0.06, 0.045), orange, 0, 1.96, 0.85);
  kit.add(bar(width - 0.7, 0.02), lamp, 0, 1.66, -0.3);
  for (const x of ribs) kit.add(tube(alongLine(RIB, x), 0.05), frame);
  for (let i = -seams; i <= seams; i++) kit.add(tube(alongLine(OVERHEAD, i * SEAM_GAP, 0.09), 0.014), frame);
  kit.add(slab(width - 0.1, 1.24, 0.06), frame, 0, 0.7, UNDER_ROOF.back - 0.05);
  for (const x of stalls) addCharger(kit, x, FLOOR, UNDER_ROOF);
  addRepairArm(kit, plan, UNDER_ROOF);
  return kit.finish();
}

function addHull(kit, { width }) {
  const end = width / 2 - 0.05,
    front = 1.1;
  kit.add(new THREE.BoxGeometry(width, FLOOR + 0.3, 3.3), floor, 0, FLOOR / 2 - 0.15, -0.25);
  kit.add(drawnOut([...HULL, ...outside(HULL, 0.09).reverse()], width + 0.1), shell);
  const wall = [...HULL.filter(([z]) => z < front), [front, 4], [front - 0.35, 2.1], [front, 0]];
  for (const x of [-end, end]) {
    kit.add(drawnOut(wall, 0.09), shell, x);
    kit.add(
      tube(
        [
          [front, 4],
          [front - 0.35, 2.1],
          [front, 0],
        ].map(([z, y]) => [x, y, z]),
        0.07,
      ),
      orange,
    );
    const outer = x + Math.sign(x) * 0.05;
    kit.add(slab(1.2, 0.42, 0.02, 0.18).rotateY(Math.PI / 2), lamp, outer - 0.01, 3.05, -0.55);
  }
  for (let x = -2.4; x <= 2.41; x += 1.2) kit.add(tube(alongLine(outside(HULL, 0.09), x), 0.035), frame);
  kit.add(bar(width, 0.06), orange, 0, 4.06, 1.5);
  for (const x of [-1.2, 1.2])
    kit.add(new THREE.SphereGeometry(0.3, 18, 9, 0, 7, 0, 1.6), frame, x, 4.18, -0.3);
}

function addUpperFloor(kit, { width }) {
  const inner = width - 0.2,
    edge = 0.72;
  kit.add(new THREE.BoxGeometry(inner, 0.12, 2.6), frame, 0, UPSTAIRS - 0.06, -0.6);
  kit.add(bar(inner - 0.1, 0.022), lamp, 0, UPSTAIRS - 0.15, edge - 0.1);
  for (const height of [0.28, 0.56]) kit.add(bar(inner - 0.1, 0.018), frame, 0, UPSTAIRS + height, edge);
  for (let x = -2.75; x <= 2.76; x += 1.1)
    kit.add(new THREE.CylinderGeometry(0.02, 0.02, 0.56, 8), frame, x, UPSTAIRS + 0.28, edge);
  kit.add(bar(inner - 0.6, 0.022), lamp, 0, 3.85, -0.4);
}

/** The bay grown up: chargers and repairs below, more chargers above. */
function hall(plan) {
  const kit = new Kit();
  addHull(kit, plan);
  addUpperFloor(kit, plan);
  for (const y of [FLOOR, UPSTAIRS]) {
    kit.add(slab(plan.width - 0.3, 1.3, 0.06), frame, 0, y + 0.7, IN_HALL.back - 0.05);
    for (const x of plan.stalls) addCharger(kit, x, y, IN_HALL);
  }
  addRepairArm(kit, plan, IN_HALL);
  return kit.finish();
}

export function addRobotStations() {
  models.RobotDock = openShelter(DOCK);
  models.RobotBay1 = openShelter(BAY);
  models.RobotBay2 = hall(HALL);
}

const spotsIn = ({ stalls }, { stand }) =>
  stalls.map((x, i) => ({ x, z: stand, isForRepairs: i === stalls.length - 1 }));
const SPOTS = {
  RobotDock: spotsIn(DOCK, UNDER_ROOF),
  RobotBay1: spotsIn(BAY, UNDER_ROOF),
  RobotBay2: spotsIn(HALL, IN_HALL),
};

/** Where robots stand in a station that has been put down, looking out of the open side. */
export function stallsOf(name, matrix) {
  const inTheWorld = (x, z) => {
    const { x: atX, z: atZ } = new THREE.Vector3(x, 0, z).applyMatrix4(matrix);
    return [atX, atZ];
  };
  return SPOTS[name].map(({ x, z, isForRepairs }) => ({
    at: inTheWorld(x, z),
    face: inTheWorld(x, z + 10),
    isForRepairs,
  }));
}
