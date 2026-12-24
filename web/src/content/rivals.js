// Everything the screens say about the neighbours.

/** How their people feel about their leaders. */
export const TEMPERS = ['Content', 'Grumbling', 'Angry', 'Ready to rise up'];

/** Work against a neighbour, by the number the rules give it. */
export const MISSION = {
  scout: 0,
  steal: 1,
  sabotage: 2,
  assassinate: 3,
  rescue: 4,
  attack: 5,
  help: 6,
  fight: 8,
  relief: 9,
  revolt: 10,
  rob: 11,
  talks: 12,
  hunt: 13,
  manhunt: 14,
};

/** What there is to sign next with a neighbour, and what it is good for. */
export const LADDER = {
  Trade: { title: 'Sign a trade agreement', note: 'Swap supplies, and they stop robbing you' },
  Peace: { title: 'Make peace', note: 'Nobody attacks for 60 sols' },
  Alliance: { title: 'Form an alliance', note: 'They fight beside you' },
  Union: { title: 'Ask them to join you', note: 'Their base, people and supplies become yours' },
};

/** What came over with a colony that lost. */
export const ABSORBED_TEXT =
  'Their base is yours now, with what is left of their supplies. Some of their people want to live with you.';

/** What comes with a colony that joined in peace. */
export const JOINED_TEXT =
  'Their base, their supplies and their people belong to your colony now. Four of them want to live with you.';

/** What a colony in trouble brings when it asks to join you. */
export const PLEA_TEXT = 'You would get their base and four people, but they have little left in store.';

/** Everybody makes one offer for a colony that cannot go on. */
export const BIDDING_TEXT =
  'Others may bid too. You make one offer: the best one wins, and trust counts. If you lose, you get it back.';

/** How trade works, before and after signing. */
export const TRADE_HINTS = {
  before:
    'A trade agreement lets you swap supplies with them here. They also stop robbing your mines. They can still raid you until you make peace.',
  after: 'Nothing is sent by itself. Tap a swap to make it. Their next convoy comes 6 sols later.',
};

/** Every colony there can be, for telling who a line of news is about. */
export const COLONY_NAMES = /Vostok|Tianlong|Aurora|Meridian|Baikal|Solace|Kestrel|Halcyon|Ironwood|Cassini/;

/** Not a mission: nobody is sent. But it is looked at and decided on in the same place. */
export const DECLARE_WAR = -1;

/** What each job is called, and what it gets you. */
export const MISSION_TEXT = {
  [MISSION.scout]: {
    name: 'Scout them',
    about: 'Watch from the hills. Easy, and good practice for a beginner. Each visit tells you more.',
  },
  [MISSION.steal]: {
    name: 'Steal',
    about: 'Break into their store. Somebody well trained gets in more easily and carries more.',
  },
  [MISSION.sabotage]: {
    name: 'Sabotage',
    about: 'Wreck their weapons. The next raid is late, and weaker.',
  },
  [MISSION.assassinate]: {
    name: 'Assassinate',
    about: 'Their commander dies, and it looks like an accident. They lose a soldier.',
  },
  [MISSION.rescue]: {
    name: 'Rescue',
    about: 'Break them out. One person can slip in, a team has better odds.',
  },
  [MISSION.attack]: {
    name: 'Attack',
    about: 'Your team fights them at home. They lose two soldiers and 60 materials.',
  },
  [MISSION.help]: {
    name: 'Send help',
    about: 'Fight beside them. They will trust you far more.',
  },
  [DECLARE_WAR]: {
    name: 'Declare war',
    about: 'They will send raiders, until one of you has had enough or you agree on terms.',
  },
  [MISSION.revolt]: {
    name: 'Stir up revolt',
    about: 'Turn their people against their leaders. It takes a few visits. Then they rise up.',
  },
  [MISSION.rob]: {
    name: 'Rob a mine',
    about: 'Take what is lying at one of their mines. Easier than their main store, and less in it.',
  },
};
