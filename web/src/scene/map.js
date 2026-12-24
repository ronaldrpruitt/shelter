// The map is the planet itself: the camera climbs off the base and looks down on the same ground,
// with the places worth driving to standing on it.
import * as THREE from 'three';
import { lowestAround, SIX_ANGLES } from './ground/footing.js';
import { Unrest } from './map/unrest.js';
import { Fog } from './map/fog.js';
import { CITY, LOOK, REACH, turnOf } from './map/places.js';
import { Rails } from './map/rails.js';
import { Route } from './map/route.js';
import { models, spawn } from './models.js';
import { basePlan, reachOf } from './outpost/plans.js';

export { basePicture } from './map/base-picture.js';
export { picture } from './map/picture.js';
export { LOOK, REACH } from './map/places.js';

// hills are drawn steeper from up here, or they vanish; canyon country needs no help
const STEEPNESS = { utopia: 2.1, hellas: 2, tharsis: 1.4, valles: 0.8 },
  USUAL_STEEPNESS = 1.6;
const BASE_SIZE = 1.45; // how much bigger the base is drawn, so it can be found
const HIGH_UP = 190; // metres: from here up the rail lines are a thread of light
const FINGER = 48; // pixels: how far from a place a tap may land
const ON_THE_MOVE = /Raiders|Team/;

/** A city names its own model, which changes as it grows. */
const modelOf = ({ model }) => model && [model, CITY.size];

/** What a place is drawn as: once something is built there it is one of ours. */
const lookOf = (place) =>
  place.state === 'Exploited' && place.kind !== 'Rival' ? LOOK.Own : modelOf(place) || LOOK[place.kind];

/** Buildings stand there, not ice, ore or a vehicle passing through. */
const isBuiltOn = (place) =>
  Boolean(place.buildings) || /^(Habitat|Rival|Lost|City)/.test(lookOf(place)?.[0]);

/** A key that changes when the model has to be replaced: vehicles are placed afresh whenever they move. */
const keyOf = (place, look) =>
  `${place.id}:${look?.[0]}${ON_THE_MOVE.test(place.kind) ? place.x : ''}${place.buildings?.map((b) => b.name) || ''}`;

/** Vehicles face along the road; everything else just stands there. */
function headingOf(kind, x, z) {
  if (kind === 'Raiders') return Math.atan2(z, -x);
  if (/Team/.test(kind)) return Math.atan2(-z, x);
  return turnOf(x, z);
}

export class MapView {
  constructor(world) {
    this.world = world;
    this.group = new THREE.Group();
    this.group.visible = false;
    world.scene.add(this.group);
    this.on = false;
    this.props = new Map();
    /** Where each place stands: {id, x, y, z, top}. */
    this.spots = [];
    this.fog = new Fog();
    this.route = new Route(this.group);
    this.unrest = new Unrest(this.group);
    this.rails = new Rails(world.scene);
    this.lines = [];
    this.projected = new THREE.Vector3();
    this.box = new THREE.Box3();
  }

  // ------------------------------------------------ what has been seen ---
  /** Uncovered ground: [x, z, radius, how far it has opened up, 0 to 1]. */
  get seen() {
    return this.fog.seen;
  }
  /** Uncovers ground: [x, z, radius] in metres. New ground opens up the next time the map is on screen. */
  uncover(circles, old) {
    return this.fog.uncover(circles, old);
  }
  forget() {
    this.fog.clear();
  }
  /** How much of the ground out to the rim is known, 0 to 1. */
  get known() {
    return this.fog.known;
  }

  // -------------------------------------------------------- the places ---
  /** Where a place on the chart is on the ground, in metres. */
  at(place) {
    return [place.x * REACH, -place.y * REACH];
  }

  /** The ground as the map shows it. */
  height(x, z) {
    return this.world.ground.height(x, z) * this.steepness;
  }

  /** Stands a model on each known place. */
  sync(places, reach, siteId) {
    this.steepness = STEEPNESS[siteId] || USUAL_STEEPNESS;
    this.reach = reach * REACH;
    this.rim = Math.max(
      0,
      ...places.filter((p) => p.kind === 'Rival').map((p) => Math.hypot(p.x, p.y) * REACH),
    );
    this.world.ground.uReach.value = this.on ? this.reach : 0;
    this.world.ground.level(places.filter(isBuiltOn).map((place) => this.siteOf(place)));
    this.spots = places.map((place) => this.spotOf(place));
    const live = new Set();
    for (const place of places) {
      const look = lookOf(place),
        key = keyOf(place, look);
      live.add(key);
      if (look && !this.props.has(key))
        this.props.set(key, place.buildings ? this.standBase(place) : this.stand(place, look));
    }
    for (const [key, prop] of this.props) {
      if (live.has(key)) continue;
      this.group.remove(prop);
      this.props.delete(key);
    }
  }

  /** The level ground a place needs: as much as its buildings take up. */
  siteOf(place) {
    const [x, z] = this.at(place),
      [model, size] = lookOf(place),
      isCity = Boolean(place.model),
      alone = isCity ? CITY.radius : models[model].scale * size * 0.6,
      radius = place.buildings ? reachOf(basePlan(place.buildings)) : alone;
    return { x, z, radius };
  }

  spotOf(place) {
    const [x, z] = this.at(place),
      look = lookOf(place);
    return {
      id: place.id,
      isCity: Boolean(place.model),
      x,
      y: this.height(x, z),
      z,
      top: look ? Math.min(26, models[look[0]].scale * look[1] * 0.75) : 5,
    };
  }

  stand({ kind, x: chartX, y: chartY }, [model, size]) {
    const [x, z] = this.at({ x: chartX, y: chartY }),
      radius = models[model].scale * size * 0.5,
      lowest = lowestAround((px, pz) => this.height(px, pz), x, z, radius, SIX_ANGLES),
      prop = spawn(model);
    prop.scale.setScalar(size);
    prop.position.set(x, lowest + 0.1, z);
    if (kind === 'TeamDrone') prop.position.y += 9;
    prop.rotation.y = headingOf(kind, x, z);
    this.group.add(prop);
    return prop;
  }

  /** Another colony as it really is, building by building, each on its own piece of ground. */
  standBase(place) {
    const [x, z] = this.at(place),
      base = new THREE.Group();
    for (const [model, dx, dz, turn] of basePlan(place.buildings)) {
      const piece = spawn(model),
        px = x + dx,
        pz = z + dz,
        radius = models[model].scale * 0.5;
      piece.position.set(
        px,
        lowestAround((ax, az) => this.height(ax, az), px, pz, radius, SIX_ANGLES) + 0.1,
        pz,
      );
      piece.rotation.y = turn;
      base.add(piece);
    }
    this.group.add(base);
    return base;
  }

  /** Lines to colonies of ours: [{ id, share }], the share being how much of it is built. */
  showRails(lines = this.lines) {
    this.lines = lines;
    this.rails.show(lines, this.spots, {
      look: this.on ? `map${this.steepness}` : 'base',
      baseSize: this.on ? BASE_SIZE : 1,
      height: (x, z) => (this.on ? this.height(x, z) : this.world.ground.height(x, z)),
    });
  }

  /** They are there on the map, at the base, and at whichever colony somebody is looking at. */
  runTrains(dt) {
    const { rails, world } = this;
    rails.group.visible = this.on || Boolean(world.visit) || world.base.visible;
    if (rails.group.visible) rails.step(dt, this.on && world.camera.position.y > HIGH_UP);
  }

  /** Sparks and escaping air over bases that are fighting themselves. */
  showUnrest(ids) {
    this.unrest.show(ids, this.spots);
  }

  clear() {
    this.props.forEach((prop) => this.group.remove(prop));
    this.props.clear();
    this.choose(null);
  }

  /** Draws the way there. */
  choose(id) {
    this.route.show(this.find(id), (x, z) => this.height(x, z));
  }

  find(id) {
    return this.spots.find((spot) => spot.id === id);
  }

  // -------------------------------------------------- opening and looking ---
  open() {
    /** Whether a card or a list lies over the bottom of it. */
    this.isCovered = false;
    this.on = true;
    this.group.visible = true;
    this.world.ground.uReach.value = this.reach;
    this.world.ground.mesh.castShadow = true;
    this.showDetails(false);
    this.showRails();
    this.view();
  }

  close() {
    if (!this.on) return;
    this.on = false;
    this.group.visible = false;
    this.world.ground.uReach.value = 0;
    this.world.ground.mesh.castShadow = false;
    this.showDetails(true);
    this.showRails();
    this.world.home(false);
    this.world.goal.rate = 3;
  }

  /** Rocks and people are too small to be worth drawing from up here. */
  showDetails(visible) {
    for (const child of this.world.ground.group.children) if (child.isInstancedMesh) child.visible = visible;
    this.world.crew.group.visible = visible;
  }

  /** Everything within reach, north up. */
  view() {
    const { aspect, fov } = this.world.camera,
      halfAngle = Math.tan((fov * Math.PI) / 360),
      d = Math.max(210, (Math.max(this.reach, this.rim || 0) * 1.17) / (halfAngle * Math.min(aspect, 1.15)));
    // a tall screen has room for the ground, so look down on it
    const polar = aspect < 1 ? 0.6 : 0.88;
    this.world.goal = { t: new THREE.Vector3(0, 0, 0), d, polar, az: 0, rate: 2.6 };
  }

  /** Close, and in the middle: nothing is lying over the bottom of the map. */
  watch(id, isCovered = false) {
    const spot = this.find(id);
    if (spot)
      this.world.goal = {
        t: new THREE.Vector3(spot.x, 6, spot.z + (isCovered ? 14 : -9)),
        d: 78,
        polar: 1.08,
        az: 0,
        rate: 2.4,
      };
    return !!spot;
  }

  // -------------------------------------------------------- every frame ---
  step(dt) {
    this.stretchGround(dt);
    this.growBase(dt);
    this.runTrains(dt);
    if (!this.on) return;
    if (this.fog.step(dt)) this.world.ground.uSeen.value = this.fog.texture;
    this.unrest.step(dt);
    this.route.step(dt);
  }

  stretchGround(dt) {
    const scale = this.world.ground.group.scale,
      wanted = this.on ? this.steepness : 1;
    if (scale.y === wanted) return;
    scale.y += (wanted - scale.y) * Math.min(1, dt * 4);
    if (Math.abs(scale.y - wanted) < 0.01) scale.y = wanted;
    this.world.shadowsDirty = true;
  }

  growBase(dt) {
    const scale = this.world.base.scale,
      wanted = this.on ? BASE_SIZE : 1;
    if (scale.x === wanted) return;
    const size = scale.x + (wanted - scale.x) * Math.min(1, dt * 4);
    scale.setScalar(Math.abs(size - wanted) < 0.004 ? wanted : size);
    this.world.shadowsDirty = true;
  }

  /** A city is wide: anywhere on its houses counts, whatever else lies near. */
  cityUnder(x, y) {
    const { ray } = this.world.pointing.raycaster;
    this.world.pointing.rayThrough(x, y);
    const half = CITY.radius * CITY.size;
    return this.spots.find((spot) => {
      if (!spot.isCity) return false;
      this.box.min.set(spot.x - half, spot.y, spot.z - half);
      this.box.max.set(spot.x + half, spot.y + spot.top, spot.z + half);
      return ray.intersectsBox(this.box);
    });
  }

  /** The place under a finger, by its sign or by what stands on the ground there. */
  nearest(x, y) {
    const city = this.cityUnder(x, y);
    if (city) return city.id;
    let best = null,
      least = FINGER;
    for (const spot of [...this.spots, { id: 'base', x: 0, y: 0, z: 0, top: 12 }])
      for (const height of [0, spot.top]) {
        const point = this.projected.set(spot.x, spot.y + height, spot.z).project(this.world.camera);
        if (point.z >= 1) continue;
        const away = Math.hypot(((point.x + 1) / 2) * innerWidth - x, ((1 - point.y) / 2) * innerHeight - y);
        if (away >= least) continue;
        least = away;
        best = spot.id;
      }
    return best;
  }

  /** Where each place falls on the screen. */
  screen() {
    return [...this.spots, { id: 'base', x: 0, y: 0, z: 0, top: 12 }].map((spot) => {
      const point = this.projected.set(spot.x, spot.y + spot.top, spot.z).project(this.world.camera);
      return {
        id: spot.id,
        x: ((point.x + 1) / 2) * innerWidth,
        y: ((1 - point.y) / 2) * innerHeight,
        on: point.z < 1,
      };
    });
  }
}
