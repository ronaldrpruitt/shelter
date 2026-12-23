import { choices, secondary, tabBar, when } from '../html.js';

const option = (go, icon, title, note) => ({ go, icon, title, note });

const testTools = ({ crew }) => `
  <h3>Time</h3>${choices([
    option('skipSols|1', 'fast', 'Skip 1 sol', 'See what happens'),
    option('skipSols|10', 'fast', 'Skip 10 sols', 'Stops if something does'),
  ])}
  <h3>People</h3>${choices([
    option('cheat|people', 'crew', 'Add 10 people', `${crew.length} now`),
    option('cheat|skills', 'star', 'Train everyone', 'Up one level'),
    option('cheat|earth', 'sun', 'Reach Earth', 'Skip the antenna'),
    option('cheat|robots', 'robot', 'Add 3 robots', 'Unarmed'),
  ])}
  <h3>Make it happen</h3>${choices([
    option('cheat|raid', 'shield', 'Raid', 'Right now'),
    option('cheat|prisoner', 'lock', 'Prisoner', 'Caught one'),
    option('cheat|war', 'aim', 'War', 'With a hopper'),
    option('cheat|caught', 'eye', 'Someone caught', 'Go and rescue them'),
    option('cheat|call', 'crew', 'Threatened', 'By your worst neighbour'),
    option('cheat|robbed', 'Materials', 'Robbed', 'By your worst neighbour'),
    option('cheat|bids', 'home', 'Up for bids', 'Your worst neighbour'),
    option('cheat|plea', 'home', 'They want to join', 'Your worst neighbour'),
    option('cheat|ally', 'star', 'A close ally', 'Your worst neighbour'),
    option('cheat|revolt', 'crew', 'Revolt', 'At your worst neighbour'),
    option('cheat|science', 'flask', 'Breakthrough', 'Next one'),
    option('cheat|map', 'map', 'Open the map', 'See everything'),
    option('cheat|flare', 'sun', 'Solar flare', 'In a few sols'),
    option('cheat|meteor', 'fast', 'Meteor', 'Next sol'),
    option('cheat|quake', 'map', 'Marsquake', 'Next sol'),
    option('cheat|landing', 'ship', 'A colony lands', 'Next sol'),
    option('cheat|quiet', 'eye', 'Lose contact', 'With a second base'),
  ])}`;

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
      <h3>Test mode</h3><p>For trying things out. Everything is free and instant, and nobody dies.</p>
      ${tabBar('testing', testTabs, state.testing ? 1 : 0)}${state.testing ? testTools(state) : ''}`,
  };
}
