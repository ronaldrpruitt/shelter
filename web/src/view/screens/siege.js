import { esc, icon, primary, when } from '../html.js';

/** Who is attacking, how strong they are, and a way to go and look at them. */
export const attackerView = ({ id, name, soldiers }) =>
  `<p><b>${esc(name)}</b> is attacking them. ${soldiers}</p>${when(id, `<button data-do="open|map|${id}">See ${esc(name)}</button>`)}`;

/** A friend under attack, seen from a drone. */
export const siegeView = ({ id, name, attacker, left, isHelpThere }) => ({
  title: `${esc(name)} under attack`,
  body: `<p><b class="bad">${esc(attacker.name)}</b> in red. ${attacker.soldiers} ${isHelpThere ? 'Your guards are with them.' : `Help within ${left}.`}</p>`,
  foot: `${when(!isHelpThere, primary('Help them', `open|map|${id}`))}<div class="under"><button data-do="recentre">${icon('home')}Back to base</button></div>`,
});
