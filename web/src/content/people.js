// Everything the screens say about people.

/** Standing orders, by the number the rules give them. */
export const ORDER = { stay: 0, auto: 1, repairs: 2, workshop: 3, outpost: 4, guard: 7 };

/** Skills, by the number the rules give them. */
export const SKILL = { building: 0, farming: 1, scouting: 2, combat: 3, spying: 4 };

export const TOP_LEVEL = 5;

/** Name and icon, in the order the rules number them. */
export const SKILLS = [
  ['Building', 'wrench'],
  ['Farming', 'Food'],
  ['Scouting', 'map'],
  ['Combat', 'aim'],
  ['Spying', 'eye'],
];

/** What somebody in security can be taught, by the number the rules use: key, name, icon, what it does. */
export const TALENTS = [
  ['Tracking', 'Tracking', 'map', 'Finds hidden outlaw camps'],
  ['Evasion', 'Evasion', 'fast', 'Gets away when spotted'],
  ['Surveillance', 'Surveillance', 'eye', 'Learns twice as much on a visit'],
  ['ElectronicWarfare', 'Electronic warfare', 'Power', 'Blinds turrets. Nobody can hack your robots'],
  ['JiuJitsu', 'Jiu-jitsu', 'shield', 'Takes people alive and gets hurt less'],
];
export const MOST_TALENTS = 3;

/** Which skill a building asks for. Building, when it is not listed. */
export const SKILL_FOR_BUILDING = { Greenhouse: 1, Workshop: 0 };

/** Weapon and armour together, worst first. */
export const GEAR_NAMES = [
  'Standard rifle and suit',
  'Scoped rifle, chest plates',
  'Heavy rifle, full plates',
  'Shoulder cannon, power frame',
];

/** The same for a robot, which starts with nothing. */
export const ROBOT_GEAR_NAMES = [
  'No gun, bare frame',
  'Rifle, gold armour',
  'Heavy rifle, full gold armour',
  'Arm cannon, laser eyes, all black',
];
