// Everything the screens say about the city.

/** What can stand there, and why you would want it. */
export const CITY_PLACES = {
  Market: 'Buy and sell for credits. The clunker yard comes with it',
  Bar: 'Rumours, people looking for work, and a card table',
  Rail: 'A train from your base. More visitors, so more credits',
};

/** What the parts you can take are called. */
export const SHARE_WORDS = [
  [0.25, 'a quarter'],
  [0.33, 'a third'],
  [0.5, 'half'],
  [0.67, 'two thirds'],
  [0.75, 'three quarters'],
  [1, 'all of it'],
];

/** Old robots, by the number of their job: what they are called, and what they do. */
export const CLUNKER_JOBS = [
  ['Sweeper', 'Keeps the dust off your solar panels'],
  ['Hauler', 'Your mines and quarries bring in a little more'],
  ['Picker', 'Picks a little more food in your greenhouses'],
  ['Welder', 'Helps with repairs'],
  ['Lookout', 'Stands on the wall and warns you a little earlier'],
];

/** The stories they tell about themselves. */
export const CLUNKER_PASTS = [
  'Swept the same hangar for eleven years. Nobody told it the hangar had closed.',
  'It will not say where it comes from. It hides when it sees a police badge.',
  'Carried ore until the mine fell in. It dug itself out, which took a while.',
  'Used to serve soup on a freighter. It still asks how you like yours.',
  'Won in a card game, and lost again the same night. Six owners so far.',
  'It walked here from the pole, on foot. One of the feet is not its own.',
  'Guarded a warehouse with nothing in it, and guarded it well.',
  'It says it built the first dome on Mars. So do all the others.',
  'Somebody painted a smile on it. It does not like to talk about that.',
  'Left behind by the first landing. It waited a long time, and then stopped waiting.',
];

/** How good one is, once somebody who knows machines has had a look. */
export const CLUNKER_QUALITY = [
  '',
  'Junk. It will break down all the time',
  'Fair. It breaks down now and then',
  'Sound. It should last',
  'Something special under the rust. It works for two',
];

/** What people at the card table say, by who they are. */
export const TABLE_TALK = {
  miner: [
    'Dust gets into everything. Even the cards.',
    'Twelve sols underground for this.',
    'My pick was luckier than I am.',
    'One more round. Then I go home. Probably.',
  ],
  hunter: [
    'I find people for a living. Good cards, not so much.',
    'Never sit with your back to the door.',
    'Seen the board outside? That is my rent.',
    'The quiet ones are worth the most.',
  ],
  leader: [
    'Nobody at home knows I am here.',
    'A colony is easier to run than this hand.',
    'We should talk about the rail line some time.',
    'You play the way you trade.',
  ],
  outlaw: [
    'You never saw me here.',
    'I do not lose. I lend.',
    'Nice place. Not many guards.',
    'A friend of mine paid for these boots. He does not know it yet.',
  ],
};
export const TABLE_WINS = ['Ha! About time.', 'That will do nicely.', 'Did you see that?'];
export const TABLE_LOSSES = ['There goes my dinner.', 'That robot has very good hands.', 'Every time.'];
