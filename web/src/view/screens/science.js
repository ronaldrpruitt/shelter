import { sols } from '../../viewmodel/format.js';
import { each, esc, icon, primary, progressRow, when } from '../html.js';

const row = (className) => (find) =>
  `<div class="place ${className}"><i>${icon(find.icon)}</i><span><b>${esc(find.name)}</b><small>${esc(find.note)}</small></span></div>`;

function benchView({ current, hasLab, known }) {
  if (!current) {
    const idle = known.length
      ? 'The lab has nothing to study right now.'
      : 'Teams bring back finds from their trips. The lab studies them by itself.';
    return `<p>${idle}</p>`;
  }
  const name = esc(current.name);
  if (!hasLab)
    return `<h3>Waiting for a lab</h3><p>${name}</p>${primary('Build a lab', 'open|build|Laboratory1')}`;
  const status = current.solsLeft > 0 ? sols(current.solsLeft) : 'No power';
  return `<h3>In the lab</h3><div class="jobs">${progressRow(name, status, current.share)}</div>`;
}

export function scienceView(science) {
  const { queued, known, unknown } = science;
  return {
    title: 'Discoveries',
    body: [
      benchView(science),
      when(queued, `<p class="sub">Next: ${esc(queued)}</p>`),
      when(known.length, `<h3>Breakthroughs</h3>${each(known, row('Known'))}`),
      when(unknown.length, `<h3>Still out there</h3>${each(unknown, row('Lost'))}`),
    ].join(''),
  };
}
