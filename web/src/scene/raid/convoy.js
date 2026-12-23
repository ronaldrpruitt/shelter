// The raiders' vehicles: they drive in, stop, let everybody out, and leave when it is over.
import { spawn } from '../models/spawn.js';
import { RAID_HOPPER, thrust, wake } from '../world/exhaust.js';

const SEATS = 5, // raiders to a vehicle
  ARRIVAL_SECONDS = 5.2,
  DRIVE_IN = 74, // metres covered on the way in
  FLY_IN = 46,
  FLY_HEIGHT = 42,
  AXLE = 1.6; // metres from the middle of a rover to its axles

export class Convoy {
  /** x, z: the middle of the raiders. One rover for every five, and a hopper as well when they are many. */
  constructor(world, x, z, raiders) {
    this.world = world;
    this.time = 0;
    const distance = Math.hypot(x, z);
    /** Which way is out from the base. */
    this.out = [x / distance, z / distance];
    this.vehicles = [];
    const count = Math.ceil(raiders.length / SEATS);
    for (let i = 0; i < count; i++) {
      const isFlying = i === 0 && raiders.length > SEATS;
      this.addVehicle(isFlying, distance + 4, (i - (count - 1) / 2) * 6.5);
    }
    raiders.forEach((raider, i) => this.seat(raider, i));
  }

  get hasHopper() {
    return this.vehicles.some((vehicle) => vehicle.isFlying);
  }

  addVehicle(isFlying, distance, aside) {
    const [outX, outZ] = this.out,
      model = spawn(isFlying ? 'RaidHopper' : 'RaidRover');
    this.world.scene.add(model);
    this.vehicles.push({
      model,
      isFlying,
      x: outX * distance + -outZ * aside,
      z: outZ * distance + outX * aside,
      heading: Math.atan2(outZ, -outX),
    });
  }

  /** Where a raider climbs out, on alternate sides of the vehicle, and how long after it stops. */
  seat(raider, i) {
    const [outX, outZ] = this.out,
      vehicle = this.vehicles[i % this.vehicles.length],
      turn = Math.floor(i / this.vehicles.length),
      side = turn % 2 ? 1 : -1,
      row = turn >> 1;
    raider.p.figure.visible = false;
    raider.seat = [
      vehicle.x + -outZ * side * 1.7 - outX * row * 1.1,
      vehicle.z + outX * side * 1.7 - outZ * row * 1.1,
    ];
    raider.wait = 0.4 + turn * 0.45;
  }

  /** True while they are still on the move. */
  driveIn(dt) {
    this.time += dt;
    const progress = Math.min(1, this.time / ARRIVAL_SECONDS),
      left = 1 - (1 - (1 - progress) ** 2);
    for (const vehicle of this.vehicles) {
      if (vehicle.isFlying) this.descend(vehicle, left, progress < 1);
      else this.drive(vehicle, left, progress < 0.97);
    }
    this.world.shadowsDirty = true;
    return progress < 1;
  }

  /** `left` goes from 1, the far end of the way in, to 0, where it stops. */
  descend({ model, x, z, heading }, left, isMoving) {
    const [outX, outZ] = this.out,
      { ground, puffs } = this.world;
    model.position.set(
      x + outX * left * FLY_IN,
      ground.height(x, z) + left * FLY_HEIGHT,
      z + outZ * left * FLY_IN,
    );
    if (isMoving) thrust(puffs, model.position, ground.height, RAID_HOPPER);
    model.rotation.y = heading;
  }

  drive(vehicle, left, isMoving) {
    const [outX, outZ] = this.out,
      { ground, puffs } = this.world,
      { model } = vehicle,
      x = vehicle.x + outX * left * DRIVE_IN,
      z = vehicle.z + outZ * left * DRIVE_IN,
      heightAhead = (distance) => ground.height(x - outX * distance, z - outZ * distance);
    model.position.set(x, ground.height(x, z) + 0.02, z);
    model.rotation.set(0, vehicle.heading, 0);
    model.rotateZ(Math.atan2(heightAhead(AXLE) - heightAhead(-AXLE), AXLE * 2));
    if (isMoving) wake(puffs, model.position, [-outX, -outZ]);
  }

  /** Whoever is left climbs back in and they go. */
  depart() {
    for (const vehicle of this.vehicles) this.world.traffic.leave(vehicle, this.out);
  }

  remove() {
    for (const { model } of this.vehicles) this.world.scene.remove(model);
  }
}
