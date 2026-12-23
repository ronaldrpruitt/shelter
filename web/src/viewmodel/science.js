// What the lab knows, what is on the bench, and where the rest might be.
import { BREAKTHROUGHS } from '../content/science.js';
import { capitalize, listOf } from './format.js';

export function scienceScreen({ science }) {
  const [current, ...queued] = science.finds;
  const asRow = (field) => (id) => {
    const [iconName, effect, , whereToLook] = BREAKTHROUGHS[id];
    return { name: science.names[id], icon: iconName, note: field === 'effect' ? effect : whereToLook };
  };
  const isUnknown = (id) => !science.known.includes(id) && !science.finds.includes(id);
  return {
    current:
      current == null
        ? null
        : { name: capitalize(science.things[current]), solsLeft: science.sols, share: science.done },
    hasLab: Boolean(science.lab),
    queued: listOf(queued.map((id) => science.things[id])),
    known: [...science.known].reverse().map(asRow('effect')),
    unknown: science.names
      .map((_, id) => id)
      .filter(isUnknown)
      .map(asRow('where')),
  };
}
