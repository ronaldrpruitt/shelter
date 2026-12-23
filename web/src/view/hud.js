// The bars round the edge of the screen.
import { EVENTS_BY_WEIGHT, EVENT_ICONS } from '../content/events.js';
import { toneOf } from '../viewmodel/log.js';
import { $, changeChips, each, esc, icon, when } from './html.js';

/** A flower, the sun, a falling leaf and a flake of frost. */
const SEASON_ICONS = { Spring: 'spring', Summer: 'sun', Autumn: 'autumn', Winter: 'winter' };

const LINK_MS = 6000;
const NOTE_MS = 3000;
const FADE_MS = 500;
const SPEEDS = [
  ['0', 'pause', 'Pause'],
  ['1', 'play', 'Normal speed'],
  ['4', 'fast', 'Fast'],
];
const MAP_SECTIONS = [
  ['map', 'map', 'Map'],
  ['cols', 'shield', 'Colonies'],
  ['places', 'eye', 'Places'],
  ['own', 'build', 'Yours'],
  ['wanted', 'star', 'Wanted'],
];

const speedButton = ([value, iconName, label]) =>
  `<button data-do="speed|${value}" data-speed="${value}" aria-label="${label}">${icon(iconName)}</button>`;
const sectionButton = ([key, iconName, label]) =>
  `<button data-do="section|${key}" data-sec="${key}">${icon(iconName)}${label}</button>`;
const closeButton = (label) =>
  `<button class="x" data-do="dismiss" aria-label="${label}">${icon('close')}</button>`;

export function hudView() {
  return `<header class="top"><div class="stores" id="stores"></div></header>
    <div class="goal" id="goal"></div><div class="pins" id="pins"></div><div class="filters" id="filters"></div><div class="toasts" id="log" aria-live="polite"></div><div class="badges" id="badges"></div>
    <div class="side">
      <button data-do="recentre" aria-label="Centre the base">${icon('home')}</button>
      <button data-do="open|log" aria-label="What happened" id="logbtn">${icon('list')}</button>
      <button data-do="guards" aria-label="Select the guards">${icon('shield')}</button>
      <button data-do="pilot" aria-label="Fly the drone" id="flybtn" hidden>${icon('drone')}</button>
      <button data-do="open|settings" aria-label="Settings" id="cogbtn">${icon('cog')}</button>
    </div>
    <div class="squad" id="squad" hidden></div>
    <nav class="dock"><button data-do="open|build">${icon('build')}Build</button><button data-do="open|crew">${icon('crew')}Crew</button><button data-do="open|map">${icon('map')}Map</button>
      <div class="clock"><button class="when" data-do="open|stock|Power"><b id="sol"></b><small id="season"></small></button><div>${each(SPEEDS, speedButton)}</div></div></nav>
    <nav class="mapdock"><button data-do="close">${icon('home')}Back</button>${each(MAP_SECTIONS, sectionButton)}</nav>
    <section class="sheet" id="sheet" hidden></section><div id="over"></div>`;
}

/** The sol, and what it is like outside. */
export function drawClock({ sol, weather }) {
  $('#sol').textContent = `Sol ${sol}`;
  $('#season').innerHTML = `${icon(SEASON_ICONS[weather.season])}${weather.temp}°C`;
  $('.when').setAttribute('aria-label', `Sol ${sol}. ${weather.season}, ${weather.temp} degrees outside`);
}

function gaugeView(store) {
  const { name, amount, change, trend, lowText, share, description } = store;
  return `<button data-do="open|stock|${name}" class="${name}${lowText ? ' low' : ''}" aria-label="${description}">${icon(name)}<b>${amount}</b><small><em class="${trend}">${change}</em>${when(lowText, ` ${lowText}`)}</small><i style="--f:${share}"></i></button>`;
}

export function drawStores(gauges) {
  const stores = $('#stores');
  stores.style.setProperty('--n', gauges.length);
  stores.innerHTML = each(gauges, gaugeView);
}

function hintMood({ bad, wait, opt }) {
  if (bad) return ' bad';
  return wait || opt ? ' later' : '';
}

function hintView(hint) {
  const arrow = hint.wait && !hint.still ? 'fast' : 'right';
  const hush = `<button class="hush" data-do="mute|${hint.opt}" aria-label="Do not suggest this again">${icon('close')}</button>`;
  return `<div class="tip"><button class="step${hintMood(hint)}" data-do="${hint.do}"><i>${icon(hint.icon)}</i><span><b>${esc(hint.text)}</b>${when(hint.sub, `<small>${esc(hint.sub)}</small>`)}</span>${icon(arrow)}</button>${when(hint.opt, hush)}</div>`;
}

function statusView({ goals, people, robots, approval, warning, underWay, outposts }) {
  const done = goals.filter(Boolean).length;
  const dot = (isMet) => `<i class="${isMet ? 'met' : ''}"></i>`;
  const chip = ({ go, icon: iconName, label, text }) =>
    `<button class="field" data-do="${go}" aria-label="${esc(label)}">${icon(iconName)}${esc(text)}</button>`;
  return `<div class="chips"><button class="dots" data-do="open|goals" aria-label="Goals: ${done} of ${goals.length} done">${each(goals, dot)}</button><button class="field people" data-do="open|crew" aria-label="${people} people and ${robots} robots. ${approval.word}">${icon('crew')}${people}${icon('robot')}${robots}<span class="heart ${approval.mood}" title="${approval.word}">${icon('heart')}</span></button>${when(warning, `<b class="storm">${warning}</b>`)}${each(underWay, chip)}${each(outposts, chip)}</div>`;
}

export function drawGoal(hint, status) {
  $('#goal').innerHTML = hintView(hint) + statusView(status);
}

/** The fight so far, where the hint usually is. */
export function drawBattle(counts, rivalName) {
  const text = counts.coming
    ? `${counts.foes} coming in by ${counts.fly ? 'hopper' : 'rover'}`
    : `${counts.foes} attacking, ${counts.ours} defending`;
  const html = `<div class="step bad"><i>${icon('shield')}</i><span><b>${esc(rivalName)} raid</b><small>${text}</small></span><button data-do="skipFight">Skip</button></div>`;
  const goal = $('#goal');
  if (goal.dataset.said === html) return;
  goal.dataset.said = html;
  goal.innerHTML = html;
}

/** What the map shows, and what the colours mean. */
export function drawFilters({ options }, shareExplored) {
  const button = ({ key, label, icon: iconName, isActive }) =>
    `<button class="f${key}" data-do="only|${key}" aria-pressed="${isActive}">${icon(iconName)}${label}</button>`;
  const html = `<span class="known">Explored<i style="--f:${shareExplored.toFixed(2)}"></i></span>${each(options, button)}`;
  const filters = $('#filters');
  if (filters.dataset.shown === html) return;
  filters.dataset.shown = html;
  filters.innerHTML = html;
}

// ----------------------------------------------------- the bar over the dock ---
function showBar(html) {
  const bar = $('#squad');
  if (!bar) return;
  bar.hidden = !html;
  bar.innerHTML = html;
}

/** Who is taking orders. */
export function drawSquad(people, hint) {
  if (!people.length && !hint) return showBar('');
  const person = ({ id, name }) => `<button data-do="pickOne|${id}">${esc(name)}${icon('close')}</button>`;
  return showBar(
    `${each(people, person)}<p>${hint || 'Tap the ground or a building'}</p>${when(people.length, closeButton('Cancel'))}`,
  );
}

/** Found them: who it is, where, and a way to everything else about them. */
export const drawFound = ({ id, name }, whereabouts) =>
  showBar(
    `<p><b>${esc(name)}</b> ${esc(whereabouts)}</p><button class="put" data-do="open|member|${id}">About them</button>${closeButton('Close')}`,
  );

/** The building in the player's hand: what the colour means, and the button that puts it down. */
export const drawPlacing = (instruction, fits, label) =>
  showBar(
    `<p>${fits ? instruction : 'No room there. Drag it somewhere clear'}</p><button class="put" data-do="placeHere" ${fits ? '' : 'disabled'}>${label}</button>${closeButton('Cancel')}`,
  );

/** Progress and trouble, pinned over buildings: [{ x, y, kind, text, f }]. */
export function drawBadges(badges) {
  const holder = $('#badges');
  if (!holder) return;
  while (holder.children.length < badges.length) holder.append(document.createElement('span'));
  while (holder.children.length > badges.length) holder.lastChild.remove();
  badges.forEach((badge, index) => {
    const element = holder.children[index];
    element.className = badge.kind;
    element.style.setProperty('--f', badge.f ?? 1);
    if (element.textContent !== badge.text) element.textContent = badge.text;
    element.style.transform = `translate(${badge.x.toFixed(1)}px,${badge.y.toFixed(1)}px) translate(-50%,-100%)`;
  });
}

/** One small line at a time. Something less important never pushes out something that matters more. */
export function showNews({ kind, text, go, fx }) {
  const holder = $('#log');
  const weight = EVENTS_BY_WEIGHT.indexOf(kind);
  if (!holder || weight < 0) return;
  const current = holder.firstChild;
  const isOutranked = current && Number(current.dataset.weight) < weight;
  if (isOutranked && !current.classList.contains('out')) return;
  const line = document.createElement(go ? 'button' : 'div');
  line.className = `${kind} ${toneOf({ kind, text })}`;
  line.dataset.weight = weight;
  line.innerHTML = `${icon(EVENT_ICONS[kind] || 'check')}<span>${esc(text)}${changeChips(fx)}</span>`;
  if (go) line.dataset.do = go;
  holder.replaceChildren(line);
  const duration = go ? LINK_MS : NOTE_MS;
  setTimeout(() => line.classList.add('out'), duration);
  setTimeout(() => line.remove(), duration + FADE_MS);
}

export const clearNews = () => $('#log')?.replaceChildren();

export function drawUnread(count) {
  const button = $('#logbtn');
  if (button) button.dataset.n = count > 99 ? '99' : count || '';
}
