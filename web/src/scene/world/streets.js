// Everything that follows from where the buildings are: walkways, lamps, parks, tracks, and the parked vehicles.
import * as THREE from 'three';
import { disposeInstances, instanced, spawn } from '../models/spawn.js';
import { MASTS, PAD, PARK, PARKS, PATHS, PILES } from './layout.js';
import { RobotShelter, SHELTER_ROOM } from './robotShelter.js';
import { joinUp } from './walkways.js';

const HEADLIGHTS = [-0.38, 0.38]; // metres to either side

/** The points with nothing standing within `room` metres of them. */
const withRoom = (points, list, room) =>
  points.filter(([x, z]) => list.every((item) => Math.hypot(item.x - x, item.z - z) > item.size + room));

/** Trodden ground and lamplight round the buildings, for the painted ground. */
function groundUnder(list) {
  const pads = [],
    lights = [];
  for (const { x, z, size, kind, build } of list) {
    const isField = kind === 'Generator';
    pads.push({ x, z, r: size + 2.2, solid: isField ? 0 : size });
    if (!isField && !build) lights.push({ x, z: z + size, r: 5, p: 150 }, { x, z, r: size + 2.8, p: 105 });
  }
  return { pads, lights };
}

/** Up to `count` parks, clear of everything else. */
function chooseParks(count, list, masts, piles, tubes, shelter) {
  const taken = [
      ...list.map(({ x, z, size }) => [x, z, size + 1.8]),
      ...masts.map((at) => [...at, 1.7]),
      ...piles.map((at) => [...at, 2.8]),
      ...tubes.map(({ elements }) => [elements[12], elements[14], 2.2]),
      [shelter.x, shelter.z, SHELTER_ROOM + 1.3],
    ],
    isClear = ([x, z]) =>
      taken.every(([takenX, takenZ, radius]) => Math.hypot(takenX - x, takenZ - z) > radius);
  return PARKS.filter(isClear).slice(0, count);
}

export class Streets {
  constructor(world) {
    this.world = world;
    /** How many parks there should be. */
    this.parks = 0;
    this.group = null;
    this.hopper = null;
    this.rover = null;
    /** Everything but the buildings and the wall that people have to walk round. */
    this.obstacles = [];
    this.shelter = new RobotShelter(world);
    this.cone = new THREE.ConeGeometry(1, 1, 24, 1, true).translate(0, -0.5, 0);
  }

  /** Our own vehicle: a hopper once there is one, a rover until then. */
  get vehicle() {
    return this.world.lander ? this.hopper : this.rover;
  }

  lay() {
    this.clear();
    this.shelter.place([...this.world.items.values()]);
    const { ground, base, items } = this.world,
      list = [...items.values()],
      { shelter } = this,
      { plain, windowed, cables } = joinUp(list, { ...shelter.spot, room: SHELTER_ROOM }),
      { pads, lights } = groundUnder(list),
      masts = withRoom(MASTS, list, 0.4),
      piles = withRoom(PILES, list, 1.9).slice(this.parks),
      parks = chooseParks(this.parks, list, masts, piles, [...plain, ...windowed], shelter.spot),
      clutter = piles.map(([x, z], i) =>
        new THREE.Matrix4().makeRotationY(x + (i >> 1)).setPosition(x, 0, z),
      );
    this.group = new THREE.Group();
    base.add(this.group);
    this.addCopies('TubeA', plain);
    this.addCopies('TubeB', windowed);
    this.addMasts(masts);
    this.addCopies(
      'Garden',
      parks.map(([x, z]) => new THREE.Matrix4().setPosition(x, 0, z)),
    );
    for (const kind of [0, 1])
      this.addCopies(
        'Clutter' + kind,
        clutter.filter((_, i) => i % 2 === kind),
      );
    this.group.add(shelter.model);
    this.addPad();
    this.addRover();
    this.group.updateMatrixWorld(true);
    this.obstacles = [
      { model: 'Rover', matrix: this.rover.matrixWorld },
      ...masts.map(([x, z]) => ({ x, z, r: 0.22 })),
      ...parks.map(([x, z]) => ({ x, z, r: 1.3 })),
      ...clutter.map((matrix, i) => ({ model: 'Clutter' + (i % 2), matrix })),
      shelter.obstacle,
      ...ground.blocks,
      ...(this.hopper ? [{ model: 'Hopper', matrix: this.hopper.matrixWorld }] : []),
      ...plain.map((matrix) => ({ model: 'TubeA', matrix })),
      ...windowed.map((matrix) => ({ model: 'TubeB', matrix })),
    ];
    ground.paint({
      pads: [...pads, { ...shelter.spot, r: 2.4 }, { ...PAD, r: 6.4 }],
      lights: [
        ...lights,
        ...parks.map(([x, z]) => ({ x, z, r: 3.6, p: 90 })),
        ...masts.map(([x, z]) => ({ x, z, r: 5.4, p: 170 })),
        { ...shelter.spot, r: 3.4, p: 150 },
        { ...PAD, r: 7, p: 120 },
      ],
      cables: [
        ...cables,
        [
          [PAD.x - 3, PAD.z - 3],
          [5, 17],
          [1, 5],
        ],
      ],
      paths: PATHS,
    });
  }

  clear() {
    if (!this.group) return;
    this.world.base.remove(this.group);
    disposeInstances(this.group);
  }

  addCopies(model, matrices) {
    if (matrices.length) this.group.add(instanced(model, matrices));
  }

  /** Lamps, each with a cone of light under it. */
  addMasts(masts) {
    const { height } = this.world.ground,
      feet = masts.map(([x, z]) => new THREE.Vector3(x, height(x, z), z));
    this.addCopies(
      'Mast',
      feet.map(({ x, y, z }) => new THREE.Matrix4().makeTranslation(x, y, z)),
    );
    const beams = new THREE.InstancedMesh(this.cone, this.world.beams, masts.length);
    beams.frustumCulled = false;
    beams.renderOrder = 3;
    feet.forEach(({ x, y, z }, i) =>
      beams.setMatrixAt(i, new THREE.Matrix4().makeScale(2.7, 2.6, 2.7).setPosition(x, y + 2.5, z)),
    );
    this.group.add(beams);
  }

  addPad() {
    const pad = spawn('Pad');
    pad.position.set(PAD.x, 0, PAD.z);
    this.group.add(pad);
    this.hopper = null;
    if (!this.world.lander) return;
    this.hopper = spawn('Hopper');
    this.hopper.position.set(PAD.x, 0.22, PAD.z);
    this.group.add(this.hopper);
  }

  addRover() {
    this.rover = spawn('Rover');
    this.rover.position.set(PARK.x, 0.02, PARK.z);
    this.rover.rotation.y = Math.PI * 1.1;
    this.group.add(this.rover);
    for (const z of HEADLIGHTS) {
      const beam = new THREE.Mesh(this.cone, this.world.beams);
      beam.position.set(1.42, 0.95, z);
      beam.rotation.set(0, 0, Math.PI / 2 - 0.14);
      beam.scale.set(1.5, 6.5, 1.1);
      beam.renderOrder = 3;
      this.rover.add(beam);
    }
  }
}
