// Names over things in the picture, kept apart from each other.

const GAP = 2; // pixels

/**
 * labels: [{ element, x, y, away }], where they belong on the screen and how far off the thing is. Near ones keep
 * their place. One further off goes above them, or a tap would land on the wrong name.
 */
export function spreadLabels(labels, { margin = 8, top = -Infinity } = {}) {
  const placed = [];
  for (const { element, x: middle, y: height } of [...labels].sort((a, b) => a.away - b.away)) {
    const half = element.offsetWidth / 2,
      tall = element.offsetHeight + GAP,
      x = Math.min(innerWidth - half - margin, Math.max(half + margin, middle));
    let y = Math.max(top, height);
    for (const other of placed)
      if (Math.abs(other.x - x) < other.half + half && Math.abs(other.y - y) < tall) y = other.y - tall;
    placed.push({ x, y, half });
    element.style.transform = `translate(${x.toFixed(1)}px,${y.toFixed(1)}px) translate(-50%,-50%)`;
  }
}
