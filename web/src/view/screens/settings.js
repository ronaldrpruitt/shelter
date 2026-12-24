import { choices, secondary, tabBar, when } from '../html.js';

const option = (go, title, note) => ({ go, title, note });

const testTools = ({ crew }) => `
  <h3>Time</h3>${choices([
    option('skipSols|1', 'Skip 1 sol', 'See what happens'),
    option('skipSols|10', 'Skip 10 sols', 'Stops if something does'),
  ])}
  <h3>People</h3>${choices([
    option('cheat|people', 'Add 10 people', `${crew.length} now`),
    option('cheat|skills', 'Train everyone', 'Up one level'),
    option('cheat|earth', 'Reach Earth', 'Skip the antenna'),
    option('cheat|robots', 'Add 3 robots', 'Unarmed'),
  ])}
  <h3>Make it happen</h3>${choices([
    option('cheat|raid', 'Raid', 'Right now'),
    option('cheat|prisoner', 'Prisoner', 'Caught one'),
    option('cheat|war', 'War', 'With a hopper'),
    option('cheat|caught', 'Someone caught', 'Go and rescue them'),
    option('cheat|robbed', 'Robbed', 'By your worst neighbour'),
    option('cheat|bids', 'Up for bids', 'Your worst neighbour'),
    option('cheat|plea', 'They want to join', 'Your worst neighbour'),
    option('cheat|ally', 'A close ally', 'Your worst neighbour'),
    option('cheat|revolt', 'Revolt', 'At your worst neighbour'),
    option('cheat|science', 'Breakthrough', 'Next one'),
    option('cheat|map', 'Open the map', 'See everything'),
    option('cheat|flare', 'Solar flare', 'In a few sols'),
    option('cheat|meteor', 'Meteor', 'Next sol'),
    option('cheat|quake', 'Marsquake', 'Next sol'),
    option('cheat|landing', 'A colony lands', 'Next sol'),
    option('cheat|city', 'A finished city', 'With 1000 credits'),
    option('cheat|quiet', 'Lose contact', 'With a second base'),
  ])}`;

/** Somewhere to try things, away from the player's own game. */
function readyMadeView({ isReadyMade, hasReadyMade }) {
  const open = hasReadyMade
    ? option('openReadyMade', 'Go back to it', 'Just as you left it. Your own game is kept')
    : option('openReadyMade', 'Open it', 'With a city, and nearly everything built. Your own game is kept');
  const options = isReadyMade
    ? [
        option('backToOwn', 'Back to my game', 'Just as you left it'),
        option('renewReadyMade', 'Start it afresh', 'What you did here is lost'),
      ]
    : [open];
  return `<h3>Ready-made colony</h3>${choices(options)}`;
}

/** More neighbours for a game that is under way. */
function neighboursView({ neighbours, mostNeighbours }) {
  const isFull = neighbours >= mostNeighbours;
  const note = isFull ? 'There is no room for more' : 'It lands in 2 sols';
  return `<h3>Colonies around you: ${neighbours}</h3>${choices([
    { go: 'addColony', title: 'Add another colony', note, disabled: isFull },
  ])}`;
}

export function settingsView(state) {
  const hidden = state.muted?.length || 0;
  const hintTabs = [
    ['all', 'All'],
    ['few', 'Only urgent'],
  ];
  const testTabs = [
    [0, 'Off'],
    [1, 'On'],
  ];
  const restore = secondary(`Bring back ${hidden} hidden hint${hidden > 1 ? 's' : ''}`, 'unmute');
  return {
    title: 'Settings',
    body: `<h3>Hints at the top</h3>${tabBar('hints', hintTabs, state.hints === 'few' ? 'few' : 'all')}
      ${when(hidden, restore)}
      ${neighboursView(state)}
      <h3>Test mode</h3><p>For trying things out. Everything is free and instant, and nobody dies.</p>
      ${tabBar('testing', testTabs, state.testing ? 1 : 0)}${readyMadeView(state)}${state.testing ? testTools(state) : ''}`,
  };
}
