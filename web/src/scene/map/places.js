// What stands for each kind of place on the map, and how far the map goes.

/** Metres from the base to the edge of the charted ground. */
export const REACH = 215;

/** Kind of place: [model, how many times life size it is drawn]. */
export const LOOK = {
  Raiders: ['RaidRover', 5],
  Team: ['Rover', 5],
  TeamDrone: ['Drone', 9],
  TeamFly: ['Hopper', 4.4],
  Ice: ['Ice', 3.6],
  Ore: ['Ore', 3.8],
  RareMetals: ['Ore', 3.4],
  Wreck: ['Wreck', 2.8],
  LavaTube: ['Cave', 3.8],
  Anomaly: ['Monolith', 3.4],
  Signal: ['Beacon', 4.6],
  SupplyDrop: ['Pod', 3.2],
  Cache: ['Pod', 3.2],
  HighGround: ['Crag1', 4.2],
  Box: ['Box', 5],
  Settlement: ['Lost', 2.8],
  Spot: ['Flag', 4.4],
  Own: ['Habitat1', 2.4],
  IceDeposit: ['Ice', 3.6],
  OreDeposit: ['Ore', 3.8],
  SignalSource: ['Beacon', 4.6],
  PreDeployedCache: ['Pod', 3.2],
  BaseSpot: ['Flag', 4],
  Rival: ['Rival', 2.6],
  Gang: ['Lost', 2.2],
};

/** How a city is drawn, and the level ground it needs in metres. */
export const CITY = { size: 0.8, radius: 20 };

/** Every place is turned a little differently, always the same way. */
export const turnOf = (x, z) => x * 1.7 + z;
