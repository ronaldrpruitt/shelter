import { percent, sols } from '../../viewmodel/format.js';
import { amounts, each, esc, icon, primary, progressRow, rushButton, secondary, tag, when } from '../html.js';
import { infoCard } from './cards.js';

function jobView({ solsLeft, share, rush }) {
  const heading = solsLeft == null ? 'Nobody is in the workshop' : `${sols(solsLeft)} left`;
  return `<div class="jobs">${progressRow(heading, percent(share), share, rush ? rushButton(rush) : '')}</div>`;
}

function introView({ job, building, text, repair }) {
  if (job) return jobView(job);
  if (!building.ok) return `<p class="warn">Broken. ${esc(repair)}</p>`;
  return `<p><b>${text[0]}</b> ${text[1]}</p>`;
}

function postsView({ posts, building, staffing }) {
  const post = (name) => `<span class="${name ? '' : 'empty'}">${icon('crew')}${esc(name || 'Empty')}</span>`;
  const bonus = `<p class="good">Skilled people: +${percent(building.bonus)}</p>`;
  return `<div class="posts">${each(posts, post)}</div><p>${staffing}</p>${when(building.bonus > 0, bonus)}`;
}

function candidatesView({ candidates, building }) {
  const button = ({ id, name, level, icon: iconName }) =>
    `<button data-do="post|${id}|${building.id}">${esc(name)}<small>${icon(iconName)}${level}</small></button>`;
  return `<div class="team">${each(candidates, button)}</div>`;
}

function shortcutView({ building, study }) {
  if (!building.ok) return '';
  if (building.kind === 'Laboratory')
    return secondary(study ? `Studying ${esc(study)}` : 'Discoveries', 'open|science');
  return building.kind === 'Barracks' ? secondary('Your security', 'open|crew|guard') : '';
}

function actionsView({ building, canSendStaff, canMove, candidates, upgrade, vehicle, arms }) {
  return [
    when(canSendStaff, secondary(candidates ? 'Done' : 'Send someone in', 'pickTeam')),
    when(canMove, secondary('Move', `moveBuilding|${building.id}`)),
    upgrade ? primary(upgrade.label, `upgrade|${building.id}`, upgrade.disabled) : '',
    arms ? secondary(arms.label, 'armDrones') : '',
    vehicle ? primary(esc(vehicle.label), 'upgradeVehicle', vehicle.disabled) : '',
  ].join('');
}

export function buildingView(screen) {
  if (!screen) return { title: 'Gone', body: '' };
  const { building, name, job, posts, candidates, humanoids, makes } = screen;
  if (!building) return { title: esc(name), body: jobView(job) };
  const bunks = tag('crew', building.bunks, { label: 'bunks' });
  return {
    title: esc(name),
    body: [
      introView(screen),
      `<div class="line big">${amounts(makes, '+')}${amounts(building.uses, '−')}${when(building.bunks, bunks)}</div>`,
      when(posts.length, postsView(screen)),
      candidates ? candidatesView(screen) : '',
      shortcutView(screen),
      humanoids ? infoCard(humanoids, 'robot') : '',
    ].join(''),
    foot: actionsView(screen),
  };
}
