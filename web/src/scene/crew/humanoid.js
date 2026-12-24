// The robot. Armour closes over its shells, a better gun replaces the last one, and its eyes burn
// brighter the more it has learned.
import * as THREE from 'three';
import { Figure } from './figure.js';
import { makeHeavyRifle, makeRifle } from './gear.js';
import { bodyGeometry, bodyMaterials } from './humanoidBody.js';
import { egg } from './sculpt.js';
import { BONE } from './skeleton.js';

const TOP_LEVEL = 5,
  CANNON = 3,
  NO_GUN = 0,
  LASER_LEVEL = 4,
  EYE_HEIGHT = 0.135, // above the neck
  EYE_FORWARD = 0.119,
  EYE_ASIDE = 0.029,
  BEAM_LENGTH = 3;

/** A calm amber to begin with, and a fierce red at the top. */
function eyeColour(level) {
  const share = level / TOP_LEVEL;
  return new THREE.Color(1.6 + 8 * share, 1.1 * (1 - share) + 0.12, 0.35 * (1 - share) + 0.08);
}

const lookOf = ({ weapon = 0, armour = 0, levels = [], jet = false }) => ({
  weapon,
  armour,
  jet,
  level: Math.max(0, ...levels),
});

export class Humanoid extends Figure {
  /** `member` is the rules' record of this robot. */
  constructor(member) {
    super();
    this.dress(member);
  }

  /** Puts on whatever it owns now. Does nothing when nothing changed. */
  dress(member) {
    const look = lookOf(member),
      key = Object.values(look).join();
    if (key === this.look) return;
    this.look = key;
    this.level = look.level;
    this.weapon = look.weapon;
    const parts = {
      armour: look.armour,
      hasCannon: look.weapon >= CANNON && !member.gun,
      hasJetpack: look.jet,
    };
    this.setBody(bodyGeometry(parts, this.unit), bodyMaterials(look.armour));
    if (!this.carried) this.setGun(this.issuedGun());
    this.setEyes(look.level);
  }

  issuedGun() {
    const { weapon } = this;
    if (weapon === NO_GUN || weapon >= CANNON) return new THREE.Group();
    return weapon === 1 ? makeRifle(false) : makeHeavyRifle();
  }

  setEyes(level) {
    const head = this.bones[BONE.head],
      size = 0.006 + level * 0.0012,
      glow = new THREE.MeshBasicMaterial({ color: eyeColour(level), fog: false });
    if (this.eyes) head.remove(this.eyes);
    this.eyes = new THREE.Group();
    this.beams = new THREE.Group();
    for (const side of [-1, 1]) {
      const eye = new THREE.Mesh(egg([0.006, size, size * 2.1], [0, 0, 0]), glow),
        beam = new THREE.Mesh(new THREE.BoxGeometry(BEAM_LENGTH, 0.009, 0.009), glow);
      eye.position.set(EYE_FORWARD - 0.02, EYE_HEIGHT, side * EYE_ASIDE);
      eye.rotation.y = -side * 0.35;
      beam.position.set(EYE_FORWARD - 0.02 + BEAM_LENGTH / 2, EYE_HEIGHT, side * EYE_ASIDE);
      this.eyes.add(eye);
      this.beams.add(beam);
    }
    this.eyes.add(this.beams);
    this.eyes.scale.setScalar(1 / this.unit);
    head.add(this.eyes);
  }

  hold(name, drop) {
    super.hold(name, drop);
    this.beams.visible = name === 'aim' && this.level >= LASER_LEVEL;
  }
}
