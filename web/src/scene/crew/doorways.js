// In each building's own frame: where its door is, which way it faces, its size, and the step up to it.
import { FLOOR } from '../models/buildings/shared.js';

/** Every airlock is in the middle of the front. */
const door = (z, width = 0.62, height = 1) => ({
  x: 0,
  z: z + 0.05, // clear of the leaves
  outX: 0,
  outZ: 1,
  width,
  height,
  step: FLOOR,
});

export const DOORWAYS = {
  Habitat1: door(2.96),
  Habitat2: door(3.95),
  Habitat3: door(4.1),
  Greenhouse1: door(2.96, 0.62, 0.95),
  Greenhouse2: door(4.07),
  Greenhouse3: door(4.2),
  Laboratory1: door(3.05),
  Laboratory2: door(3.17),
  Infirmary1: door(2.4),
  Infirmary2: door(2.4),
  RadiationShelter1: door(3.2),
  RadiationShelter2: door(3.2),
  Workshop1: door(2.3, 1.5, 1.25),
  Workshop2: door(2.45, 1.5, 1.25),
  VehicleBay1: door(2.2, 1.4, 1.2),
  VehicleBay2: door(2.2, 1.4, 1.2),
  Barracks1: door(2.35),
  Barracks2: door(2.35),
  Tunnels1: door(2.05),
  Tunnels2: door(2.05),
};
