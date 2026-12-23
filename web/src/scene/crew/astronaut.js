// Somebody in a pressure suit.
import { mats } from '../models/materials.js';
import { Figure } from './figure.js';
import { makeRifle } from './gear.js';
import { dyeSuit, rigSuit } from './skeleton.js';

let suit = null,
  enemySuit = null;
const RED = [0.52, 0.16, 0.13],
  suits = {}; // by colony

export class Astronaut extends Figure {
  constructor(size, enemy = false) {
    super(size);
    suit ??= rigSuit();
    if (enemy) enemySuit ??= dyeSuit(suit, RED);
    this.setBody(enemy ? enemySuit : suit, mats.live);
    this.setGun(makeRifle(enemy));
  }

  /** Dressed in the colours of another colony. */
  wear(name, colour) {
    this.setBody((suits[name] ??= dyeSuit(suit, colour)), mats.live);
    return this;
  }
}
