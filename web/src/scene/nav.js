// Getting about on foot: what is in the way, and how to walk round it.
import * as THREE from 'three';
import { FULL_TURN } from './maths.js';
import { footprintOf } from './nav/footprint.js';
import { CELL, columnAt, columnOf, COLUMNS, columnX, inGrid, rowAt, rowOf, ROWS, rowZ } from './nav/grid.js';
import { Search } from './nav/search.js';

/** Half the width of a person, in metres. */
export const BODY = 0.3;

export class Nav {
  constructor() {
    this.block = new Uint8Array(COLUMNS * ROWS);
    this.deck = new Float32Array(COLUMNS * ROWS);
    this.search = new Search(this.block);
  }

  clear() {
    this.block.fill(0);
    this.deck.fill(0);
  }

  /** Stamps a placed model onto the grid, grown by half a person's width. */
  stamp(name, matrix, grow = BODY) {
    const { solid, deck, half, width, cellSize } = footprintOf(name),
      point = new THREE.Vector3();
    for (let v = 0; v < width; v++)
      for (let u = 0; u < width; u++) {
        const cell = v * width + u;
        if (!solid[cell] && !deck[cell]) continue;
        point.set((u - half + 0.5) * cellSize, 0, (v - half + 0.5) * cellSize).applyMatrix4(matrix);
        if (solid[cell]) this.disc(point.x, point.z, grow);
        else this.raise(point.x, point.z, deck[cell]);
      }
  }

  /** Blocks everything within a radius. */
  disc(x, z, radius) {
    const reach = Math.ceil(radius / CELL),
      middleColumn = columnAt(x),
      middleRow = rowAt(z);
    for (let row = middleRow - reach; row <= middleRow + reach; row++)
      for (let column = middleColumn - reach; column <= middleColumn + reach; column++)
        if (inGrid(column, row) && Math.hypot(columnX(column) - x, rowZ(row) - z) < radius)
          this.block[row * COLUMNS + column] = 1;
  }

  raise(x, z, height) {
    const cell = this.at(x, z);
    if (cell >= 0) this.deck[cell] = Math.max(this.deck[cell], height);
  }

  /** The square a point is in, or -1 beyond the edge of the grid. */
  at(x, z) {
    const column = columnAt(x),
      row = rowAt(z);
    return inGrid(column, row) ? row * COLUMNS + column : -1;
  }

  free(x, z) {
    const cell = this.at(x, z);
    return cell >= 0 && !this.block[cell];
  }

  /** How far above the ground somebody stands there. */
  floor(x, z) {
    const cell = this.at(x, z);
    return cell < 0 ? 0 : this.deck[cell];
  }

  /** The nearest place somebody could stand, within `reach` metres. */
  open(x, z, reach = 2.4) {
    for (let radius = 0; radius <= reach; radius += CELL) {
      const count = Math.max(1, Math.round(radius * 14));
      for (let i = 0; i < count; i++) {
        const angle = (i / count) * FULL_TURN,
          openX = x + Math.cos(angle) * radius,
          openZ = z + Math.sin(angle) * radius;
        if (this.free(openX, openZ)) return [openX, openZ];
      }
    }
    return null;
  }

  clearLine(from, to) {
    const count = Math.ceil(Math.hypot(to[0] - from[0], to[1] - from[1]) / (CELL * 0.12));
    for (let i = 1; i < count; i++)
      if (!this.free(from[0] + ((to[0] - from[0]) * i) / count, from[1] + ((to[1] - from[1]) * i) / count))
        return false;
    return true;
  }

  /** Shortest walk between two points, corners cut only where there is room. Null when there is no way. */
  path(from, to) {
    const start = this.at(...from),
      end = this.at(...to);
    if (start < 0 || end < 0 || this.block[end] || this.block[start]) return null;
    if (start === end) return [to];
    const cells = this.search.between(start, end);
    if (!cells) return null;
    return this.straighten([from, ...cells.map((cell) => [columnX(columnOf(cell)), rowZ(rowOf(cell))]), to]);
  }

  /** Leaves out every point that can be walked straight past. */
  straighten(points) {
    const corners = [];
    for (let i = 0; i < points.length - 1;) {
      let next = points.length - 1;
      while (next > i + 1 && !this.clearLine(points[i], points[next]))
        next = Math.max(i + 1, next - Math.max(1, (next - i) >> 3));
      corners.push(points[next]);
      i = next;
    }
    return corners;
  }
}
