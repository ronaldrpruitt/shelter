import { each, esc, icon, primary, tag, when } from '../html.js';
import { guardPostView } from './shared.js';

export function visitView(visit) {
  if (!visit) return { title: 'Gone', body: '<p>Nothing stands here any more.</p>' };
  const { name, text, makes, staff, needsStaff, isIdle, guardPost, nextSite, outpostId, oneMore } = visit;
  const gain = oneMore.map(({ kind, amount }) => `+${amount} ${kind.toLowerCase()}`).join(', ');
  const product = ({ kind, amount }) => tag(kind, `+${amount} a sol`, { kind });
  return {
    title: esc(name),
    body: [
      `<p>${text}</p><div class="line">${each(makes, product)}${when(staff, tag('crew', esc(staff)))}</div>`,
      when(isIdle, '<p class="bad">Nobody works here, so it makes nothing.</p>'),
      guardPostView(guardPost),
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
      `<button data-do="recentre">${icon('home')}Back to base</button></div>`,
    ].join(''),
  };
}
