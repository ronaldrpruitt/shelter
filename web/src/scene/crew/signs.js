// Small signs over people's heads: a shield for every guard, a battery for a robot that is charging or running
// low, a wrench for one that is being repaired, and a speech bubble for whoever is talking.
// They are drawn over the finished picture: glow and colour grading would wash them out.
import * as THREE from 'three';
import { ICON_PATHS } from '../../content/icons.js';
import { isLow, isOnDock } from './chargers.js';
import { isSpeaking } from './chats.js';
import { GUARD_ORDER } from './planner.js';

/** Height of a sign on the screen, in pixels, however near or far the person is. */
const SIZE = 15;
const CREAM = '#f3e9dc',
  OUTLINE = '#1c120d',
  // the same shape as the shield in the interface, on a grid of 24 by 24
  SHAPE = 'M12 2.500 4.500 5.500v6c0 5 3.300 8.300 7.500 10 4.200-1.700 7.500-5 7.500-10v-6z',
  GRID_MIDDLE = 12,
  OUTLINE_WIDTH = 2.4,
  TEXTURE_PIXELS = 96,
  ABOVE_FEET = 1.1, // metres
  ABOVE_FEET_IN_BATTLE = 1.25, // where the health bar is
  BATTERY_BARS = 4,
  HEALTH_BAR = 9; // pixels to leave for it

/** `paint` draws on a grid of 24 by 24. */
function drawSign(paint) {
  const canvas = document.createElement('canvas'),
    context = canvas.getContext('2d'),
    unit = TEXTURE_PIXELS / (19 + OUTLINE_WIDTH);
  canvas.width = canvas.height = TEXTURE_PIXELS;
  context.scale(unit, unit);
  context.translate(TEXTURE_PIXELS / unit / 2 - GRID_MIDDLE, OUTLINE_WIDTH / 2 - 2.5);
  context.lineJoin = context.lineCap = 'round';
  paint(context);
  const texture = new THREE.CanvasTexture(canvas);
  texture.colorSpace = THREE.SRGBColorSpace;
  return texture;
}

function paintShield(context) {
  const shape = new Path2D(SHAPE);
  context.lineWidth = OUTLINE_WIDTH;
  context.strokeStyle = OUTLINE;
  context.stroke(shape);
  context.fillStyle = CREAM;
  context.fill(shape);
}

/** Upright, with `bars` of its BATTERY_BARS lit. */
const paintBattery = (bars) => (context) => {
  context.fillStyle = OUTLINE;
  context.beginPath();
  context.roundRect(5, 2.5, 14, 19, 3);
  context.fill();
  context.fillStyle = CREAM;
  context.fillRect(9.5, 3.2, 5, 2);
  context.beginPath();
  context.roundRect(6.5, 5, 11, 15.5, 2);
  context.fill();
  context.fillStyle = OUTLINE;
  context.fillRect(7.8, 6.3, 8.4, 12.9);
  context.fillStyle = bars > 1 ? '#8fe06a' : '#ff6a3d';
  for (let i = 0; i < bars; i++) context.fillRect(8.6, 15.6 - i * 3, 6.8, 2.4);
};

function paintWrench(context) {
  const shape = new Path2D(ICON_PATHS.wrench);
  for (const [colour, width] of [
    [OUTLINE, 5.5],
    [CREAM, 2.4],
  ]) {
    context.strokeStyle = colour;
    context.lineWidth = width;
    context.stroke(shape);
  }
}

/** A speech bubble with three dots. */
function paintSpeech(context) {
  const shape = new Path2D(
    'M7 4h10a3 3 0 0 1 3 3v6a3 3 0 0 1-3 3h-4l-4 4.500V16H7a3 3 0 0 1-3-3V7a3 3 0 0 1 3-3z',
  );
  context.lineWidth = OUTLINE_WIDTH;
  context.strokeStyle = OUTLINE;
  context.stroke(shape);
  context.fillStyle = CREAM;
  context.fill(shape);
  context.fillStyle = OUTLINE;
  for (const x of [8.2, 12, 15.8]) {
    context.beginPath();
    context.arc(x, 10, 1.3, 0, 7);
    context.fill();
  }
}

const signMaterial = (paint) =>
  new THREE.SpriteMaterial({
    map: drawSign(paint),
    sizeAttenuation: false,
    depthTest: false,
    depthWrite: false,
    toneMapped: false,
    fog: false,
  });

export class Signs {
  constructor(world) {
    this.world = world;
    /** Not part of the world's own scene, so nothing here casts a shadow or can be tapped. */
    this.scene = new THREE.Scene();
    this.shield = signMaterial(paintShield);
    this.wrench = signMaterial(paintWrench);
    this.speech = signMaterial(paintSpeech);
    /** By how many bars are lit. */
    this.batteries = Array.from({ length: BATTERY_BARS + 1 }, (_, bars) => signMaterial(paintBattery(bars)));
    /** Made as they are needed, and used again. */
    this.sprites = [];
  }

  /** The sign somebody has over them, or nothing. */
  signFor(person) {
    if (!person.out || person.fallen || !person.c) return null;
    if (isOnDock(person) && person.c.infirm) return this.wrench;
    if (isSpeaking(person)) return this.speech;
    if (!person.fight && (isOnDock(person) || isLow(person)))
      return this.batteries[Math.ceil(person.battery * BATTERY_BARS)];
    return person.c.order === GUARD_ORDER ? this.shield : null;
  }

  /** People are only drawn in the base view. */
  get isBaseView() {
    const { map, visit, flight } = this.world;
    return !map.on && !visit && !flight;
  }

  /** Draws them over what is on the screen already. */
  draw() {
    if (!this.isBaseView || !this.place()) return;
    const { renderer, camera } = this.world;
    renderer.autoClear = false;
    renderer.render(this.scene, camera);
    renderer.autoClear = true;
  }

  /** Puts them where they belong and hides the rest. How many there are. */
  place() {
    const { crew, camera } = this.world,
      size = (SIZE / innerHeight) * 2 * Math.tan((camera.fov * Math.PI) / 360);
    let used = 0;
    for (const person of crew.people.values()) {
      const sign = this.signFor(person);
      if (!sign) continue;
      const sprite = (this.sprites[used++] ??= this.addSprite()),
        { x, y, z } = person.figure.position;
      sprite.visible = true;
      sprite.material = sign;
      sprite.position.set(x, y + (person.fight ? ABOVE_FEET_IN_BATTLE : ABOVE_FEET), z);
      sprite.scale.setScalar(size);
      sprite.center.set(0.5, person.fight ? -HEALTH_BAR / SIZE : 0);
    }
    for (let i = used; i < this.sprites.length; i++) this.sprites[i].visible = false;
    return used;
  }

  addSprite() {
    const sprite = new THREE.Sprite(this.shield);
    this.scene.add(sprite);
    return sprite;
  }
}
