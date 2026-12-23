// Shots: a streak of light that is gone at once, a flash at the muzzle, and dust or sparks where it lands.
import * as THREE from 'three';
import { jitter } from '../maths.js';

const STREAK_SECONDS = 0.09,
  OURS = [7, 5, 2],
  THEIRS = [8, 1.6, 0.8],
  FLASH = { life: 0.09, from: 0.5, to: 0.2, a: 1, c: [9, 6, 3] },
  SPARKS = { life: 0.6, from: 0.12, to: 0.35, a: 0.5, c: [5, 2, 0.8] },
  DUST = { life: 0.6, from: 0.12, to: 0.8, a: 0.5 };
let streakGeometry = null;

/** The muzzle, and the point the shot ends at. A miss goes wide and past. */
function pathOf(shooter, target, isHit) {
  const from = shooter.p || shooter,
    to = target.p || target,
    distance = Math.max(0.1, Math.hypot(from.x - to.x, from.z - to.z)),
    wide = isHit ? 0 : jitter(2.4),
    past = isHit ? 0 : 3,
    towardX = (to.x - from.x) / distance,
    towardZ = (to.z - from.z) / distance,
    barrel = shooter.turret ? 1.8 : 0.5;
  return {
    start: new THREE.Vector3(
      from.x + towardX * barrel,
      shooter.turret ? 1.45 : from.y + 0.6,
      from.z + towardZ * barrel,
    ),
    end: new THREE.Vector3(
      to.x - towardZ * wide + towardX * past,
      (target.turret ? 1 : to.y + 0.5) + (isHit ? 0 : 0.3),
      to.z + towardX * wide + towardZ * past,
    ),
  };
}

export class Gunfire {
  constructor(group, puffs) {
    this.group = group;
    this.puffs = puffs;
    this.streaks = [];
  }

  shoot(shooter, target, isHit) {
    const { start, end } = pathOf(shooter, target, isHit),
      streak = this.freeStreak(),
      { mesh } = streak;
    streak.time = STREAK_SECONDS;
    mesh.visible = true;
    mesh.material.color.setRGB(...(shooter.ours ? OURS : THEIRS));
    mesh.position.copy(start).lerp(end, 0.5);
    mesh.lookAt(end);
    mesh.scale.z = start.distanceTo(end);
    this.puffs.add(start.x, start.y, start.z, 0, 0, 0, FLASH);
    const height = isHit ? end.y : 0.15;
    for (let i = 0; i < 4; i++)
      this.puffs.add(end.x, height, end.z, jitter(2), Math.random() * 1.6, jitter(2), isHit ? SPARKS : DUST);
  }

  freeStreak() {
    const free = this.streaks.find((streak) => streak.time <= 0);
    if (free) return free;
    streakGeometry ??= new THREE.BoxGeometry(0.045, 0.045, 1);
    const mesh = new THREE.Mesh(streakGeometry, new THREE.MeshBasicMaterial({ color: 0xffffff, fog: false })),
      streak = { mesh, time: 0 };
    this.group.add(mesh);
    this.streaks.push(streak);
    return streak;
  }

  step(dt) {
    for (const streak of this.streaks) {
      streak.time -= dt;
      streak.mesh.visible = streak.time > 0;
    }
  }

  clear() {
    for (const { mesh } of this.streaks) this.group.remove(mesh);
  }
}
