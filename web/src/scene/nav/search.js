// The shortest way across the grid (A*).
import { COLUMNS, columnOf, inGrid, ROWS, rowOf } from './grid.js';
import { Heap } from './heap.js';

const DIAGONAL = 1.414,
  UNREACHED = 1e9;
const NEIGHBOURS = [
  [-1, -1, DIAGONAL],
  [0, -1, 1],
  [1, -1, DIAGONAL],
  [-1, 0, 1],
  [1, 0, 1],
  [-1, 1, DIAGONAL],
  [0, 1, 1],
  [1, 1, DIAGONAL],
];

export class Search {
  /** blocked: one byte for each square, 1 where nobody can stand. */
  constructor(blocked) {
    this.blocked = blocked;
    this.costs = new Float32Array(COLUMNS * ROWS);
    this.cameFrom = new Int32Array(COLUMNS * ROWS);
  }

  /** The squares between two squares, nearest the start first, or null when there is no way. */
  between(start, end) {
    if (!this.explore(start, end)) return null;
    const cells = [];
    for (let cell = this.cameFrom[end]; cell !== start; cell = this.cameFrom[cell]) cells.push(cell);
    return cells.reverse();
  }

  explore(start, end) {
    const { costs } = this,
      queue = new Heap(),
      left = (cell) => {
        const across = Math.abs(columnOf(cell) - columnOf(end)),
          down = Math.abs(rowOf(cell) - rowOf(end));
        return Math.max(across, down) + 0.414 * Math.min(across, down);
      };
    costs.fill(UNREACHED);
    costs[start] = 0;
    queue.push(left(start), start);
    while (queue.size) {
      const [total, cell] = queue.pop();
      if (cell === end) break;
      const stale = total > costs[cell] + left(cell) + 0.001;
      if (!stale) this.visitNeighbours(cell, queue, left);
    }
    return costs[end] < UNREACHED / 10;
  }

  visitNeighbours(cell, queue, left) {
    const column = columnOf(cell),
      row = rowOf(cell);
    for (const [across, down, distance] of NEIGHBOURS) {
      if (!this.canStep(column, row, across, down)) continue;
      const next = (row + down) * COLUMNS + column + across,
        cost = this.costs[cell] + distance;
      if (cost >= this.costs[next]) continue;
      this.costs[next] = cost;
      this.cameFrom[next] = cell;
      queue.push(cost + left(next), next);
    }
  }

  /** Free, and not squeezing diagonally past a corner. */
  canStep(column, row, across, down) {
    const { blocked } = this;
    if (!inGrid(column + across, row + down)) return false;
    if (blocked[(row + down) * COLUMNS + column + across]) return false;
    if (!across || !down) return true;
    return !blocked[row * COLUMNS + column + across] && !blocked[(row + down) * COLUMNS + column];
  }
}
