// Vehicles on the move: ours leaving and coming back, and the raiders' heading off after a fight.
import * as THREE from 'three';
import { angleBetween } from '../maths.js';
import { OUR_HOPPER, RAID_HOPPER, thrust, wake, wheelDust } from './exhaust.js';
import { DRIVE } from './layout.js';

const DRIVE_SECONDS = 9,
  FLIGHT_SECONDS = 5,
  LEAVING_SECONDS = 7;

/** The ground under the pad was made flat. */
const padLevel = () => 0;
/** Slow at both ends. */
const easeInOut = (t) => t * t * (3 - 2 * t);

export class Traffic {
  constructor(world) {
    this.world = world;
    this.road = new THREE.CatmullRomCurve3(DRIVE.map(([x, z]) => new THREE.Vector3(x, 0, z)));
    this.leavers = [];
  }

  // ----------------------------------------------------------- our own ---
  /** A vehicle leaves or comes back while the base carries on. Nobody has to watch. */
  travel(isLeaving, way, after) {
    const { world } = this,
      vehicle = world.streets.vehicles[way];
    if (!vehicle) {
      after?.();
      return;
    }
    world.trip?.done();
    vehicle.visible = true;
    const isFlying = way === 'Hopper';
    const trip = {
      progress: 0,
      seconds: isFlying ? FLIGHT_SECONDS : DRIVE_SECONDS,
      isLeaving,
      isFlying,
      vehicle,
      done: () => {
        if (world.trip === trip) world.trip = null;
        world.parked();
        after?.();
      },
    };
    world.trip = trip;
  }

  /** The vehicles were built afresh: carry on with the new one. */
  changeVehicle({ hopper, rover }) {
    const { trip } = this.world;
    if (trip) trip.vehicle = trip.isFlying ? hopper : rover;
  }

  step(dt) {
    this.stepTrip(dt);
    for (const leaver of this.leavers) this.stepLeaver(leaver, dt);
    if (this.leavers.some((leaver) => leaver.progress >= 1))
      this.leavers = this.leavers.filter((leaver) => leaver.progress < 1);
  }

  stepTrip(dt) {
    const { trip } = this.world;
    if (!trip) return;
    trip.progress = Math.min(1, trip.progress + dt / trip.seconds);
    const away = trip.isLeaving ? trip.progress : 1 - trip.progress;
    if (trip.isFlying) this.fly(trip.vehicle, away);
    else this.drive(trip, away, dt);
    this.world.shadowsDirty = true;
    if (trip.progress >= 1) trip.done();
  }

  /** `away` goes from 0, on the pad, to 1, out of sight. */
  fly({ position }, away) {
    position.y = 0.22 + away ** 2.6 * 90;
    thrust(this.world.puffs, position, padLevel, OUR_HOPPER);
  }

  drive({ vehicle, isLeaving }, away, dt) {
    const along = easeInOut(away),
      at = this.road.getPointAt(along),
      direction = this.road.getTangentAt(along),
      way = isLeaving ? 1 : -1,
      { position } = vehicle;
    position.set(at.x, this.world.ground.height(at.x, at.z) + 0.04, at.z);
    vehicle.rotation.y = Math.atan2(-direction.z * way, direction.x * way);
    if (dt && away > 0.03 && away < 0.985) wheelDust(this.world.puffs, position, direction, way);
  }

  // -------------------------------------------------------------- raiders ---
  /** Sends a vehicle off for good. out: which way is away from the base, as [x, z]. */
  leave({ model, isFlying, x, z }, out) {
    this.leavers.push({
      model,
      isFlying,
      x,
      y: model.position.y,
      z,
      out,
      heading: Math.atan2(-out[1], out[0]),
      progress: 0,
    });
  }

  stepLeaver(leaver, dt) {
    const { model, out, x, y, z } = leaver,
      { ground, puffs, scene } = this.world,
      { position, rotation } = model;
    leaver.progress += dt / LEAVING_SECONDS;
    const away = leaver.progress * leaver.progress;
    if (leaver.isFlying) {
      position.set(x + out[0] * away * 60, y + away * 60, z + out[1] * away * 60);
      thrust(puffs, position, ground.height, RAID_HOPPER);
    } else {
      position.x = x + out[0] * away * 110;
      position.z = z + out[1] * away * 110;
      position.y = ground.height(position.x, position.z);
      rotation.y += angleBetween(rotation.y, leaver.heading) * Math.min(1, dt * 2.5);
      wake(puffs, position, out);
    }
    this.world.shadowsDirty = true;
    if (leaver.progress >= 1) scene.remove(model);
  }
}
