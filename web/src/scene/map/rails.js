// Maglev lines from the base to colonies that are ours now: a slim beam on piers, with a train gliding along it.
import * as THREE from 'three';
import { CAR_LENGTH, LIGHT, makeTrain } from './maglev.js';
import { halfWidth, within } from '../defence/wall.js';
import { makeStation, STATION_LENGTH } from './station.js';

const OUTSIDE = 3, // metres from our wall to the first station
  FROM_COLONY = 34, // metres left clear at the other end, where their buildings are
  LONG = 90, // metres of line that deserve another carriage
  CLEARANCE = 3.4, // metres from the ground up to the beam
  STEP = 2, // metres between the points its height is worked out for
  SMOOTH = 8, // points either way
  PIER_EVERY = 12,
  GLOW_WIDTH = 1.1, // either side of the middle: how the line shows from high up
  FLOATS = 0.14, // metres between the beam and the train
  SPEED = 15, // metres a second
  STOP = 2.5; // seconds at each end

const BEAM = new THREE.MeshStandardMaterial({ color: '#d9d4cb', metalness: 0.1, roughness: 0.55, side: 2 }),
  TOP = new THREE.MeshStandardMaterial({ color: '#34383d', metalness: 0.6, roughness: 0.4, side: 2 });

/** The beam cut across, right half, from the top edge down: [x, y]. The strip of light runs just under the edge. */
const EDGES = { top: 0.62, light: [-0.06, -0.21], bottom: [0.25, -0.88] };

// a pier: a tapered leg as tall as it has to be, under a head that opens out to carry the beam
const legShape = new THREE.CylinderGeometry(0.26, 0.45, 1, 6).translate(0, 0.5, 0),
  headShape = new THREE.CylinderGeometry(0.64, 0.26, 0.8, 6).translate(0, 0.4, 0);
const HEAD_HEIGHT = 0.8;

/** How high the line lies at every step of the way: gentle slopes, and always clear of the ground. */
function levelled(ground) {
  const near = (list, i) => list.slice(Math.max(0, i - SMOOTH), i + SMOOTH + 1),
    average = (list) =>
      list.map((_, i) => near(list, i).reduce((sum, y) => sum + y, 0) / near(list, i).length),
    highest = ground.map((_, i) => Math.max(...near(ground, i)));
  return average(average(highest));
}

/** Metres from the middle of our base to where our wall ends, in that direction. */
function edgeOfBase([x, z]) {
  let metres = 20;
  while (within(x * metres, z * metres)) metres++;
  return metres;
}

/** One line, straight to the colony. `baseSize` is how much bigger than life our base is drawn. */
class Line {
  constructor(spot, { share, clear = FROM_COLONY }, height, baseSize) {
    this.group = new THREE.Group();
    this.length = Math.hypot(spot.x, spot.z);
    this.unit = [spot.x / this.length, spot.z / this.length];
    this.height = height;
    this.profile = levelled(
      Array.from({ length: Math.ceil(this.length / STEP) + 2 }, (_, i) =>
        height(this.unit[0] * i * STEP, this.unit[1] * i * STEP),
      ),
    );
    const furthest = this.length - clear;
    /** Metres from the middle of the base to the near end of the line. */
    this.start = Math.min(edgeOfBase(this.unit) * baseSize + OUTSIDE, furthest - STATION_LENGTH * 3);
    this.end = this.start + (furthest - this.start) * share;
    this.layBeam();
    this.standOnPiers();
    this.addStation(this.start + STATION_LENGTH / 2);
    if (share >= 1) this.addStation(this.end - STATION_LENGTH / 2);
    this.train = share >= 1 ? makeTrain(this.end - this.start > LONG ? 3 : 2) : [];
    for (const car of this.train) this.group.add(car);
    this.clock = 0;
  }

  /** Where the top of the beam is that many metres from the base. */
  at(metres) {
    const step = Math.min(this.profile.length - 1.001, Math.max(0, metres / STEP)),
      i = Math.floor(step),
      y = this.profile[i] + (this.profile[i + 1] - this.profile[i]) * (step - i);
    return new THREE.Vector3(this.unit[0] * metres, y + CLEARANCE, this.unit[1] * metres);
  }

  /** Faces along the line, up and down hill too. */
  turnAt(metres) {
    const ahead = this.at(metres + 3).sub(this.at(metres - 3)),
      flat = Math.hypot(ahead.x, ahead.z);
    return new THREE.Quaternion().setFromEuler(
      new THREE.Euler(-Math.atan2(ahead.y, flat), Math.atan2(ahead.x, ahead.z), 0, 'YXZ'),
    );
  }

  /** A strip all along the line between two points of the beam's outline: [metres aside, metres up]. */
  strip([fromX, fromY], [toX, toY], material) {
    const positions = [],
      index = [],
      count = Math.max(1, Math.ceil((this.end - this.start) / STEP));
    for (let i = 0; i <= count; i++) {
      const { x, y, z } = this.at(Math.min(this.end, this.start + i * STEP));
      for (const [aside, up] of [
        [fromX, fromY],
        [toX, toY],
      ])
        positions.push(x - this.unit[1] * aside, y + up, z + this.unit[0] * aside);
      if (!i) continue;
      const here = i * 2;
      index.push(here - 2, here - 1, here, here - 1, here + 1, here);
    }
    const geometry = new THREE.BufferGeometry();
    geometry.setAttribute('position', new THREE.Float32BufferAttribute(positions, 3));
    geometry.setIndex(index);
    geometry.computeVertexNormals();
    const mesh = new THREE.Mesh(geometry, material);
    mesh.castShadow = mesh.receiveShadow = material !== LIGHT;
    mesh.userData.isBeam = true;
    this.group.add(mesh);
    return mesh;
  }

  layBeam() {
    const { top, light, bottom } = EDGES;
    this.glow = this.strip([-GLOW_WIDTH, 9], [GLOW_WIDTH, 9], LIGHT);
    this.strip([-top, 0], [top, 0], TOP);
    this.strip([-bottom[0], bottom[1]], [bottom[0], bottom[1]], BEAM);
    for (const side of [-1, 1]) {
      const edge = side * top;
      this.strip([edge, 0], [edge, light[0]], BEAM);
      this.strip([edge, light[0]], [edge, light[1]], LIGHT);
      this.strip([edge, light[1]], [side * bottom[0], bottom[1]], BEAM);
    }
  }

  addStation(metres) {
    const place = this.at(metres),
      station = makeStation(place.y - this.height(place.x, place.z));
    station.position.copy(place);
    station.quaternion.copy(this.turnAt(metres));
    this.group.add(station);
  }

  standOnPiers() {
    const count = Math.floor((this.end - this.start) / PIER_EVERY) + 1,
      legs = new THREE.InstancedMesh(legShape, BEAM, count),
      heads = new THREE.InstancedMesh(headShape, BEAM, count),
      matrix = new THREE.Matrix4(),
      turn = new THREE.Quaternion().setFromEuler(new THREE.Euler(0, Math.atan2(...this.unit), 0)),
      size = new THREE.Vector3(1, 1, 1);
    for (let i = 0; i < count; i++) {
      const neck = this.at(this.start + 1 + i * PIER_EVERY);
      neck.y += EDGES.bottom[1] - HEAD_HEIGHT;
      heads.setMatrixAt(i, matrix.compose(neck, turn, size));
      const foot = this.height(neck.x, neck.z) - 1.5;
      matrix.compose(neck.clone().setY(foot), turn, new THREE.Vector3(1, Math.max(0.5, neck.y - foot), 1));
      legs.setMatrixAt(i, matrix);
    }
    for (const mesh of [legs, heads]) {
      mesh.frustumCulled = false;
      mesh.castShadow = true;
      this.group.add(mesh);
    }
  }

  step(dt) {
    if (!this.train.length) return;
    this.clock += dt;
    const run = this.end - this.start - this.train.length * CAR_LENGTH,
      travel = run / SPEED,
      there = travel + STOP,
      time = this.clock % (there * 2),
      gone = Math.min(1, (time % there) / travel),
      eased = gone * gone * (3 - 2 * gone),
      behind = this.start + CAR_LENGTH / 2 + run * (time < there ? eased : 1 - eased);
    this.train.forEach((car, i) => {
      const metres = behind + i * CAR_LENGTH;
      car.position.copy(this.at(metres));
      car.position.y += FLOATS;
      car.quaternion.copy(this.turnAt(metres));
    });
  }
}

/** The same lines on the map and at the base. Hills are steeper on the map, so there they are laid afresh. */
export class Rails {
  constructor(scene) {
    this.group = new THREE.Group();
    scene.add(this.group);
    this.lines = new Map();
  }

  /** `wanted` is [{ id, share, clear }]. `look` names the view: lines laid for another one are taken up. */
  show(wanted, spots, { height, baseSize, look }) {
    const live = new Set();
    for (const { id, share, clear } of wanted) {
      const spot = spots.find((s) => s.id === id),
        key = `${id}:${share}:${look}:${halfWidth}`;
      if (!spot || share <= 0) continue;
      live.add(key);
      if (this.lines.has(key)) continue;
      const line = new Line(spot, { share, clear }, height, baseSize);
      this.lines.set(key, line);
      this.group.add(line.group);
      line.step(0);
    }
    for (const [key, line] of this.lines) if (!live.has(key)) this.takeAway(key, line);
  }

  /** The beam is this line's own; trains and stations share their shapes. */
  takeAway(key, line) {
    this.group.remove(line.group);
    line.group.traverse((o) => {
      if (o.isInstancedMesh) o.dispose();
      else if (o.userData.isBeam) o.geometry.dispose();
    });
    this.lines.delete(key);
  }

  step(dt, isGlowing) {
    for (const line of this.lines.values()) {
      line.step(dt);
      line.glow.visible = isGlowing;
    }
  }
}
