import { each, esc } from '../html.js';
import { infoCard } from './cards.js';

export function goalsView({ title, goals, supplies }) {
  const goalRow = ({ name, note, progress }) =>
    `<li class="${progress}">${esc(name)}${note && `<small>${esc(note)}</small>`}</li>`;
  return { title, body: `<ol class="goals">${each(goals, goalRow)}</ol>${infoCard(supplies, 'ship')}` };
}
