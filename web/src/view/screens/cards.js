// Cards that say what is coming, the same wherever they stand.
import { esc, icon, when } from '../html.js';

export function infoCard({ title, line, action }, iconName) {
  const button =
    action &&
    `<div class="needs"><button data-do="${action.go}">${action.label}${icon('right')}</button></div>`;
  return `<div class="ship">${icon(iconName)}<div><b>${title}</b>${when(line, `<p>${esc(line)}</p>`)}${button || ''}</div></div>`;
}
