// Ways through the camp that go round the rocks. Worked out once from spots on a ring round every rock.

const SPOTS = 10, // on each ring
  RING = 0.12; // metres further out than anybody has to be

/** Whether the straight way from a to b keeps clear of a round thing. */
function isClear([ax, az], [bx, bz], { x, z, radius }) {
  const dx = bx - ax,
    dz = bz - az,
    long = dx * dx + dz * dz || 0.0001,
    along = Math.max(0, Math.min(1, ((x - ax) * dx + (z - az) * dz) / long));
  return Math.hypot(ax + dx * along - x, az + dz * along - z) >= radius;
}

const distance = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1]);

export class Paths {
  /** `room` is how much space a body needs beside a rock. */
  constructor(rocks, room) {
    this.round = rocks.map(({ x, z, girth }) => ({ x, z, radius: girth + room }));
    this.spots = this.round
      .flatMap(({ x, z, radius }) =>
        Array.from({ length: SPOTS }, (_, i) => {
          const angle = (i / SPOTS) * Math.PI * 2,
            // far enough out for the straight way to the next spot to stay clear
            far = radius / Math.cos(Math.PI / SPOTS) + RING;
          return [x + Math.cos(angle) * far, z + Math.sin(angle) * far];
        }),
      )
      .filter((spot) => this.isFree(spot));
    this.near = this.spots.map((spot) => this.seenFrom(spot));
    this.leaveOutPockets();
  }

  /** Rocks that touch leave corners nobody gets out of. What is left can all be reached. */
  leaveOutPockets() {
    const group = this.spots.map(() => -1),
      groups = [];
    this.spots.forEach((_, first) => {
      if (group[first] >= 0) return;
      const found = [first];
      group[first] = groups.length;
      for (const i of found)
        for (const next of this.near[i])
          if (group[next.i] < 0) {
            group[next.i] = groups.length;
            found.push(next.i);
          }
      groups.push(found);
    });
    const [largest] = groups.sort((a, b) => b.length - a.length);
    this.spots = largest.map((i) => this.spots[i]);
    this.near = this.spots.map((spot) => this.seenFrom(spot));
  }

  isFree([x, z]) {
    return this.round.every((rock) => Math.hypot(x - rock.x, z - rock.z) >= rock.radius);
  }

  isOpen(from, to) {
    return this.round.every((rock) => isClear(from, to, rock));
  }

  seenFrom(from) {
    return this.spots.flatMap((spot, i) =>
      this.isOpen(from, spot) ? [{ i, far: distance(from, spot) }] : [],
    );
  }

  canReach(place) {
    return this.isFree(place) && this.seenFrom(place).length > 0;
  }

  /** The nearest place outside every rock that somebody can walk to. */
  outside([x, z]) {
    const at = [x, z];
    for (let tries = 0; tries < 6; tries++)
      for (const rock of this.round) {
        const far = Math.hypot(at[0] - rock.x, at[1] - rock.z) || 0.001;
        if (far >= rock.radius) continue;
        at[0] = rock.x + ((at[0] - rock.x) / far) * (rock.radius + 0.01);
        at[1] = rock.z + ((at[1] - rock.z) / far) * (rock.radius + 0.01);
      }
    return this.canReach(at) ? at : nearestOf(this.spots, at);
  }

  /** Every corner on the shortest way, and `to` as the last. */
  find(from, to) {
    if (this.isOpen(from, to)) return [to];
    const { spots } = this,
      known = spots.map(() => Infinity),
      before = spots.map(() => -1),
      isDone = spots.map(() => false),
      last = new Map(this.seenFrom(to).map(({ i, far }) => [i, far]));
    for (const { i, far } of this.seenFrom(from)) known[i] = far;
    let best = { far: Infinity, i: -1 };
    for (;;) {
      const i = nearest(known, isDone);
      if (i < 0 || known[i] >= best.far) break;
      isDone[i] = true;
      if (last.has(i) && known[i] + last.get(i) < best.far) best = { far: known[i] + last.get(i), i };
      for (const next of this.near[i]) {
        if (known[i] + next.far >= known[next.i]) continue;
        known[next.i] = known[i] + next.far;
        before[next.i] = i;
      }
    }
    const way = [to];
    for (let { i } = best; i >= 0; i = before[i]) way.unshift(spots[i]);
    return way;
  }
}

const nearestOf = (spots, at) =>
  spots.reduce((best, spot) => (distance(spot, at) < distance(best, at) ? spot : best));

function nearest(known, isDone) {
  let best = -1;
  known.forEach((far, i) => {
    if (!isDone[i] && far < Infinity && (best < 0 || far < known[best])) best = i;
  });
  return best;
}
