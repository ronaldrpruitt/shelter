// What there is to wreck at another colony, once a scout has seen it.

/** The model that stands for each building in the picture of a base, and what losing it does to them. */
export const TARGETS = {
  Dome: { model: 'Habitat3', forYou: '6 bunks and a workshop' },
  Greenhouse: {
    model: 'Greenhouse2',
    forYou: 'Grows food',
    about: 'They run short of food, stop growing, and blame their leaders.',
  },
  Reactor: {
    model: 'Reactor1',
    forYou: 'Makes fuel',
    about:
      'Their lights go out, and their shield with them. The next raid is late, and sneaking in is easier.',
  },
  Institute: {
    model: 'Laboratory2',
    forYou: 'Speeds up your research',
    about: 'Their research is gone. Their weapons fall behind yours.',
  },
  Barracks: {
    model: 'Barracks1',
    forYou: 'Keeps raiders away',
    about: 'No new soldiers until it is repaired, and the next raid is weaker.',
  },
  'Gun turret': {
    model: 'Turret2',
    forYou: 'Keeps raiders away',
    about: 'An attack is easier while it is down.',
  },
  'Hopper pad': { model: 'DronePad2', forYou: 'You can travel further', about: 'No raid for a long time.' },
  // only ever built by you, once a colony is yours
  Wall: { forYou: 'Raiders have to get over it first' },
  'Solar field': { model: 'Generator2', forYou: 'Power for the place, and for you' },
  Workshop: { model: 'Workshop2', forYou: 'Makes materials' },
  Homes: { model: 'Habitat2', forYou: '4 more beds' },
  'Rail line': {
    forYou: 'A fast way there and back, without fuel. Guards at both ends help each other',
  },
};
