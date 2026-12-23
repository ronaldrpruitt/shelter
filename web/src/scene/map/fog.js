// What has been seen, painted as soft circles on a small sheet that the ground shader reads.
import * as THREE from 'three';
import { REACH } from './places.js';

const PIXELS = 256,
  PIXELS_PER_METRE = PIXELS / 600,
  CENTRE = PIXELS / 2,
  OPENING_SECONDS = 1.6;
const OPENNESS = 3; // place in [x, z, radius, how far it has opened up, 0 to 1]

export class Fog {
  constructor() {
    this.sheet = Object.assign(document.createElement('canvas'), { width: PIXELS, height: PIXELS });
    this.context = this.sheet.getContext('2d', { willReadFrequently: true });
    this.texture = new THREE.CanvasTexture(this.sheet);
    this.texture.flipY = false;
    this.known = 0;
    this.clear();
  }

  clear() {
    this.seen = [];
    this.due = true;
  }

  /** Uncovers ground: [x, z, radius] in metres. Old ground is open at once. How many were new. */
  uncover(circles, old) {
    let added = 0;
    for (const [x, z, radius] of circles) {
      const covered = this.seen.some((c) => Math.hypot(c[0] - x, c[1] - z) + radius <= c[2] + 3);
      if (covered) continue;
      this.seen.push([x, z, radius, old ? 1 : 0]);
      added++;
    }
    if (added) this.due = true;
    return added;
  }

  /** True when the sheet was painted afresh. */
  step(dt) {
    const opening = this.open(dt);
    if (!opening && !this.due) return false;
    this.due = false;
    this.paint();
    if (!opening) this.known = this.measure();
    return true;
  }

  open(dt) {
    let opening = false;
    for (const circle of this.seen) {
      if (circle[OPENNESS] >= 1) continue;
      circle[OPENNESS] = Math.min(1, circle[OPENNESS] + dt / OPENING_SECONDS);
      opening = true;
    }
    return opening;
  }

  paint() {
    const { context } = this;
    context.globalCompositeOperation = 'source-over';
    context.fillStyle = '#000';
    context.fillRect(0, 0, PIXELS, PIXELS);
    context.globalCompositeOperation = 'lighten';
    for (const [x, z, radius, openness] of this.seen) {
      const size = radius * PIXELS_PER_METRE * 1.25 * (1 - (1 - openness) ** 3);
      if (size >= 0.5) this.circle(x * PIXELS_PER_METRE + CENTRE, z * PIXELS_PER_METRE + CENTRE, size);
    }
    this.texture.needsUpdate = true;
  }

  circle(x, y, radius) {
    const { context } = this,
      edge = context.createRadialGradient(x, y, radius * 0.55, x, y, radius);
    edge.addColorStop(0, '#fff');
    edge.addColorStop(1, '#000');
    context.fillStyle = edge;
    context.beginPath();
    context.arc(x, y, radius, 0, 6.3);
    context.fill();
  }

  /** How much of the ground out to the rim is known, 0 to 1. Every third pixel is enough to tell. */
  measure() {
    const pixels = this.context.getImageData(0, 0, PIXELS, PIXELS).data,
      rim = REACH * PIXELS_PER_METRE;
    let known = 0,
      all = 0;
    for (let y = 0; y < PIXELS; y += 3)
      for (let x = 0; x < PIXELS; x += 3) {
        if (Math.hypot(x - CENTRE, y - CENTRE) >= rim) continue;
        all++;
        if (pixels[(y * PIXELS + x) * 4] > 110) known++;
      }
    return known / all;
  }
}
