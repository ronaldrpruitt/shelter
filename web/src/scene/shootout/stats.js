// What a gun is like to shoot: how hard it hits, seconds between shots, shots before a reload and how long that takes.
import { GUNS } from '../../content/guns.js';

/** What everybody is issued, by gear. */
const ISSUED = [
  { damage: 1, pause: 0.2, magazine: 12, reload: 1.7 },
  { damage: 1.2, pause: 0.17, magazine: 16, reload: 1.7 },
  { damage: 1.6, pause: 0.15, magazine: 20, reload: 1.7 },
  { damage: 3, pause: 0.24, magazine: 24, reload: 1.7 },
];
const FAMILIES = {
  pistol: { damage: 1.3, pause: 0.19, magazine: 14, reload: 0.95 },
  rifle: { damage: 1.5, pause: 0.15, magazine: 24, reload: 1.7 },
  long: { damage: 5, pause: 1.05, magazine: 5, reload: 2.2, steady: 0.35 },
  scatter: { damage: 0.8, pellets: 7, spread: 0.055, reach: 26, pause: 0.7, magazine: 6, reload: 2.1 },
  /** Shots come back on their own, but once it is too hot it has to cool. */
  energy: { damage: 1.5, pause: 0.13, magazine: 22, reload: 2.4, cools: 5 },
};
const PARTS = {
  wheel: { damage: 2.4, pause: 0.36, magazine: 6, reload: 1.5 },
  drum: { magazine: 18, pause: 0.45 },
  twin: { pellets: 11, magazine: 2, pause: 0.35, reload: 1.3 },
  over: { pause: 0.1, magazine: 30 },
};
const BETTER = 0.12; // for every step of rarity

export function statsOf({ gun, weapon }) {
  if (!gun) return ISSUED[Math.min(3, weapon || 0)];
  const { family, parts } = GUNS[gun.id],
    stats = Object.assign({}, FAMILIES[family], ...parts.map((part) => PARTS[part]));
  return { ...stats, damage: stats.damage * (1 + gun.rarity * BETTER), isCollected: true };
}
