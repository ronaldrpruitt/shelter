// A base that is fighting itself. Nothing burns in the open on Mars, where there is no oxygen to speak of: the
// fires are inside, seen as firelight in the windows. Outside there are sparks, and air rushing out of the holes.
import * as THREE from 'three';
import { clamp } from '../maths.js';

const PIXELS = 64,
  BREACHES = 3,
  AROUND = 5; // metres from the middle to a hole

/** What there is over one base: how many, how fast each one lives (per second), and how it looks. */
const KINDS = {
  glow: { count: 5, rate: 0.35, isBright: true, colour: [2.4, 0.75, 0.2], move: moveGlow },
  air: { count: 42, rate: 0.55, isBright: false, colour: [0.93, 0.9, 0.88], move: moveAir },
  soot: { count: 6, rate: 0.14, isBright: false, colour: [0.2, 0.17, 0.15], move: moveSoot },
  spark: { count: 15, rate: 0.9, isBright: true, colour: [7, 4.6, 2], move: moveSpark },
};

/** A soft round spot; every kind is one of these, stretched and coloured. */
function paintSpot() {
  const canvas = Object.assign(document.createElement('canvas'), { width: PIXELS, height: PIXELS }),
    context = canvas.getContext('2d'),
    middle = PIXELS / 2,
    fade = context.createRadialGradient(middle, middle, 0, middle, middle, middle);
  fade.addColorStop(0, 'rgba(255,255,255,1)');
  fade.addColorStop(0.25, 'rgba(255,255,255,.55)');
  fade.addColorStop(0.6, 'rgba(255,255,255,.14)');
  fade.addColorStop(1, 'rgba(255,255,255,0)');
  context.fillStyle = fade;
  context.fillRect(0, 0, PIXELS, PIXELS);
  return new THREE.CanvasTexture(canvas);
}

const flicker = (time, seed) => 0.7 + 0.3 * Math.sin(time * 31 + seed * 7) * Math.sin(time * 17 + seed);

/** Firelight in the windows and on the ground beside them. */
function moveGlow(sprite, { spot, index, seed, time }) {
  const angle = 0.6 + index * 1.25,
    away = 3.2 + (index % 2) * 1.6;
  sprite.position.set(spot.x + Math.cos(angle) * away, spot.y + 1, spot.z + Math.sin(angle) * away);
  sprite.scale.set(5, 3, 1);
  sprite.material.opacity = 0.34 * flicker(time, seed);
}

/** Different every time round, and the same for as long as one puff lives. */
const chance = (data, salt) => {
  const mixed = Math.sin((Math.floor(data.time) + 1) * 12.9898 + data.seed * 78.233 + salt) * 43758.5453;
  return mixed - Math.floor(mixed);
};

/** Out through a hole, fast at first, then thinning away to nothing. */
function moveAir(sprite, data) {
  const { spot, angle, share } = data,
    direction = angle + (chance(data, 1) - 0.5) * 0.5,
    out = AROUND * 0.8 + (7 + chance(data, 2) * 9) * (1 - (1 - share) ** 2);
  sprite.position.set(
    spot.x + Math.cos(direction) * out,
    spot.y + 1.2 + share * (4 + chance(data, 3) * 7),
    spot.z + Math.sin(direction) * out,
  );
  sprite.scale.setScalar(1.2 + share * (6 + chance(data, 4) * 6));
  sprite.material.rotation = chance(data, 5) * 6;
  sprite.material.opacity = 0.3 * clamp(share * 9, 0, 1) * (1 - share) ** 1.3;
}

function moveSoot(sprite, { spot, angle, share }) {
  sprite.position.set(
    spot.x + Math.cos(angle) * AROUND * (1 - share) + share * 9,
    spot.y + 3 + share * 20,
    spot.z + Math.sin(angle) * AROUND * (1 - share),
  );
  sprite.scale.setScalar(3 + share * 9);
  sprite.material.opacity = 0.4 * clamp(share * 6, 0, 1) * (1 - share);
}

/** Thrown up and falling back slowly: everything weighs little here. */
function moveSpark(sprite, { spot, angle, seed, share }) {
  const direction = angle + Math.sin(seed * 5) * 0.9,
    out = AROUND * 0.8 + share * (3 + (seed % 3));
  sprite.position.set(
    spot.x + Math.cos(direction) * out,
    spot.y + 2.5 + share * 13 - share * share * 13,
    spot.z + Math.sin(direction) * out,
  );
  sprite.scale.setScalar(0.6 * (1 - share * 0.6));
  sprite.material.opacity = 1 - share;
}

export class Unrest {
  constructor(group) {
    this.group = group;
    this.sprites = [];
    this.key = '';
  }

  /** Breaks out at these places, and settles everywhere else. */
  show(ids, spots) {
    const key = ids.join(),
      isShown = this.sprites.length > 0;
    if ((this.key === key && isShown) || (!ids.length && !isShown)) return;
    this.key = key;
    this.settle();
    this.texture ??= paintSpot();
    for (const spot of spots.filter(({ id }) => ids.includes(id)))
      for (const kind of Object.values(KINDS))
        for (let index = 0; index < kind.count; index++) this.add(spot, kind, index);
  }

  settle() {
    for (const sprite of this.sprites) {
      this.group.remove(sprite);
      sprite.material.dispose();
    }
    this.sprites = [];
  }

  add(spot, kind, index) {
    const sprite = new THREE.Sprite(
      new THREE.SpriteMaterial({
        map: this.texture,
        color: new THREE.Color(...kind.colour),
        transparent: true,
        depthWrite: false,
        depthTest: !kind.isBright,
        blending: kind.isBright ? THREE.AdditiveBlending : THREE.NormalBlending,
      }),
    );
    sprite.userData = {
      spot,
      kind,
      index,
      seed: index * 1.7,
      angle: 0.6 + (index % BREACHES) * 2.3,
      time: index * 0.618, // never evenly spaced
      share: 0,
    };
    this.group.add(sprite);
    this.sprites.push(sprite);
  }

  step(dt) {
    for (const sprite of this.sprites) {
      const data = sprite.userData;
      data.time += dt * data.kind.rate;
      data.share = data.time % 1;
      data.kind.move(sprite, data);
    }
  }
}
