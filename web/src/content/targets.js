// What there is to wreck at another colony, once a scout has seen it.

/** The model that stands for each building in the picture of a base, and what losing it does to them. */
export const TARGETS = {
  Dome: { model: 'Habitat3' },
  Greenhouse: {
    model: 'Greenhouse2',
    about: 'They run short of food, stop growing, and blame their leaders.',
  },
  Reactor: {
    model: 'Reactor1',
    about: 'Their lights go out. The next raid is late, and sneaking in is easier.',
  },
  Institute: { model: 'Laboratory2', about: 'Their research is gone. Their weapons fall behind yours.' },
  Barracks: { model: 'Barracks1', about: 'No new soldiers for 30 sols, and the next raid is weaker.' },
  'Gun turret': { model: 'Turret2', about: 'An attack is easier while it is down.' },
  'Hopper pad': { model: 'DronePad2', about: 'No raid for a long time.' },
};
