// The plan of the base: where buildings, roads and the pad go, and how much room each takes.

/** A point given as metres from the middle and degrees round from east. */
export const polar = (radius, degrees) => ({
  x: radius * Math.cos((degrees * Math.PI) / 180),
  z: radius * Math.sin((degrees * Math.PI) / 180),
});

/** Plots for ordinary buildings: the middle, then two rings round it. */
export const SLOTS = [
  { x: 0, z: 0, ring: 0 },
  ...[90, 30, 150, 210, 330, 270].map((degrees) => ({ ...polar(8.4, degrees), ring: 1 })),
  ...[60, 120, 0, 180, 30, 150, 210, 330, 90, 240, 300].map((degrees) => ({
    ...polar(15.6, degrees),
    ring: 2,
  })),
];
/** Two of them lie across the front door: one is never built on, the other only when nothing else is left. */
export const DOORSTEP = 1;
export const LAST_RESORT = 9;

/** Plots for solar panels, in rows to the north. */
export const FIELD = [-23.5, -30.5, -37.5].flatMap((z) => [0, -8.6, 8.6].map((x) => ({ x, z, ring: 9 })));

/** Plots for turrets and other defences, round the outside. */
export const EDGE = [
  [21, 7],
  [-21, 6],
  [20, -11],
  [-20, -11],
  [18, 17],
  [-15, 19.5],
  [23, -3],
  [-23, -3],
  [12, -19.5],
  [-12, -19.5],
  [2, 30],
  [-25, 13],
].map(([x, z]) => ({ x, z, ring: 9 }));

/** The plots in SLOTS each kind of building would rather have, best first. */
export const PREFER = {
  Habitat: [0],
  Greenhouse: [3, 2, 11, 7],
  LifeSupport: [5, 8, 7],
  Workshop: [4, 13],
  FuelPlant: [6, 17, 16],
  CommsArray: [14, 15, 17, 16],
  VehicleBay: [7, 8, 15],
  StorageDepot: [13, 12, 14],
  Barracks: [10, 16, 15, 8],
  RadiationShelter: [12, 13],
  RobotBay: [15, 16, 12, 10],
  Reactor: [6, 16, 17, 14],
  HeatWell: [17, 15, 7, 16],
  Shield: [10, 12, 8, 13],
  Tunnels: [16, 17, 14, 15],
};

const SIZE = {
  Habitat: 3.6,
  Greenhouse: 3.3,
  Generator: 4.2,
  Turret: 1.7,
  Barricade: 1.5,
  Watchtower: 1.4,
  DronePad: 2,
  Quarry: 3.3,
  Reactor: 3.5,
  HeatWell: 2.7,
  Shield: 2.4,
};
/** Metres from the middle of a building to its edge. */
export const sizeOf = (kind) => SIZE[kind] || 3;

export const isDefence = (kind) => /Turret|Barricade|Watchtower/.test(kind);

const SEALED = new Set([
  'Habitat',
  'Greenhouse',
  'LifeSupport',
  'Workshop',
  'Laboratory',
  'Infirmary',
  'RadiationShelter',
  'StorageDepot',
  'VehicleBay',
  'Barracks',
  'Tunnels',
]);
/** Full of air, so it can be joined to its neighbours by a walkway. */
export const isSealed = (kind) => SEALED.has(kind);

const TURN = { Greenhouse: 35, FuelPlant: 12, StorageDepot: -14, Workshop: 14 }; // degrees
/** Defences face outwards. The others are turned a little, and mirrored on the two sides of the base. */
export const headingAt = (kind, x, z) =>
  isDefence(kind) ? Math.atan2(-z, x) : (-(TURN[kind] || 0) * Math.sign(x || 1) * Math.PI) / 180;

/** Where the hopper lands, and where the rover is parked. */
export const PAD = { x: 9.2, z: 25.5 };
export const PARK = { x: -3.2, z: 23.2 };

/** The way out through the gate and over the hills. */
export const DRIVE = [
  [-3.2, 23.2],
  [-9, 26],
  [-17, 30],
  [-28, 40],
  [-44, 58],
];
/** Every track worn into the ground. */
export const PATHS = [
  DRIVE,
  [
    [-3.2, 23.2],
    [1, 19.5],
    [5.4, 22.4],
  ],
  [
    [-3.2, 23.2],
    [-4.6, 17],
    [-4.2, 12.4],
    [-3.4, 8.6],
  ],
  [
    [-9, 26],
    [-20, 21],
    [-21, 4],
    [-20, -14],
    [-13, -27],
    [-13, -44],
  ],
];
/** Points along the road that nothing may be built on. */
export const ROAD = [
  [-3.2, 23.2],
  [-6, 24.6],
  [-9, 26],
  [-13, 28],
  [-17, 30],
  [-21.9, 33.7],
  [1, 19.5],
  [0, 12],
];

/** Where lamps, heaps of crates and small parks go, as long as nothing is built there. */
export const MASTS = [
  [4.8, 12.6],
  [-4.8, 12.6],
  [13.6, 4.2],
  [-13.4, 3.6],
  [-8.6, -13],
  [8.8, -12.6],
  [2.6, 20.6],
  [-8.4, 20.4],
  [14.8, 20.8],
  [0, -19],
];
export const PILES = [
  [13.4, 17.4],
  [-13.6, 12.6],
  [-7.4, -17],
  [18.6, -7],
  [4.4, 29.5],
  [-19.6, 2.5],
];
export const PARKS = [
  [3.4, 15.2],
  [-3.4, 15.2],
  [6.2, 9.6],
  [-6.2, 9.6],
  [6.4, 5.2],
  [-6.4, 5.2],
  [-6.6, -8.6],
  [6.6, -8.6],
  [-11.6, 9.4],
  [11.6, 9.4],
  [0, 13.4],
  [-12, 16.4],
  [-11.6, -2],
  [11.6, -2],
];
