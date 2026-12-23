// The two screens before the game: the title, and where to land.
import { LANDING_SITES, TERRAIN_DEFENCE } from '../content/landing-sites.js';
import { siteName } from '../viewmodel/format.js';
import { each, esc } from './html.js';

export function titleView(save) {
  const resume = () =>
    `<button class="go" data-do="resume">Continue at sol ${save.sol}<small>${esc(save.site)}</small></button>`;
  const start = save
    ? '<button class="quiet" data-do="pickSite">Start a new colony</button>'
    : '<button class="go" data-do="pickSite">Choose where to land</button>';
  return `<section class="title"><h1>Shelter</h1><p>Land with seven people and a robot. Grow a town. Win over the neighbours, or beat them, and find out what Mars is hiding.</p>
    <div class="stack">${save ? resume() : ''}${start}</div></section>`;
}

export function landingView(sites) {
  const order = Object.keys(LANDING_SITES);
  const sorted = [...sites].sort((a, b) => order.indexOf(a.id) - order.indexOf(b.id));
  const card = ({ id, name, defence }) => {
    const [difficulty, character] = LANDING_SITES[id];
    return `<button data-do="land|${id}" style="--pic:url(map/${id}.jpg)"><em>${difficulty}</em><b>${esc(siteName(name))}</b><span>${character}. ${TERRAIN_DEFENCE[defence]}</span></button>`;
  };
  return `<section class="landing"><header><h2>Pick a landing site</h2></header><div class="places">${each(sorted, card)}</div></section>`;
}
