// The painted layer round the base. Red is ground churned by wheels and feet, green is lamplight,
// blue is the shade close to a wall.
import * as THREE from 'three';
import { PAINT } from '../shared.js';

const PIXELS = 1024,
  PIXELS_PER_METRE = PIXELS / PAINT;
const toPixels = (metres) => (metres + PAINT / 2) * PIXELS_PER_METRE;

export class GroundPainter {
  constructor() {
    this.canvas = Object.assign(document.createElement('canvas'), { width: PIXELS, height: PIXELS });
    this.texture = new THREE.CanvasTexture(this.canvas);
  }

  /** pads: scuffed ground {x,z,r}; lights: {x,z,r,p}; paths: [x,z] points driven on by wheels; cables likewise. */
  paint({ pads, lights, paths, cables }) {
    const context = (this.context = this.canvas.getContext('2d'));
    context.globalCompositeOperation = 'source-over';
    context.fillStyle = '#000';
    context.fillRect(0, 0, PIXELS, PIXELS);
    context.globalCompositeOperation = 'lighter';
    for (const pad of pads) this.pad(pad);
    for (const light of lights) this.spot(light.x, light.z, light.r, `rgb(0,${light.p || 200},0)`, 0.02);
    context.lineCap = context.lineJoin = 'round';
    for (const path of paths) this.track(path);
    this.pen('rgb(255,0,0)', 0.13);
    for (const cable of cables) this.line(cable, 0);
    this.texture.needsUpdate = true;
  }

  pad({ x, z, r, solid }) {
    this.spot(x, z, r, 'rgb(150,0,0)', 0.55);
    if (solid) this.spot(x, z, solid + 1.5, 'rgb(0,0,255)', 0.62);
  }

  /** A round patch that fades out from `core`, a fraction of its radius. */
  spot(x, z, radius, colour, core) {
    const context = this.context,
      size = radius * PIXELS_PER_METRE,
      fade = context.createRadialGradient(
        toPixels(x),
        toPixels(z),
        size * core,
        toPixels(x),
        toPixels(z),
        size,
      );
    fade.addColorStop(0, colour);
    fade.addColorStop(1, '#000');
    context.fillStyle = fade;
    context.fillRect(
      toPixels(x - radius),
      toPixels(z - radius),
      radius * 2 * PIXELS_PER_METRE,
      radius * 2 * PIXELS_PER_METRE,
    );
  }

  /** Two wheel ruts along a smooth curve. */
  track(path) {
    const curve = new THREE.CatmullRomCurve3(path.map(([x, z]) => new THREE.Vector3(x, 0, z))),
      points = curve.getPoints(60).map((point) => [point.x, point.z]);
    this.pen('rgb(34,0,0)', 2.6);
    this.line(points, 0);
    this.pen('rgb(120,0,0)', 0.34);
    this.line(points, 0.78);
    this.line(points, -0.78);
  }

  pen(colour, metresWide) {
    this.context.strokeStyle = colour;
    this.context.lineWidth = metresWide * PIXELS_PER_METRE;
  }

  /** A line through the points, or running alongside them `offset` metres to one side. */
  line(points, offset) {
    this.context.beginPath();
    points.forEach(([x, z], i) => {
      const [beforeX, beforeZ] = points[Math.max(0, i - 1)],
        [afterX, afterZ] = points[Math.min(points.length - 1, i + 1)],
        length = Math.hypot(afterX - beforeX, afterZ - beforeZ) || 1,
        px = toPixels(x - ((afterZ - beforeZ) / length) * offset),
        pz = toPixels(z + ((afterX - beforeX) / length) * offset);
      if (i) this.context.lineTo(px, pz);
      else this.context.moveTo(px, pz);
    });
    this.context.stroke();
  }
}
