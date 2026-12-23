// How the ground lies under something, so nothing is left hanging in the air.

const CROSS = [
  [0, 0],
  [1, 0],
  [-1, 0],
  [0, 1],
  [0, -1],
];
/** Ground heights in the middle and `reach` metres out on four sides. */
export const crossHeights = (height, x, z, reach) =>
  CROSS.map(([dx, dz]) => height(x + dx * reach, z + dz * reach));

/** The lowest ground in the middle or on a ring round it, sampled at each of `angles`. */
export function lowestAround(height, x, z, radius, angles) {
  let lowest = height(x, z);
  for (const angle of angles)
    lowest = Math.min(lowest, height(x + Math.cos(angle) * radius, z + Math.sin(angle) * radius));
  return lowest;
}
export const SIX_ANGLES = [0, 1, 2, 3, 4, 5];
export const EIGHT_ANGLES = [1, 2, 3, 4, 5, 6, 7, 8];
