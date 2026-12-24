import { choices, each, esc, primary, when } from '../html.js';

const personCard = ({ id, name, level, isChosen, notes }) =>
  `<button data-do="choosePerson|${id}" aria-pressed="${isChosen}"><b>${esc(name)}</b><small>Level ${level}</small><em>${esc(notes.join(', '))}</em></button>`;

const back = '<div class="under"><button data-do="pickWho|">Back</button></div>';

export function envoyView({ title, about, people, choices: options, refusal, send }) {
  return {
    title,
    body: [
      `<p>${about}</p>`,
      when(refusal, `<p class="warn">${refusal}</p>`),
      when(people, `<div class="team">${each(people || [], personCard)}</div>`),
      when(options, choices(options || [])),
    ].join(''),
    foot: (send ? primary(esc(send.label), send.go, send.disabled) : '') + back,
  };
}
