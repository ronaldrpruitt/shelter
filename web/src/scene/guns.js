// Guns to collect, built from what their page says about them. The same model hangs on the wall, is carried round the
// base and is in your hands in a shootout.
import * as THREE from 'three';
import { GUNS } from '../content/guns.js';
import { FAMILY_SHAPES } from './guns/families.js';
import { fuse } from './shootout/gun-parts.js';

const plainMetal = (color, roughness, metalness = 0.85) =>
    new THREE.MeshStandardMaterial({ color, roughness, metalness }),
  LOADED_AT = -0.026, // how far under the barrel a magazine sits
  BRIGHT = 2.2;

const looksOf = ({ body, grip, trim, family }, metal) => ({
  metal: metal('#8a9097', 0.36),
  body: metal(body, 0.42, 0.7),
  grip: metal(grip, 0.62, 0.05),
  trim: metal(trim, 0.3, 0.9),
  dark: metal('#2b2e32', 0.55, 0.6),
  darkest: metal('#141618', 0.5, 0.6),
  glow: new THREE.MeshBasicMaterial({
    color: new THREE.Color(family === 'energy' ? trim : '#ff5a2a').multiplyScalar(BRIGHT),
  }),
});

/** { id, rarity }. Has a `magazine` that comes out and a `muzzle` where shots leave. */
export function buildCollected({ id, rarity = 0 }, metal = plainMetal) {
  const spec = GUNS[id],
    { solid, magazine, end } = FAMILY_SHAPES[spec.family](spec.parts, looksOf(spec, metal), rarity),
    gun = new THREE.Group();
  gun.add(...fuse(solid));
  gun.magazine = new THREE.Group();
  gun.magazine.add(...fuse(magazine));
  gun.magazine.position.y = LOADED_AT;
  gun.muzzle = new THREE.Object3D();
  gun.muzzle.position.set(end, 0.006, 0);
  gun.add(gun.magazine, gun.muzzle);
  return gun;
}

/** For somebody walking round the base with it. */
export function carriedGun(item) {
  const gun = buildCollected(item);
  gun.traverse((part) => (part.castShadow = part.isMesh));
  return gun;
}
