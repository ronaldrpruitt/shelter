// Between the screen and the ground: what is under a finger, and where a thing appears.
import * as THREE from 'three';

export class Pointing {
  constructor(world) {
    this.world = world;
    this.raycaster = new THREE.Raycaster();
    this.finger = new THREE.Vector2();
  }

  rayThrough(screenX, screenY) {
    this.finger.set((screenX / innerWidth) * 2 - 1, 1 - (screenY / innerHeight) * 2);
    this.raycaster.setFromCamera(this.finger, this.world.camera);
    return this.raycaster.ray;
  }

  /** The spot of ground under a tap, as [x, z], or null when it is on the sky. */
  floor(screenX, screenY) {
    const { origin, direction } = this.rayThrough(screenX, screenY);
    if (direction.y > -0.02) return null;
    const distance = -origin.y / direction.y;
    return [origin.x + direction.x * distance, origin.z + direction.z * distance];
  }

  /** Id of the building or wall under a tap, or null. */
  pick(screenX, screenY) {
    const { items, rampart } = this.world;
    this.rayThrough(screenX, screenY);
    const proxies = [...[...items.values()].map((item) => item.proxy), ...rampart.proxies];
    return this.raycaster.intersectObjects(proxies, false)[0]?.object.userData.id ?? null;
  }

  /** Where something appears, in pixels. `on` is false when it is behind the camera. */
  screen({ x, z }, height) {
    const point = new THREE.Vector3(x, height, z).project(this.world.camera);
    return { x: ((point.x + 1) / 2) * innerWidth, y: ((1 - point.y) / 2) * innerHeight, on: point.z < 1 };
  }
}
