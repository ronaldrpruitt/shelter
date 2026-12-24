// The colony as a place: buildings, walkways, people, weather, light and camera.
// World holds what they share and passes each request on to the part that deals with it.
import * as THREE from 'three';
import { air } from './air.js';
import { Crew } from './crew.js';
import { Cover, Rampart } from './defence.js';
import { Ground } from './ground.js';
import { MapView } from './map.js';
import { initMaterials } from './models.js';
import { mats } from './models/materials.js';
import { detailTexture } from './noise.js';
import { shared } from './shared.js';
import { beamMaterial, makeSky, Puffs } from './sky.js';
import { AirborneDust } from './world/airborneDust.js';
import { Ambient } from './world/ambient.js';
import { Arrival } from './world/arrival.js';
import { Buildings, parksEarned, plannedBuildings } from './world/buildings.js';
import { CameraRig } from './world/cameraRig.js';
import { Daylight } from './world/daylight.js';
import { Drones } from './world/drones.js';
import { makeEnvironment } from './world/environment.js';
import { Gestures } from './world/gestures.js';
import { GroundMarks } from './world/groundMarks.js';
import { Planning } from './world/planning.js';
import { Pointing } from './world/pointing.js';
import { makeRenderer, Rendering } from './world/rendering.js';
import { ShieldDome } from './world/shieldDome.js';
import { Siren } from './world/siren.js';
import { SitePlan } from './world/sitePlan.js';
import { Streets } from './world/streets.js';
import { Traffic } from './world/traffic.js';

const PLAIN_GLASS = 0xbfe3dc,
  GOLD_GLASS = 0xe8c98a, // coated against radiation, once somebody has worked out how
  GOLD_GLASS_SCIENCE = 3,
  LANDER_TIER = 2;
const isAway = (member) => /Deployment|Mission|Captive|Outpost/.test(member.doing);

/** Where the next raid would come from, as an angle, or undefined when nobody means us harm. */
const nextThreat = (rivals) =>
  rivals.filter((r) => !r.beaten).sort((a, b) => (a.raidIn ?? 99) - (b.raidIn ?? 99))[0]?.angle;

/** Frost starts to show below this many degrees, and covers what it can this much further down. */
const FROST_FROM = -68,
  FROST_OVER = 20;

export class World {
  constructor(canvas) {
    /** Where each building stands, by id. Kept in the save. See SitePlan. */
    this.slots = {};
    /** Buildings by id. */
    this.items = new Map();
    /** Time of day, 0 to 1. */
    this.time = 0.16;
    /** Seconds since the game was opened. */
    this.clock = 0;
    /** How bad the storm is, 0 to 1, and how bad it is getting. */
    this.storm = 0;
    this.stormGoal = 0;
    this.renderer = makeRenderer(canvas);
    this.camera = new THREE.PerspectiveCamera(40, 1, 1, 1600);
    this.makeScene();
    this.rig = new CameraRig(this, canvas);
    this.controls = this.rig.controls;
    this.pointing = new Pointing(this);
    this.crew = new Crew(this);
    this.map = new MapView(this);
    this.rampart = new Rampart(this);
    this.cover = new Cover(this);
    this.dust = new AirborneDust(this.scene);
    this.marks = new GroundMarks(this);
    this.addParts();
    this.rendering = new Rendering(this);
    this.rendering.resize();
    addEventListener('resize', () => this.rendering.resize());
    this.gestures = new Gestures(this, canvas);
  }

  makeScene() {
    const detail = detailTexture();
    initMaterials(detail);
    this.scene = new THREE.Scene();
    this.scene.fog = new THREE.FogExp2(0xd9aa80, 0.002);
    this.scene.environment = makeEnvironment(this.renderer);
    this.dome = makeSky(detail);
    this.scene.add(this.dome);
    this.puffs = new Puffs(this.scene);
    this.beams = beamMaterial(shared);
    this.ground = new Ground(this.scene);
    /** Everything that stands at the main base. */
    this.base = new THREE.Group();
    this.scene.add(this.base);
    this.daylight = new Daylight(this);
  }

  addParts() {
    this.plan = new SitePlan(this);
    this.buildings = new Buildings(this);
    this.streets = new Streets(this);
    this.shield = new ShieldDome(this.base);
    this.siren = new Siren(this);
    this.planning = new Planning(this);
    this.traffic = new Traffic(this);
    this.drones = new Drones(this);
    this.ambient = new Ambient(this);
    this.arrival = new Arrival(this);
  }

  // -------------------------------------------------- matching the simulation ---
  /** Makes the scene match the simulation. Only rebuilds what changed. */
  sync(state) {
    this.threat = nextThreat(state.rivals);
    const isRebuilt = this.syncBuildings(state),
      hasLander = state.vehicle.tier >= LANDER_TIER;
    this.shield.show(!!state.science?.shield);
    mats.glass.color.setHex(state.science?.known.includes(GOLD_GLASS_SCIENCE) ? GOLD_GLASS : PLAIN_GLASS);
    this.guests = state.guests;
    if (isRebuilt || hasLander !== this.lander) {
      this.lander = hasLander;
      this.dress();
    }
    this.drones.home = state.drones.ready;
    this.shadowsDirty = true;
    shared.uDust.value = state.dust;
    shared.uFrost.value = Math.max(0, Math.min(1, (FROST_FROM - state.weather.temp) / FROST_OVER));
    this.stormGoal = state.weather.storm ? 0.35 + 0.65 * state.weather.intensity : 0;
    this.crew.sync(state, new Set(state.crew.filter(isAway).map((member) => member.id)));
  }

  /** True when the walkways and everything else between the buildings have to be laid again. */
  syncBuildings(state) {
    const { buildings, wall } = plannedBuildings(state),
      isChanged = this.buildings.sync(buildings),
      parks = parksEarned(state.modules),
      hasNewParks = parks !== this.streets.parks,
      isWider = this.plan.spread();
    this.streets.parks = parks;
    // tells the player that the wall was moved out
    if (isWider && wall && wall.progress == null) this.moved = true;
    const isWallChanged = this.rampart.sync(wall);
    return isChanged || hasNewParks || isWallChanged;
  }

  /** Everything that follows from where the buildings are: walkways, lamps, tracks. */
  dress() {
    this.streets.lay();
    this.traffic.changeVehicle(this.streets);
    this.parked();
    this.survey();
  }

  survey() {
    this.crew.survey([...this.items.values()], [...this.streets.obstacles, ...this.rampart.solid]);
  }

  /** Shuts the gate for a raid, opens it after, and knocks out whatever has been cut through. */
  fence(isShut, hole) {
    const { rampart } = this;
    rampart.shut = isShut;
    if (hole != null) rampart.holes.add(hole);
    if (!rampart.sync(rampart.wall)) return;
    this.survey();
    this.shadowsDirty = true;
  }

  // --------------------------------------------------------------- the camera ---
  /** Frames the whole base. */
  home(isInstant) {
    this.rig.home(isInstant);
  }
  /** Looks down on a spot. */
  over(x, z) {
    this.rig.over(x, z);
  }
  /** Sweeps in from the hills. */
  arrive() {
    this.rig.arrive();
  }
  /** Closer to a building. */
  focus(id, isSheetOpen = true) {
    const item = this.items.get(id);
    if (item) this.rig.focus(item, isSheetOpen);
  }
  /** Close to somebody. */
  goTo(x, z) {
    this.rig.goTo(x, z);
  }
  shiftLens(isInstant) {
    this.rig.shiftLens(isInstant);
  }
  /** Sets how thick the haze is, and returns how thick it was. */
  uFog(thickness) {
    const before = air.uFog.value;
    air.uFog.value = thickness;
    return before;
  }

  // ------------------------------------------------------- pointing and choosing ---
  floor(screenX, screenY) {
    return this.pointing.floor(screenX, screenY);
  }
  pick(screenX, screenY) {
    return this.pointing.pick(screenX, screenY);
  }
  screen(spot, height = 3.4) {
    return this.pointing.screen(spot, height);
  }
  /** Rings a building, or nothing. */
  select(id) {
    if (this.ghost) return;
    this.marks.choose(this.items.get(id));
  }
  ping(x, z, isBad) {
    this.marks.ping(x, z, isBad);
  }
  /** Shows the ground covered by a building being looked at, or by the one being placed. */
  coverage(state, id) {
    this.planning.showCoverage(state, id);
  }
  /** Hides a building while it is being moved. Null puts it back where it was. */
  lift(id) {
    const show = (isVisible) => {
      const item = this.items.get(this.plan.lifted);
      if (item) item.group.visible = isVisible;
    };
    show(true);
    this.plan.lifted = id;
    show(false);
    this.shadowsDirty = true;
  }
  /** The building in the player's hand. */
  hold(kind, range, tier) {
    this.planning.hold(kind, range, tier);
  }
  moveGhost(x, z, slot) {
    this.planning.move(x, z, slot);
  }

  // ----------------------------------------------------------- comings and goings ---
  /** Somebody leaves or comes back in the rover or the hopper, or on foot. `after` is called once it has. */
  travel(isLeaving, way, after) {
    this.traffic.travel(isLeaving, way, after);
  }
  /** Shows each vehicle only when it is really here. */
  parked() {
    for (const [way, vehicle] of Object.entries(this.streets.vehicles))
      if (vehicle && this.trip?.vehicle !== vehicle) vehicle.visible = !this.gone?.has(way);
  }
  /** A ship full of settlers coming down over the hills. */
  newcomer() {
    this.arrival.begin();
  }
  /** Something from Earth burning in over the hills. */
  meteor() {
    this.ambient.dropMeteor();
  }

  // --------------------------------------------------------------- every frame ---
  frame(dt) {
    this.clock += dt;
    this.storm += (this.stormGoal - this.storm) * Math.min(1, dt * 0.8);
    shared.uClock.value = this.clock;
    this.dome.material.uniforms.uT.value = this.clock;
    this.dust.step(this.clock, this.storm, this.controls.target);
    this.map.step(dt);
    this.rig.step(dt);
    this.ambient.step(dt);
    this.drones.step(dt);
    this.ambient.stepMeteor(dt);
    this.arrival.step(dt);
    this.puffs.step(dt);
    this.gestures.step();
    if (this.visit) this.visit.step(dt);
    else this.crew.step(dt);
    this.traffic.step(dt);
    this.siren.step(dt);
    this.daylight.step();
    this.marks.step(dt);
    this.buildings.step(this.clock);
    this.rendering.draw(dt);
  }
}
