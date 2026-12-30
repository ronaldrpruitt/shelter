// The two screens before the game: the title, and where to land.
import { LANDING_SITES, TERRAIN_DEFENCE } from '../content/landing-sites.js';
import { siteName } from '../viewmodel/format.js';
import { each, esc } from './html.js';

// A full address: inside a style, a relative one is looked up from the stylesheet's folder.
const pictureOf = (site) => new URL(`map/${site}.jpg`, document.baseURI).href;

export function titleView(save, isReadyMade) {
  const resume = () =>
    `<button class="go" data-do="resume">Continue at sol ${save.sol}<small>${isReadyMade ? 'Ready-made colony' : esc(save.site)}</small></button>`;
  const land = save
    ? '<button class="quiet" data-do="pickSite">Start a new colony</button>'
    : '<button class="go" data-do="pickSite">Choose where to land</button>';
  // a new colony would replace the player's own, which is not the one offered here
  const start = isReadyMade ? '<button class="quiet" data-do="backToOwn">Back to my game</button>' : land;
  return `<section class="title"><h1>Shelter</h1><p>Build a colony on Mars.</p>
    <div class="stack">${save ? resume() : ''}${start}</div></section>`;
}

export function landingView(sites) {
  const order = Object.keys(LANDING_SITES);
  const sorted = [...sites].sort((a, b) => order.indexOf(a.id) - order.indexOf(b.id));
  const card = ({ id, name, defence }) => {
    const [difficulty, character] = LANDING_SITES[id];
    return `<button data-do="land|${id}" style="--pic:url(${pictureOf(id)})"><em>${difficulty}</em><b>${esc(siteName(name))}</b><span>${character}. ${TERRAIN_DEFENCE[defence]}</span></button>`;
  };
  return `<section class="landing"><header><h2>Pick a landing site</h2></header><div class="places">${each(sorted, card)}</div></section>`;
}
