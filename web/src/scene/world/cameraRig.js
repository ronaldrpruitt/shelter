// Moves the camera: glides to wherever it is asked to look, and keeps the player's own moves within bounds.
import * as THREE from 'three';
import { MapControls } from 'three/addons/controls/MapControls.js';
import { clamp, lerp } from '../maths.js';

const LONGEST_GLIDE = 4, // seconds: a move that cannot finish would hold the view for ever
  EYE_LEVEL = 1.3, // metres above the ground at the lowest
  STEEPEST = 1.46,
  NARROW = 760; // pixels: on screens narrower than this, sheets cover the lower part

export class CameraRig {
  constructor(world, canvas) {
    this.world = world;
    this.camera = world.camera;
    this.controls = new MapControls(this.camera, canvas);
    Object.assign(this.controls, {
      enableDamping: true,
      dampingFactor: 0.08,
      minDistance: 12,
      maxDistance: 105,
      minPolarAngle: 0.3,
      maxPolarAngle: STEEPEST,
      zoomToCursor: true,
      screenSpacePanning: false,
    });
    this.controls.touches = { ONE: THREE.TOUCH.PAN, TWO: THREE.TOUCH.DOLLY_ROTATE };
    /** How far the picture is slid down, as a part of its height. */
    this.lens = 0;
    this.view = new THREE.Spherical();
    this.offset = new THREE.Vector3();
  }

  // ------------------------------------------------------ places to look from ---
  /** Frames the base for this screen shape: closer on wide screens, further on tall ones. */
  home(isInstant = true) {
    const { world, camera, controls } = this,
      { aspect } = camera,
      isTall = aspect < 1;
    if (!world.flight) {
      world.gestures.release();
      camera.up.set(0, 1, 0);
      if (!Number.isFinite(camera.position.x + controls.target.x)) isInstant = true;
    }
    world.goal = {
      t: new THREE.Vector3(0, 0, isTall ? 2 : 0),
      d: isTall ? Math.min(74, 29 / aspect) : 47,
      polar: isTall ? 1.3 : 1.28,
      az: -0.42,
    };
    if (isInstant) this.jump();
  }

  /** Straight to the goal. */
  jump() {
    const { t: target, d: distance, polar, az } = this.world.goal;
    this.controls.target.copy(target);
    this.camera.position.setFromSphericalCoords(distance, polar, az).add(target);
    this.world.goal = null;
    this.controls.update();
  }

  /** Arrival: a low sweep in from the hills. */
  arrive() {
    this.home(true);
    this.home(false);
    const { goal } = this.world;
    goal.rate = 1.1;
    this.camera.position.setFromSphericalCoords(goal.d * 1.35, 1.43, -1.5).add(this.controls.target);
  }

  /** Looking down on a spot, high enough to see all that a gun there would cover. */
  over(x, z) {
    const d = this.camera.aspect < 1 ? 84 : 58;
    this.world.goal = {
      t: new THREE.Vector3(x * 0.8, 0, z * 0.8 + d * 0.06),
      d,
      polar: 0.62,
      az: 0,
      rate: 3,
    };
  }

  /** Closer to a building, from the same side. It stays in the clear part of the screen, above an open sheet. */
  focus({ x, z }, isSheetOpen) {
    const { radius, phi, theta } = this.currentView(),
      d = Math.min(radius, innerWidth < innerHeight ? 44 : 34),
      lower = isSheetOpen && innerWidth < NARROW ? d * 0.3 : 0;
    this.world.goal = { t: new THREE.Vector3(x, 0, z + lower), d, polar: phi, az: theta };
  }

  /** Close enough to see who it is, and stays with them. */
  goTo(x, z) {
    const { phi, theta } = this.currentView();
    this.world.goal = {
      t: new THREE.Vector3(x, 0, z),
      d: 15,
      polar: clamp(phi, 0.8, 1.15),
      az: theta,
      follow: true,
    };
  }

  /** Where the camera is from what it looks at. */
  currentView() {
    return this.view.setFromVector3(this.offset.copy(this.camera.position).sub(this.controls.target));
  }

  // ------------------------------------------------------------ every frame ---
  step(dt) {
    const { world, controls } = this,
      { goal, flight, visit } = world;
    this.setLimits(!!goal);
    if (goal) this.glide(goal, dt);
    if (visit && !goal) this.stayNear(visit);
    else if (!flight && !visit) this.stayInBounds();
    if (!flight) {
      controls.update();
      this.stayAboveGround();
    }
    this.shiftLens();
  }

  setLimits(isGliding) {
    const { controls } = this,
      isMap = this.world.map.on;
    controls.maxDistance = isMap ? 1000 : Math.max(105, controls.getDistance());
    controls.minDistance = isMap ? 90 : 12;
    controls.maxPolarAngle = isMap && !isGliding ? 1.1 : STEEPEST;
  }

  /** Some of the way to a goal: {t: what to look at, d: distance, polar, az, rate, follow}. */
  glide(goal, dt) {
    const { controls, camera, world } = this,
      { target } = controls;
    if (!world.flight && !world.visit) this.clampToBounds(goal.t);
    goal.d = Math.max(controls.minDistance, goal.d);
    const amount = 1 - Math.exp(-dt * (goal.rate || 5)),
      view = this.currentView();
    target.lerp(goal.t, amount);
    view.radius = lerp(view.radius, goal.d, amount);
    view.phi = lerp(view.phi, goal.polar, amount);
    view.theta = lerp(view.theta, goal.az, amount);
    camera.position.setFromSpherical(view).add(target);
    if (goal.follow) return;
    goal.age = (goal.age || 0) + dt;
    const isThere = target.distanceTo(goal.t) < 0.05 && Math.abs(view.radius - goal.d) < 0.1;
    if (isThere || goal.age > LONGEST_GLIDE) world.goal = null;
  }

  /** How far the middle of the view may wander. */
  clampToBounds(point) {
    const { map, plan } = this.world,
      further = map.on ? 230 : 0,
      side = 26 + further + (map.on ? 0 : (plan.stage || 0) * 7);
    point.x = clamp(point.x, -side, side);
    point.z = clamp(point.z, -(40 + further), 38 + further);
  }

  stayInBounds() {
    const { target } = this.controls,
      { x, z } = target;
    this.clampToBounds(target);
    const movedX = target.x - x,
      movedZ = target.z - z;
    target.set(x + movedX, 0, z + movedZ);
    this.camera.position.x += movedX;
    this.camera.position.z += movedZ;
  }

  stayNear({ x, z, roam }) {
    const { target } = this.controls,
      dx = target.x - x,
      dz = target.z - z,
      away = Math.hypot(dx, dz);
    if (away > roam) {
      const back = roam / away - 1;
      target.x += dx * back;
      target.z += dz * back;
      this.camera.position.x += dx * back;
      this.camera.position.z += dz * back;
    }
    target.y = this.world.ground.height(x, z);
  }

  stayAboveGround() {
    const { position } = this.camera,
      { ground } = this.world,
      lowest = ground.height(position.x, position.z) * ground.group.scale.y + EYE_LEVEL;
    if (position.y >= lowest) return;
    position.y = lowest;
    this.camera.lookAt(this.controls.target);
  }

  // -------------------------------------------------------------- the lens ---
  /** Slides the picture up or down without tilting the camera, to clear the interface. */
  shiftLens(isInstant) {
    const wanted = this.wantedLens();
    this.lens += (wanted - this.lens) * (isInstant ? 1 : 0.06);
    if (!isInstant && Math.abs(wanted - this.lens) < 0.0005) return;
    this.camera.setViewOffset(innerWidth, innerHeight, 0, -innerHeight * this.lens, innerWidth, innerHeight);
    this.camera.updateProjectionMatrix();
  }

  /** Positive puts what is looked at lower on the screen. */
  wantedLens() {
    const { map } = this.world;
    if (map.on) return innerWidth < NARROW && map.isCovered ? -0.1 : 0;
    if (this.world.flight) return this.world.flight.isCovered && innerWidth < NARROW ? -0.2 : 0;
    return innerWidth < innerHeight ? 0.155 : 0.12;
  }
}
