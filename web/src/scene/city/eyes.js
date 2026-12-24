// Standing in the city: takes the camera, turns the head, and gives everything back at the end.
import * as THREE from 'three';
import { clamp } from '../maths.js';

const NEAR = 0.1,
  GLOW = 0.07, // so many lamps close by would lay a white haze over everything
  EASE = 4; // how quickly the head turns to something by itself, per second

export class Eyes {
  /** at: where the city is, { x, z } in metres. look: { yaw, pitch } to begin with; yaw 0 looks along +x. */
  constructor(world, at, { look, fov, limits }) {
    Object.assign(this, { world, limits });
    /** Dusk, whatever the hour is at home. */
    this.hour = 0.735;
    /** Tells the interface that nobody is flying: windows can be opened here. */
    this.isCity = true;
    this.time = 0;
    this.look = { ...look };
    /** Where the head is turning by itself, or null. */
    this.lookTo = null;
    this.group = new THREE.Group();
    this.group.position.set(at.x, world.ground.height(at.x, at.z) + 0.2, at.z);
    this.eye = new THREE.Vector3();
    this.takeView(fov);
  }

  takeView(fov) {
    const { world } = this,
      { camera, rendering } = world;
    this.usual = { fov: camera.fov, near: camera.near };
    this.usualGlow = rendering.bloom.strength;
    rendering.bloom.strength = GLOW;
    Object.assign(camera, { fov, near: NEAR });
    world.time = this.hour;
    world.controls.enabled = false;
    world.goal = null;
    world.flight = this;
    this.showOutside(false);
    world.scene.add(this.group);
    world.shiftLens(true);
    world.shadowsDirty = true;
  }

  /** The city has a floor of its own: hills would come up through it. */
  showOutside(isVisible) {
    const { base, crew, ground, map } = this.world;
    base.visible = crew.group.visible = ground.group.visible = isVisible;
    if (!isVisible) map.group.visible = map.rails.group.visible = false;
  }

  turn(yaw, pitch) {
    this.lookTo = null;
    this.look.yaw += yaw;
    this.look.pitch = clamp(this.look.pitch + pitch, ...this.limits.pitch);
    if (this.limits.yaw) this.look.yaw = clamp(this.look.yaw, ...this.limits.yaw);
  }

  /** `eye` is where the eyes are, in the city's own metres. */
  poseCamera(dt) {
    const { look, lookTo, world, eye, group } = this,
      { camera, controls } = world;
    if (lookTo) {
      const amount = 1 - Math.exp(-dt * EASE),
        round = Math.atan2(Math.sin(lookTo.yaw - look.yaw), Math.cos(lookTo.yaw - look.yaw));
      look.yaw += round * amount;
      look.pitch += (lookTo.pitch - look.pitch) * amount;
    }
    camera.up.set(0, 1, 0);
    camera.position.copy(eye).add(group.position);
    controls.target.set(group.position.x, 0, group.position.z);
    camera.lookAt(
      camera.position.x + Math.cos(look.yaw) * Math.cos(look.pitch),
      camera.position.y + Math.sin(look.pitch),
      camera.position.z + Math.sin(look.yaw) * Math.cos(look.pitch),
    );
    camera.updateMatrixWorld();
  }

  /** Where something in the city appears on the screen, in pixels. */
  onScreen({ x, y, z }) {
    const { position } = this.group;
    return this.world.screen({ x: x + position.x, z: z + position.z }, y + position.y);
  }

  /** Gives the camera back. Safe to call twice. */
  end() {
    const { world } = this;
    if (world.flight !== this) return;
    world.scene.remove(this.group);
    // what is shared with the rest of the game says so
    this.group.traverse(({ geometry, material }) => {
      if (geometry?.userData.isOwn) geometry.dispose();
      if (material?.userData?.isOwn) {
        material.map?.dispose();
        material.dispose();
      }
    });
    world.flight = null;
    Object.assign(world.camera, this.usual);
    world.rendering.bloom.strength = this.usualGlow;
    world.controls.enabled = true;
    this.showOutside(true);
    world.shadowsDirty = true;
    world.shiftLens(true);
    world.home(true);
  }
}
