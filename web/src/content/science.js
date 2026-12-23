// What the lab can find out.
/** Icon, what changes, what to do about it, where to look. In the order the rules number them. */
export const BREAKTHROUGHS = [
  [
    'Power',
    'You can build a fusion reactor. Dust storms do not touch it',
    ['Build it', 'see|build|Reactor1'],
    'Old ice',
  ],
  [
    'aim',
    'Turrets can become railguns, and your robots hit harder',
    ['See turrets', 'see|build|up:Turret'],
    'Rare metals or ore',
  ],
  ['Fuel', 'Fuel plants make half as much again, and you lose less water', 0, 'Old ice'],
  ['sun', 'New glass in every dome. Flares cannot hurt anyone at home', 0, 'Caves'],
  ['shield', 'Every guard now wears powered armour, and walls are harder to cut', 0, 'Ore, or a quarry'],
  ['Food', 'Crops grow a quarter more, and wounds heal faster', 0, 'Old ice or caves'],
  [
    'fast',
    'You can dig a heat well. Steady power, and a warm base',
    ['Build it', 'see|build|HeatWell1'],
    'Caves, or a quarry',
  ],
  ['build', 'Everything you build costs a quarter less', 0, 'Ore, or a quarry'],
  ['drone', 'Drones fly two rings further, and you see raids 4 sols sooner', 0, 'Wrecks and lost colonies'],
  [
    'star',
    'It was a shield all along. You can build it',
    ['Build it', 'see|build|Shield1'],
    'Strange boxes and places',
  ],
];
