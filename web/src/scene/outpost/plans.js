import { TARGETS } from '../../content/targets.js';

// What stands at each kind of place: model, x, z, turn, size.
const PLANS = {
  'Ore Mine': [
    ['Quarry1', 0, 0, 0.3],
    ['Ore', -7.5, -4, 1, 1.5],
    ['Generator1', 8.5, -4.5, 0],
    ['StorageDepot1', 7, 5, -0.6],
    ['Mast', 1.5, 6.5, 0],
  ],
  'Ice Mine': [
    ['Ice', 0, -1, 0.4, 1.7],
    ['LifeSupport1', 7.5, 0, 0],
    ['Generator1', -8, -4, 0],
    ['StorageDepot1', -6, 5, 0.7],
    ['Mast', 2.5, 6, 0],
  ],
  'Fuel Depot': [
    ['FuelPlant1', 0, 0, 0],
    ['StorageDepot1', 7.5, 2, -0.4],
    ['Generator1', -8, -3, 0],
    ['Mast', 2, 6, 0],
  ],
  'Relay Station': [
    ['CommsArray1', 0, 0, 0],
    ['Generator1', 8, -3, 0],
    ['StorageDepot1', -7, 3, 0.5],
    ['Mast', 1, 6, 0],
  ],
  Waystation: [
    ['Habitat1', 0, 0, 0.4],
    ['Generator1', 9.5, -5, 0],
    ['FuelPlant1', -8.5, 2, 0.3],
    ['Mast', 3, 8, 0],
  ],
  'Cave Colony': [
    ['Cave', 0, -5, 0, 1.6],
    ['Habitat1', 8.5, 3, -0.6],
    ['Greenhouse1', -8.5, 3.5, 0.5],
    ['Generator1', 14, -7, 0],
    ['Mast', 0, 7, 0],
  ],
  'Second Colony': [
    ['Habitat2', 0, 0, 0],
    ['Greenhouse1', 11, 2, 0.2],
    ['LifeSupport1', -10, 1, 0],
    ['Generator1', 8, -10, 0],
    ['Generator1', 0, -11, 0],
    ['StorageDepot1', -8, 10, 0.6],
    ['Mast', 3, 9, 0],
  ],
  'Captured Base': [
    ['Rival', 0, 0, 0],
    ['Generator1', 12, -8, 0],
    ['StorageDepot1', 10, 7, -0.6],
    ['Mast', -3, 10, 0],
  ],
};

/** Every place of ours flies the flag. */
const FLAG = ['Flag', -3, 7, 0];

/** Everything at one of our own places, by the name of what was built there. */
export const planOf = (name) => [...(PLANS[name] || PLANS['Ore Mine']), FLAG];

/** Metres from one plot of another colony to the next. */
export const PLOT = 11;
/** What lies about between the buildings of any colony. */
const ODDS_AND_ENDS = [
  ['Mast', 9, 8, 0],
  ['Mast', -9, -7, 0],
  ['Mast', 11, -19, 0],
  ['Clutter0', -8, 9, 0.6],
  ['Clutter1', 9, -8, 1.9],
  ['Rover', -11, 1, 2.2],
];

/** Another colony, building by building, as in the picture a scout brings back. */
export const colonyPlan = (buildings) => [
  ...buildings.map(({ name, x, y }) => [TARGETS[name].model, x * PLOT, y * PLOT, (x * 7 + y * 3) % 6]),
  ...ODDS_AND_ENDS,
];
