// The light of the day: where the sun is, what colour everything is, and how a storm or the map changes it.
import * as THREE from 'three';
import { air } from '../air.js';
import { lerp } from '../maths.js';
import { shared } from '../shared.js';

const hour = (at, sun, sunPower, sky, skyPower, bounce, zenith, horizon, halo, lamps, night) => ({
  at, // time of day, 0 to 1
  sun: new THREE.Color(sun),
  sunPower,
  sky: new THREE.Color(sky),
  skyPower,
  bounce: new THREE.Color(bounce), // light thrown back up by the ground
  zenith: new THREE.Color(zenith),
  horizon: new THREE.Color(horizon),
  halo: new THREE.Color(halo), // round the sun
  lamps,
  night,
});
const DAWN = ['#ff9e68', 1.5, '#8d8494', 0.5, '#5e4032', '#4b3f44', '#b48a6a', '#ffc79a', 3.0, 0.3];
const HOURS = [
  hour(0.0, ...DAWN),
  hour(0.09, '#ffcfa6', 4.4, '#b5a59a', 0.55, '#7a5642', '#86695a', '#cfa582', '#ffd9b4', 1.0, 0),
  hour(0.3, '#fff0dc', 6.4, '#b9aca6', 0.5, '#8a6249', '#9a7a64', '#d9b492', '#ffe9cc', 0.35, 0),
  hour(0.52, '#ffe2c2', 6.0, '#c4ad9b', 0.58, '#855c45', '#917060', '#d3ab88', '#ffe2c4', 0.5, 0),
  hour(0.64, '#ffb27c', 4.4, '#a392a0', 0.52, '#6a4636', '#5d4a50', '#c0906c', '#d8dcf4', 1.8, 0),
  hour(0.72, '#ff9058', 1.8, '#6f6c92', 0.48, '#45302b', '#2a2836', '#86624f', '#9dbcf6', 3.6, 0.35),
  hour(0.79, '#8ea6dc', 0.6, '#3f4a70', 0.5, '#241b1e', '#08080f', '#231e2a', '#2c3a62', 4.2, 1),
  hour(0.93, '#8ea6dc', 0.6, '#3f4a70', 0.5, '#241b1e', '#08080f', '#231e2a', '#1a2236', 4.2, 1),
  hour(1.0, ...DAWN),
];
const MAP_TIME = 0.2, // the map is always looked at in the morning
  SUNSET = 0.745,
  MOONRISE = 0.765,
  MOONSET = 0.965,
  STORM_COLOUR = new THREE.Color('#b0703f');
/** How far the sun's shadows reach from the middle of the view, in metres. */
const BASE_SHADOWS = 42;

export class Daylight {
  constructor(world) {
    this.world = world;
    const { scene } = world;
    this.sun = new THREE.DirectionalLight(0xffffff, 3);
    this.sun.castShadow = true;
    this.sun.shadow.mapSize.set(2048, 2048);
    this.sun.shadow.normalBias = 0.05;
    this.sun.shadow.bias = -0.0004;
    this.sky = new THREE.HemisphereLight(0xffffff, 0x884422, 1);
    this.setShadowReach(BASE_SHADOWS, 230);
    scene.add(this.sun, this.sun.target, this.sky);
    this.stormColour = new THREE.Color();
  }

  setShadowReach(reach, far) {
    const { camera } = this.sun.shadow;
    Object.assign(camera, { left: -reach, right: reach, top: reach, bottom: -reach, near: 5, far });
  }

  step() {
    const isMap = this.world.map.on,
      time = isMap ? MAP_TIME : this.world.time,
      storm = isMap ? 0 : this.world.storm,
      isMoon = time > MOONRISE && time < MOONSET;
    this.findHour(time);
    const night = this.number('night');
    this.lightScene(isMap, storm);
    this.lightAir(isMap, storm, night, isMoon);
    this.world.puffs.mat.uniforms.uLit.value = lerp(1, 0.2, night);
    this.fitShadows(isMap);
    this.placeSun(isMap, isMoon, Math.min(1, time / SUNSET));
  }

  /** Finds the two hours the time is between, and how far from one to the other. */
  findHour(time) {
    let i = 0;
    while (HOURS[i + 1].at < time) i++;
    this.before = HOURS[i];
    this.after = HOURS[i + 1];
    this.part = (time - this.before.at) / (this.after.at - this.before.at);
  }
  number(name) {
    return lerp(this.before[name], this.after[name], this.part);
  }
  blend(colour, name) {
    return colour.lerpColors(this.before[name], this.after[name], this.part);
  }

  lightScene(isMap, storm) {
    const { sun, sky, world } = this;
    this.blend(sun.color, 'sun');
    this.blend(sky.color, 'sky');
    this.blend(sky.groundColor, 'bounce');
    sun.intensity = isMap ? 8.4 : this.number('sunPower') * (1 - storm * 0.78);
    sky.intensity = isMap ? 0.3 : this.number('skyPower') * (1 + storm * 0.3);
    world.scene.environmentIntensity = Math.min(0.42, 0.07 + sun.intensity * 0.08);
    shared.uGlow.value = this.number('lamps') * (1 + storm * 0.5);
  }

  lightAir(isMap, storm, night, isMoon) {
    const { scene, camera, dust } = this.world,
      horizon = air.uHor.value,
      clearHaze = Math.min(0.00145, 0.45 / Math.max(300, camera.position.y * 2));
    this.blend(air.uZen.value, 'zenith');
    this.blend(horizon, 'horizon');
    this.blend(air.uHalo.value, 'halo').multiplyScalar(1 - storm * 0.8);
    if (storm) {
      this.stormColour.copy(STORM_COLOUR).multiplyScalar(lerp(1, 0.16, night));
      horizon.lerp(this.stormColour, storm * 0.85);
      air.uZen.value.lerp(this.stormColour, storm * 0.8);
    }
    air.uNight.value = night * (1 - storm);
    air.uDay.value = isMoon ? 0 : 1 - storm;
    air.uFog.value = isMap ? 0.00036 : clearHaze + storm * 0.013;
    scene.fog.color.copy(horizon);
    scene.fog.density = 0.0016 + storm * 0.009;
    dust.tint(horizon);
  }

  /** The map needs shadows as far as its edge. */
  fitShadows(isMap) {
    const reach = isMap ? this.world.map.reach + 50 : BASE_SHADOWS;
    if (this.sun.shadow.camera.right === reach) return;
    this.setShadowReach(reach, isMap ? 1100 : 230);
    this.sun.shadow.camera.updateProjectionMatrix();
    this.sun.shadow.normalBias = isMap ? 0.6 : 0.05;
    this.world.shadowsDirty = true;
  }

  /** The sun stays off to the right so everything is modelled by raking light, then sets behind the hills. */
  placeSun(isMap, isMoon, dayGone) {
    const azimuth = isMoon ? -0.9 : 1.12 + 1.45 * dayGone ** 3,
      climb = isMap ? 0.42 : 0.09 + Math.sin(dayGone * Math.PI) ** 0.8 * 0.5,
      elevation = isMoon ? 0.7 : climb - dayGone * 0.05,
      direction = air.uSunDir.value
        .set(
          Math.sin(azimuth) * Math.cos(elevation),
          Math.sin(elevation),
          Math.cos(azimuth) * Math.cos(elevation),
        )
        .normalize(),
      { target: middle } = this.world.controls,
      { sun } = this;
    // moves in steps, or the edges of the shadows would crawl
    sun.target.position.set(
      Math.round(middle.x / 3) * 3,
      0,
      Math.round((middle.z - (this.world.flight ? 0 : 5)) / 3) * 3,
    );
    sun.position.copy(sun.target.position).addScaledVector(direction, isMap ? 550 : 110);
  }
}
