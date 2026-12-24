import { choices, each, esc, primary, progressRow, tag, when } from '../html.js';
import { guardPostView } from './shared.js';

const buildingRow = ({ name, product, does, trouble }) =>
  `<li class="${trouble ? 'off' : ''}"><b>${esc(name)}</b>${product ? tag(product.kind, `+${product.amount}`, { kind: product.kind }) : ''}<small>${trouble || does}</small></li>`;

const homeButton = ({ id, name }) => `<button data-do="bringHome|${id}">Bring ${esc(name)} home</button>`;

export function visitView(visit) {
  if (!visit) return { title: 'Gone', body: '<p>Nothing stands here any more.</p>' };
  const {
    name,
    text,
    makes,
    staff,
    needsStaff,
    isIdle,
    guardPost,
    nextSite,
    outpostId,
    oneMore,
    buildings,
    people,
    hasRail,
    offers,
    work,
  } = visit;
  const gain = oneMore.map(({ kind, amount }) => `+${amount} ${kind.toLowerCase()}`).join(', ');
  const product = ({ kind, amount }) =>
    tag(kind, `${amount < 0 ? '−' : '+'}${Math.abs(amount)} a sol`, { kind });
  return {
    title: esc(name),
    body: [
      `<p>${text}</p><div class="line">${each(makes, product)}${when(staff, `<span>${esc(staff)}</span>`)}${when(hasRail, '<span>Rail line</span>')}</div>`,
      when(isIdle, '<p class="bad">Nobody works here, so it makes nothing.</p>'),
      when(people.length, `<div class="under">${each(people, homeButton)}</div>`),
      guardPostView(guardPost),
      work
        ? `<h3>Being built</h3><div class="jobs">${progressRow(esc(work.name), work.left, work.share)}</div>`
        : '',
      when(offers.length, `<h3>Build here</h3>${choices(offers)}`),
      when(
        buildings,
        `<h3>What stands here</h3><ul class="works">${each(buildings || [], buildingRow)}</ul>`,
      ),
    ].join(''),
    foot: [
      when(
        needsStaff,
        primary(
          `Send ${isIdle ? 'someone to work here' : 'one more'}${gain && `: ${gain}`}`,
          `workAt|${outpostId}`,
        ),
      ),
      '<div class="under">',
      when(nextSite, `<button data-do="visit|${nextSite}">Next place</button>`),
      `<button data-do="recentre">Back to base</button></div>`,
    ].join(''),
  };
}
