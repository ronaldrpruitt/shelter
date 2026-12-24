// How a body is held for each thing somebody can be doing. Every pose writes the angles it cares about over
// the resting ones. L and R are left and right; `time` keeps a body from ever being quite still.

/**
 * Upper leg, knee, upper arm, forearm, arm out to the side, forearm turned
 * sideways: thL knL arL foL spL twL, and the same for R. */
export function rest(pose, time) {
  pose.lean = 0;
  pose.thL = pose.thR = pose.knL = pose.knR = 0;
  pose.arL = pose.arR = pose.foL = pose.foR = 0;
  pose.spL = pose.spR = pose.twL = pose.twR = 0;
  pose.head = pose.tilt = 0;
  pose.look = Math.sin(time * 0.6) * 0.25;
  pose.sway = Math.sin(time * 1.1) * 0.012;
}

/** `run` goes from 0, a shuffle, to 1. `phase` is where in the stride the legs are. */
export function stride(pose, phase, run) {
  const swing = Math.sin(phase),
    lift = Math.cos(phase),
    reach = 0.42 * run;
  pose.thL = reach * swing + 0.06;
  pose.thR = -reach * swing + 0.06;
  pose.knL = -kneeBend(lift, run);
  pose.knR = -kneeBend(-lift, run);
  pose.arL = -0.34 * run * swing;
  pose.arR = 0.34 * run * swing;
  pose.lean = -0.07;
  pose.look = 0;
  pose.sway = 0.03 * swing;
}
const kneeBend = (lift, run) => 0.1 + 0.85 * run * Math.max(0, lift) ** 1.4;

const quick = (time) => Math.sin(time * 5);
const slow = (time) => Math.sin(time * 1.7);

export const POSES = {
  carry(pose) {
    pose.arL = pose.arR = 0.55;
    pose.foL = pose.foR = 0.62;
    pose.lean = 0.04;
  },
  /** Down on one knee. */
  weld(pose, time) {
    pose.thL = 1.35;
    pose.knL = -1.5;
    pose.thR = -0.12;
    pose.knR = -1.45;
    pose.lean = -0.34;
    pose.arL = 0.75;
    pose.arR = 0.9 + quick(time) * 0.04;
    pose.foL = 0.35;
    pose.foR = 0.3 + quick(time) * 0.05;
    pose.head = -0.15;
  },
  reach(pose, time) {
    pose.arL = 0.5;
    pose.foL = 0.55;
    pose.arR = 1.75 + slow(time) * 0.16;
    pose.foR = 0.25 + quick(time) * 0.1;
    pose.head = 0.3;
    pose.lean = 0.02;
  },
  wipe(pose, time) {
    pose.arL = 0.25;
    pose.foL = 0.3;
    pose.arR = 1.25 + slow(time) * 0.2;
    pose.foR = 0.3;
    pose.spR = Math.sin(time * 2.6) * 0.5;
    pose.lean = -0.12;
  },
  /** In the air on a jetpack: leaning in, legs trailing. */
  fly(pose, time) {
    pose.lean = -0.42;
    pose.head = 0.35;
    pose.thL = -0.12;
    pose.thR = -0.3;
    pose.knL = -0.35;
    pose.knR = -0.55;
    pose.arL = pose.arR = -0.3;
    pose.spL = pose.spR = 0.3 + slow(time) * 0.05;
  },
  /** A robot on its charger: head down, arms hanging. */
  charge(pose) {
    pose.head = -0.5;
    pose.look = 0;
    pose.sway = 0;
    pose.arL = pose.arR = 0.08;
  },
  /** Damaged, in the same stall. */
  repair(pose) {
    pose.head = -0.65;
    pose.look = 0;
    pose.sway = 0;
    pose.arL = 0.05;
    pose.arR = 0.4;
    pose.lean = -0.08;
  },
  /** Tapping at something held in the other hand. */
  check(pose, time) {
    pose.arL = 0.32;
    pose.foL = 1.05;
    pose.arR = 0.42;
    pose.foR = 0.95 + Math.max(0, Math.sin(time * 7)) * 0.1;
    pose.head = -0.38;
    pose.look = 0;
  },
  dig(pose, time) {
    pose.thL = 0.5;
    pose.knL = -0.85;
    pose.thR = 0.35;
    pose.knR = -0.95;
    pose.lean = -0.6 + slow(time) * 0.08;
    pose.arL = pose.arR = 0.8 + slow(time) * 0.35;
    pose.foL = pose.foR = 0.2;
  },
  point(pose) {
    pose.arR = 1.45;
    pose.foR = -0.35;
    pose.spR = -0.25;
    pose.look = -0.2;
  },
  wave(pose, time) {
    pose.arR = 2.6;
    pose.foR = 0.1;
    pose.spR = -0.35 + Math.sin(time * 8) * 0.28;
    pose.head = 0.1;
    pose.look = 0;
  },
  // ------------------------------------------------------- talking ---
  talk(pose, time) {
    pose.arR = 0.55 + slow(time) * 0.12;
    pose.foR = 0.85 + Math.sin(time * 3.1) * 0.22;
    pose.look = Math.sin(time * 0.9) * 0.1;
    pose.head = Math.sin(time * 2.3) * 0.05;
  },
  /** With both hands. */
  explain(pose, time) {
    const beat = Math.sin(time * 3.4);
    pose.arR = 0.7 + beat * 0.2;
    pose.arL = 0.65 - beat * 0.16;
    pose.foR = 0.8 - beat * 0.2;
    pose.foL = 0.8 + beat * 0.2;
    pose.spR = -0.25 - Math.max(0, slow(time)) * 0.2;
    pose.spL = 0.25 + Math.max(0, slow(time)) * 0.2;
    pose.look = Math.sin(time * 1.2) * 0.12;
  },
  /** The big one that got away. */
  joke(pose, time) {
    const wide = 0.35 + 0.25 * Math.sin(time * 2.2);
    pose.arR = pose.arL = 1.05;
    pose.foR = pose.foL = 0.4;
    pose.spR = -wide;
    pose.spL = wide;
    pose.lean = 0.05;
    pose.look = 0;
  },
  laugh(pose, time) {
    const shake = Math.abs(Math.sin(time * 7)) * 0.05;
    pose.lean = 0.08 - shake;
    pose.head = 0.22 - shake * 2;
    pose.arL = 0.4;
    pose.foL = 1.3;
    pose.look = 0;
  },
  nod(pose, time) {
    pose.head = -0.08 - Math.max(0, Math.sin(time * 3.6)) * 0.16;
    pose.look = 0;
  },
  tilt(pose, time) {
    pose.tilt = 0.3 * Math.sign(Math.sin(time * 0.9));
    pose.look = 0;
  },
  armsCrossed(pose, time) {
    pose.arR = pose.arL = 0.5;
    pose.foR = pose.foL = 1.15;
    pose.spR = 0.3;
    pose.spL = -0.3;
    pose.head = -0.04 + Math.max(0, slow(time) - 0.8) * -0.5;
    pose.look = 0;
  },
  /** Straight as a post. */
  attention(pose) {
    pose.sway = 0;
    pose.look = 0;
    pose.arL = pose.arR = 0.02;
  },
  aim(pose) {
    // one hand at the grip, the other across the chest and under the barrel
    pose.arR = 0.1;
    pose.foR = 1.05;
    pose.spR = 0.4;
    pose.twR = 0.35;
    pose.arL = 0.86;
    pose.foL = -0.1;
    pose.spL = -1.25;
    pose.twL = -0.17;
    pose.lean = -0.05;
    pose.head = -0.05;
    pose.look = 0;
    pose.sway = 0;
  },
  /** On a stool, one arm on the table. */
  sit(pose, time) {
    pose.thL = pose.thR = 1.42;
    pose.knL = pose.knR = -1.42;
    pose.lean = -0.1;
    pose.arL = 0.62;
    pose.foL = 0.86;
    pose.arR = 0.6 + Math.max(0, slow(time) - 0.7) * 0.4;
    pose.foR = 0.88;
    pose.spL = 0.12;
    pose.twL = 0.3;
    pose.twR = -0.3;
    pose.head = -0.12;
  },
  /** Behind a card table: hands over the felt, one of them passing cards. */
  deal(pose, time) {
    const pass = Math.max(0, Math.sin(time * 9));
    pose.lean = -0.2;
    pose.arL = 0.62;
    pose.foL = 1.15;
    pose.twL = 0.35;
    pose.arR = 0.65 + pass * 0.45;
    pose.foR = 1.15 - pass * 0.5;
    pose.twR = -0.45 + pass * 0.6;
    pose.head = -0.3;
    pose.look = 0;
  },
  /** The same, with nothing to do. */
  dealer(pose) {
    pose.lean = -0.14;
    pose.arL = pose.arR = 0.55;
    pose.foL = pose.foR = 1.2;
    pose.twL = 0.4;
    pose.twR = -0.4;
    pose.head = -0.14;
  },
  /** Sweeping with something long. */
  sweep(pose, time) {
    const swing = Math.sin(time * 2.2);
    pose.lean = -0.3;
    pose.arL = pose.arR = 0.75;
    pose.foL = 0.35;
    pose.foR = 0.6;
    pose.sway = swing * 0.12;
    pose.look = swing * 0.2;
    pose.head = -0.25;
  },
  watch(pose, time) {
    pose.arR = 0.3;
    pose.foR = 0.75;
    pose.arL = pose.foL = 0.6;
    pose.spL = 0.3;
    pose.look = Math.sin(time * 0.5) * 0.7;
  },
};
