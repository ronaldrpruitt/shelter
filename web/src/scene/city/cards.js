// The cards: drawn once each, dealt from the shoe, turned over, and swept away.
import * as THREE from 'three';

const WIDE = 0.105, // metres: bigger than life, to be read on a phone
  HIGH = 0.152,
  PIXELS = { wide: 176, high: 256 },
  RANKS = ['A', '2', '3', '4', '5', '6', '7', '8', '9', '10', 'J', 'Q', 'K'],
  SUITS = ['♠', '♥', '♦', '♣'],
  FONT = '"Avenir Next", "Segoe UI", Roboto, sans-serif',
  FLIGHT = 0.34; // seconds from the shoe to its place
export const BETWEEN = 0.2; // seconds between two cards

const shape = new THREE.PlaneGeometry(WIDE, HIGH),
  faces = new Map();

function draw(paint) {
  const canvas = Object.assign(document.createElement('canvas'), { width: PIXELS.wide, height: PIXELS.high }),
    context = canvas.getContext('2d');
  context.beginPath();
  context.roundRect(2, 2, PIXELS.wide - 4, PIXELS.high - 4, 16);
  context.clip();
  paint(context);
  const texture = new THREE.CanvasTexture(canvas);
  texture.colorSpace = THREE.SRGBColorSpace;
  texture.anisotropy = 8;
  return new THREE.MeshStandardMaterial({ map: texture, alphaTest: 0.5, roughness: 0.55 });
}

const front = (card) => (context) => {
  const suit = Math.floor(card / 13),
    isRed = suit === 1 || suit === 2;
  context.fillStyle = '#f6f1e6';
  context.fillRect(0, 0, PIXELS.wide, PIXELS.high);
  Object.assign(context, { fillStyle: isRed ? '#c5281f' : '#1c1d22', textAlign: 'center' });
  context.font = `700 78px ${FONT}`;
  context.fillText(RANKS[card % 13], 52, 78, 84);
  context.font = `52px ${FONT}`;
  context.fillText(SUITS[suit], 50, 130);
  context.font = `118px ${FONT}`;
  context.fillText(SUITS[suit], 116, 232);
};

function back(context) {
  context.fillStyle = '#e9e3d6';
  context.fillRect(0, 0, PIXELS.wide, PIXELS.high);
  context.fillStyle = '#9c3a1c';
  context.fillRect(12, 12, PIXELS.wide - 24, PIXELS.high - 24);
  context.strokeStyle = '#e9b98a';
  context.lineWidth = 3;
  for (let radius = 14; radius < 74; radius += 14) {
    context.beginPath();
    context.arc(PIXELS.wide / 2, PIXELS.high / 2, radius, 0, 7);
    context.stroke();
  }
}

/** `card` is 0 to 51, or null for one that lies face down. */
function materialOf(card) {
  if (!faces.has(card)) faces.set(card, draw(card == null ? back : front(card)));
  return faces.get(card);
}

/** One card on its way to a place on the table, or lying there. */
export class Card {
  constructor(group, card, { from, to, delay }) {
    this.group = group;
    this.card = card;
    this.from = from;
    this.wait = delay;
    this.age = 0;
    this.mesh = new THREE.Mesh(shape, materialOf(null));
    this.mesh.castShadow = true;
    this.mesh.visible = false;
    this.mesh.rotation.order = 'YXZ';
    group.add(this.mesh);
    this.moveTo(to);
  }

  /** to: { x, y, z, tilt, size }. Whatever lies there already only slides over. */
  moveTo(to) {
    if (this.age >= FLIGHT) {
      this.from = { ...this.to };
      this.age = FLIGHT * 0.4;
    }
    this.to = to;
  }

  turnUp(card, delay) {
    this.card = card;
    this.wait = delay;
    this.age = 0;
    this.from = { ...this.to };
  }

  get isMoving() {
    return this.age < FLIGHT;
  }

  /** Answers true at the moment it leaves the shoe. */
  step(dt) {
    if (this.wait > 0) {
      this.wait -= dt;
      return false;
    }
    if (!this.isMoving) return false;
    const isFirst = this.age === 0,
      { mesh, from, to } = this;
    this.age = Math.min(FLIGHT, this.age + dt);
    const t = this.age / FLIGHT,
      eased = 1 - (1 - t) ** 3,
      between = (axis) => from[axis] + (to[axis] - from[axis]) * eased;
    mesh.visible = true;
    mesh.position.set(between('x'), between('y') + Math.sin(t * Math.PI) * 0.07, between('z'));
    mesh.rotation.set(-Math.PI / 2 + to.tilt * eased, 0, 0);
    mesh.scale.setScalar(to.size);
    // turned over half way
    const isUp = this.card != null && t > 0.5;
    if (this.card != null) mesh.scale.x *= Math.max(0.05, Math.abs(Math.cos(t * Math.PI)));
    mesh.material = materialOf(isUp ? this.card : null);
    return isFirst;
  }

  remove() {
    this.group.remove(this.mesh);
  }
}
