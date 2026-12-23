// The squares the ground round the base is divided into for walking.

/** Metres along one side of a square. */
export const CELL = 0.3;
const WEST = -48,
  NORTH = -46;
export const COLUMNS = 320,
  ROWS = 284;

export const columnAt = (x) => Math.floor((x - WEST) / CELL);
export const rowAt = (z) => Math.floor((z - NORTH) / CELL);
export const inGrid = (column, row) => column >= 0 && row >= 0 && column < COLUMNS && row < ROWS;
/** The middle of a square, in metres. */
export const columnX = (column) => (column + 0.5) * CELL + WEST;
export const rowZ = (row) => (row + 0.5) * CELL + NORTH;
export const columnOf = (cell) => cell % COLUMNS;
export const rowOf = (cell) => (cell / COLUMNS) | 0;
