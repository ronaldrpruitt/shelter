// Rings drawn on the ground: round the chosen building, and rippling out where an order landed.
import * as THREE from 'three';

const PING_SECONDS = 0.7;
/** Brighter than white, so they glow. */
export const GOOD = [0.5, 3, 0.7];
const CHOSEN = [3.4, 1.5, 0.45],
  BAD_SPOT = [4, 0.4, 0.2],
  BAD_PING = [4, 0.5, 0.3];

function makeRing(inner, segments, material) {
  return new THREE.Mesh(
    new THREE.RingGeometry(inner, 1, segments).rotateX(-Math.PI / 2),
    new THREE.MeshBasicMaterial({ transparent: true, depthWrite: false, ...material }),
  );
}

export class GroundMarks {
  constructor(world) {
    this.world = world;
    this.ring = makeRing(0.94, 64, { color: new THREE.Color(...CHOSEN), opacity: 0.9 });
    this.ring.visible = false;
    this.ring.position.y = 0.2;
    world.scene.add(this.ring);
    this.ripple = null;
    this.rippleLeft = 0; // seconds
  }

  /** Round a building, or nothing. */
  choose(item) {
    this.ring.visible = !!item;
    if (item) this.drawRing(item.x, 0.16, item.z, item.size + 1, CHOSEN);
  }

  /** Round something being placed. */
  outline(x, z, size, isOk) {
    this.ring.visible = true;
    this.drawRing(x, this.world.ground.height(x, z) + 0.16, z, size + 0.4, isOk ? GOOD : BAD_SPOT);
  }

  drawRing(x, y, z, radius, colour) {
    this.ring.position.set(x, y, z);
    this.ring.scale.setScalar(radius);
    this.ring.material.color.setRGB(...colour);
  }

  /** A quick ripple where an order landed. */
  ping(x, z, isBad) {
    if (!this.ripple) {
      this.ripple = makeRing(0.8, 40);
      this.world.scene.add(this.ripple);
    }
    this.ripple.material.color.setRGB(...(isBad ? BAD_PING : GOOD));
    this.ripple.position.set(x, this.world.ground.height(x, z) + 0.15, z);
    this.rippleLeft = PING_SECONDS;
  }

  step(dt) {
    this.ring.material.opacity = 0.6 + 0.35 * Math.sin(this.world.clock * 4);
    if (!this.ripple) return;
    this.rippleLeft -= dt;
    this.ripple.visible = this.rippleLeft > 0;
    this.ripple.scale.setScalar(0.5 + (PING_SECONDS - this.rippleLeft) * 1.6);
    this.ripple.material.opacity = Math.max(0, this.rippleLeft / PING_SECONDS);
  }
}
