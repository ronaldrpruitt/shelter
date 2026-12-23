// The camera of a drone in flight: over its shoulder, or through its own lens.
import * as THREE from 'three';

const FIELD_OF_VIEW = 58;

export class ChaseCamera {
  constructor(world, flight) {
    this.camera = world.camera;
    this.usualFieldOfView = this.camera.fov;
    this.camera.fov = FIELD_OF_VIEW;
    const { x, y, z, h } = flight;
    this.position = new THREE.Vector3(x - Math.cos(h) * 12, y + 5, z - Math.sin(h) * 12);
    this.look = new THREE.Vector3(x, y, z);
    this.wantedPosition = new THREE.Vector3();
    this.wantedLook = new THREE.Vector3();
  }

  step(flight, height, dt) {
    if (flight.first) this.ride(flight);
    else this.follow(flight, height, 1 - Math.exp(-dt * 6));
    this.camera.position.copy(this.position);
    this.camera.lookAt(this.look);
  }

  /** On the nose, leaning into the turns. */
  ride({ x, y, z, h, roll }) {
    const cos = Math.cos(h),
      sin = Math.sin(h);
    this.position.set(x + cos * 0.6, y + 0.1, z + sin * 0.6);
    this.look.set(x + cos * 24, y - 4.5, z + sin * 24);
    this.camera.up.set(-sin * -roll * 0.25, 1, cos * -roll * 0.25).normalize();
  }

  /** Behind and above, never inside a hill. */
  follow({ x, y, z, h }, height, ease) {
    const cos = Math.cos(h),
      sin = Math.sin(h),
      wanted = this.wantedPosition.set(x - cos * 8.5, y + 3, z - sin * 8.5);
    wanted.y = Math.max(wanted.y, height(wanted.x, wanted.z) + 1.6);
    this.camera.up.set(0, 1, 0);
    this.position.lerp(wanted, ease);
    this.look.lerp(this.wantedLook.set(x + cos * 9, y - 0.6, z + sin * 9), Math.min(1, ease * 1.4));
  }

  release() {
    this.camera.up.set(0, 1, 0);
    this.camera.fov = this.usualFieldOfView;
  }
}
