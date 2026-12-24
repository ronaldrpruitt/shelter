// Who goes to another colony, or what is told there. The best choice is picked already, and any other is one tap away.
import { asLabel, sols } from './format.js';
import { whereabouts } from './people.js';

const PURPOSES = {
  talks: { title: 'Who talks to them?', about: 'Experience gets you a better deal.', go: 'sendDiplomat' },
  sale: { title: 'Who asks for a price?', about: 'Experience brings the price down.', go: 'askToSell' },
  move: { title: 'Who moves there?', about: 'They leave for good.', go: 'sendPerson' },
};
const IN_SECURITY = 7;

const personCard = (state, person, chosenId) => ({
  id: person.id,
  name: person.name,
  level: person.experience,
  isChosen: person.id === chosenId,
  notes: [person.order === IN_SECURITY ? 'In security' : whereabouts(state, person)],
});

const lessonScreen = (rival) => ({
  title: 'What do you tell them?',
  about: 'You keep it, and they know it too.',
  choices: rival.lessons.map(({ id, name }) => ({
    go: `shareDiscovery|${rival.id}|${id}`,
    title: name,
    note: '',
  })),
  refusal: rival.giftIn ? `Again in ${sols(rival.giftIn)}` : '',
});

export function envoyScreen(state, rival, { who, person }) {
  if (who === 'lesson') return lessonScreen(rival);
  const { title, about, go } = PURPOSES[who];
  const isMove = who === 'move';
  const able = state.crew.filter((c) => (isMove ? c.canMove : c.canTalk));
  const usual = isMove ? state.luxuries.spareId : rival.diplomatId;
  const chosen = able.find((c) => c.id === person) || able.find((c) => c.id === usual) || able[0];
  const refusal = { talks: rival.noTalks, sale: rival.sale?.why }[who];
  return {
    title,
    about,
    people: able.sort((a, b) => b.experience - a.experience).map((c) => personCard(state, c, chosen?.id)),
    send: {
      label: asLabel(refusal) || (chosen ? `Send ${chosen.name}` : 'Nobody is free right now'),
      go: `${go}|${rival.id}|${chosen?.id}`,
      disabled: Boolean(refusal) || !chosen,
    },
  };
}
