// In each building's own frame: where its door is, which way it faces, its size, and the step up to it.
const door = (x, z, outX, outZ, width, height, step) => ({ x, z, outX, outZ, width, height, step });

const smallDome = door(0.2, 2.96, 0, 1, 0.62, 1.0, 0.12),
  bigDome = door(0.3, 4.07, 0, 1, 0.62, 1.0, 0.12),
  laboratory = door(0.1, 3.17, 0, 1, 0.62, 1.0, 0.12),
  infirmary = door(0, 2.47, 0, 1, 0.62, 1.0, 0.12),
  bunker = door(0, 3.32, 0, 1, 0.62, 1.0, 0.12),
  workshop = door(-0.3, 2.12, 0, 1, 1.5, 1.25, 0.14),
  vehicleBay = door(0, 1.5, 0, 1, 1.4, 1.3, 0.12),
  barracks = door(0, 2.0, 0, 1, 0.62, 1.0, 0.12);

export const DOORWAYS = {
  Habitat1: smallDome,
  Habitat2: door(-1.578, 4.05, -0.344, 0.939, 0.62, 1.0, 0.12),
  Habitat3: door(-1.578, 3.9, -0.344, 0.939, 0.62, 1.0, 0.12),
  Greenhouse1: door(1.45, 2.74, 0, 1, 0.56, 0.95, 0.3),
  Greenhouse2: bigDome,
  Greenhouse3: bigDome,
  Laboratory1: laboratory,
  Laboratory2: laboratory,
  Infirmary1: infirmary,
  Infirmary2: infirmary,
  RadiationShelter1: bunker,
  RadiationShelter2: bunker,
  Workshop1: workshop,
  Workshop2: workshop,
  VehicleBay1: vehicleBay,
  VehicleBay2: vehicleBay,
  Barracks1: barracks,
  Barracks2: barracks,
  Tunnels1: door(0, 1.95, 0, 1, 0.62, 1.0, 0.12),
  Tunnels2: door(0, 1.95, 0, 1, 0.62, 1.0, 0.2),
};
