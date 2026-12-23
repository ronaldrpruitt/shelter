import { changeChips, choices, esc, primary, when } from '../html.js';

const face = (url, name, side) =>
  `<figure class="${side}"><img src="${url}" alt=""><figcaption>${esc(name)}</figcaption></figure>`;

/** The two leaders, what was said, and what you could say. */
export function audienceView(audience, portraitOf) {
  const { id, colony, leader, yours, line, outcome, changes, replies, canSendDiplomat } = audience;
  const next = when(canSendDiplomat, primary('Send a diplomat', `sendDiplomat|${id}`));
  return {
    title: '',
    body: `<div class="faces">${face(portraitOf(''), 'You', 'us')}${face(portraitOf(id), leader, 'them')}</div>
      <p class="said-by">${esc(leader)} of ${esc(colony)}</p>
      ${when(yours, `<blockquote class="yours">${esc(yours || '')}</blockquote>`)}
      <blockquote role="status">${esc(line)}</blockquote>
      ${when(outcome, `<p class="outcome">${esc(outcome || '')}${changeChips(changes)}</p>`)}
      ${when(replies.length, `<div class="replies">${choices(replies)}</div>`)}`,
    foot: `${next}<div class="under"><button data-do="work|">${outcome ? 'Done' : 'Back'}</button></div>`,
  };
}
