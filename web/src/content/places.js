// Everything the screens say about places on the map.
export const OUTPOST_TEXT = {
  'Ice Mine': 'Water every sol',
  'Ore Mine': 'Materials every sol',
  'Relay Station': 'Lets you travel two rings further',
  'Fuel Depot': 'Travel further and store more fuel',
  Waystation: 'A safe place to spend the night',
  'Cave Colony': 'Safe from flares and raiders. Its rock makes armour and walls tougher',
  'Second Colony': 'Homes for more people',
  'Captured Base': 'Bunks, materials and fuel, once theirs',
};

export const OUTPOST_ICONS = { 'Ice Mine': 'Water', 'Ore Mine': 'Materials', 'Fuel Depot': 'Fuel' };

/** Why anybody would go there. */
export const PLACE_TEXT = {
  Ice: 'Water you can mine',
  Ore: 'Materials you can mine',
  RareMetals: 'Rare metals',
  Wreck: 'Salvage, but risky',
  LavaTube: 'A huge empty tunnel old lava left behind. Good rock, and shelter from everything',
  Box: 'Nobody knows who left it',
  Settlement: 'Somebody may still be alive',
  Spot: 'Send people to check it, then build a second base',
  Anomaly: 'Nobody knows what it is',
  Signal: 'Someone is calling from here',
  SupplyDrop: 'Free supplies',
  Cache: 'Free supplies',
  HighGround: 'A clear view of Earth for the antenna',
  Unknown: 'Could be ice, ore or a wreck',
};

export const PLACE_PICTURES = {
  Ice: 'Ice',
  Ore: 'Ore',
  RareMetals: 'Ore',
  Wreck: 'Wreck',
  LavaTube: 'Cave',
  Anomaly: 'Monolith',
  Signal: 'Beacon',
  SupplyDrop: 'Pod',
  Cache: 'Pod',
  HighGround: 'Crag1',
  Box: 'Box',
  Settlement: 'Lost',
  Spot: 'Flag',
  Rival: 'Rival',
};

export const PLACE_NAMES = {
  Ice: 'Ice',
  Ore: 'Ore',
  RareMetals: 'Metals',
  Wreck: 'Wreck',
  LavaTube: 'Cave',
  Anomaly: 'Anomaly',
  Signal: 'Signal',
  SupplyDrop: 'Supplies',
  Cache: 'Supplies',
  HighGround: 'Ridge',
  Unknown: 'Unknown',
  Box: 'Box',
  Settlement: 'Colony',
  Spot: 'Marked',
  Rival: 'Rival base',
  Raiders: 'Raiders',
  Gang: 'Outlaws',
  Team: 'Your people',
  TeamFly: 'Your people',
  TeamDrone: 'Your drone',
};

/** What the map can be cut down to, which also says what each colour means: key, label, icon, kinds of place. */
export const MAP_FILTERS = [
  ['', 'All', 'map'],
  ['Water', 'Ice', 'Water', 'Ice'],
  ['Materials', 'Ore', 'Materials', 'Ore', 'RareMetals', 'Wreck', 'LavaTube'],
  ['Free', 'Supplies', 'star', 'SupplyDrop', 'Cache', 'Box'],
  ['Unknown', 'Unknown', 'eye', 'Unknown', 'Anomaly', 'Signal', 'HighGround', 'Settlement'],
  ['Bases', 'Colonies', 'home', 'Spot', 'Rival', 'Raiders', 'Gang'],
];
