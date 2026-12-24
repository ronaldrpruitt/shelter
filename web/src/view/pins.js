// The pins on the map: one button per place, kept over the ground they belong to.
import { groupCrowdedPins, pinLabels } from '../viewmodel/map-pins.js';
import { $, each, esc, icon, placeIcon, when } from './html.js';

/** The click comes just after the finger lifts. */
const CLICK_MS = 60;
const BASE_LABEL = { id: 'base', rank: 0 };

function pinView(label) {
  if (label.id === 'base')
    return `<button class="pin base" data-do="close">${icon('home')}<span>Base</span></button>`;
  const { id, kind, isOurs, caption, unrest, classes, description } = label;
  return `<button class="pin ${classes}" data-do="pin|${id}" aria-label="${esc(description)}">${isOurs ? icon('home') : placeIcon(kind)}<span>${esc(caption)}${when(unrest, `<em>${unrest}</em>`)}</span></button>`;
}

/** A row of buttons for the places that share one spot. */
export const nearbyView = (places) =>
  when(
    places.length,
    `<nav class="nearby">${each(
      places,
      ({ id, kind, name, isCurrent }) =>
        `<button data-do="site|${id}" aria-pressed="${isCurrent}">${placeIcon(kind)}${esc(name)}</button>`,
    )}</nav>`,
  );

export class MapPins {
  #behind = new Map();
  #isHeld = false;

  /** Pins stay where they are while a finger is on one, or it would miss. */
  constructor(root) {
    root.addEventListener('pointerdown', (event) => (this.#isHeld = Boolean(event.target.closest('.pin'))));
    for (const end of ['pointerup', 'pointercancel'])
      addEventListener(end, () => setTimeout(() => (this.#isHeld = false), CLICK_MS));
  }

  /** A pin and the others hidden behind it. */
  crowdAt(id) {
    return [id, ...(this.#behind.get(id) || [])];
  }

  /** The pin you see where this place is: its own, or the one it hides behind. */
  shownFor(id) {
    for (const [leader, others] of this.#behind) if (others.includes(id)) return leader;
    return id;
  }

  clear() {
    const holder = $('#pins');
    if (!holder?.children.length) return;
    holder.innerHTML = '';
    this.redraw();
  }

  /** Makes the next draw start afresh. */
  redraw() {
    $('#pins').dataset.key = '';
  }

  /** `points` are places on the screen: [{ id, x, y, on }]. */
  draw(points, state, { selectedId, filterKey }) {
    const holder = $('#pins');
    if (!holder || this.#isHeld) return;
    const labels = pinLabels(state, selectedId, filterKey).set('base', BASE_LABEL);
    const shown = points.filter((p) => labels.has(p.id)).map((p) => ({ ...p, ...labels.get(p.id) }));
    const key = shown.map(({ id, classes, caption, unrest }) => [id, classes, caption, unrest]).join();
    if (holder.dataset.key !== key) {
      holder.dataset.key = key;
      holder.innerHTML = each(shown, pinView);
    }
    const { hidden, behind } = groupCrowdedPins(shown);
    this.#behind = behind;
    shown.forEach((point, index) => this.#position(holder.children[index], point, hidden));
  }

  #position(element, point, hidden) {
    const isHidden = hidden.has(point.id);
    element.style.visibility = isHidden || !point.on ? 'hidden' : '';
    const others = this.#behind.get(point.id);
    const count = others ? String(others.length + 1) : '';
    if (element.dataset.n !== count) element.dataset.n = count;
    if (isHidden) return;
    element.style.transform = `translate(${point.x.toFixed(1)}px,${point.y.toFixed(1)}px) translate(-50%,-100%)`;
    element.style.zIndex = point.id === 'base' ? 0 : Math.max(1, Math.round(point.y));
  }
}
