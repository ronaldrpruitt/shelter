// The screen while the player flies the drone: gauges, thumb stick and buttons.
import { wholeNumber } from '../viewmodel/format.js';
import { $, icon } from './html.js';

const STICK_RADIUS = 46;
const STICK_DEAD_ZONE = 6;
const NEARLY_HOME = 20;

const isTouchScreen = () => matchMedia('(pointer: coarse)').matches;

function flightView() {
  return `<section class="fly">
    <div class="gaugebar"><span class="Power">${icon('Power')}<i id="flybat"></i></span><span class="hull" id="flyhull" hidden>${icon('shield')}<i></i></span><span id="flyhome">${icon('build')}<svg class="needle" viewBox="0 0 24 24"><path d="M12 3l6 16-6-4-6 4z"/></svg><b></b></span></div>
    <div class="stick" id="stick"><i></i></div>
    <button class="firekey" id="flyfire" data-do="fireMissile" hidden>${icon('aim')}Fire<b></b></button>
    <div class="flykeys"><button data-do="view" aria-label="Change view">${icon('eye')}View</button><button data-do="tag">${icon('map')}Mark</button><button data-do="flyHome" id="flygo">${icon('home')}Return home</button><button id="boost">${icon('fast')}Fast</button></div>
    <p class="flyhint" id="flyhint">${isTouchScreen() ? 'Push the stick to fly' : 'W A S D to fly, Shift to go fast'}</p></section>`;
}

export function openFlightHud(flight) {
  $('#over').innerHTML = flightView();
  connectStick(flight);
  connectBoost(flight);
}

/** Written on the flying screen when there is somewhere to go. */
export function showFlightTarget(name) {
  const takeOver = isTouchScreen() ? 'Push the stick' : 'Press W A S D';
  $('#flyhint').textContent = `It flies to ${name} by itself. ${takeOver} to take over`;
}

function distanceText(flight, target) {
  if (flight.short && flight.range > NEARLY_HOME) return 'Turn back now';
  if (!target) return `${wholeNumber(flight.range)} m`;
  return `${target.name} ${wholeNumber(Math.hypot(target.x - flight.x, target.z - flight.z))} m`;
}

export function drawFlightGauges(flight) {
  if (!$('#flybat')) return;
  const { battery, hull } = flight.state;
  const target = flight.home ? null : flight.aim;
  $('#flybat').style.setProperty('--f', battery);
  $('.gaugebar').classList.toggle('low', flight.short);
  $('#flyhull').hidden = hull >= 1;
  $('#flyhull i').style.setProperty('--f', hull);
  $('#flyhome b').textContent = distanceText(flight, target);
  $('#flyhome').classList.toggle('aim', Boolean(target));
  $('.needle').style.transform = `rotate(${target ? flight.toward(target) : flight.bearing}rad)`;
  $('#flygo').setAttribute('aria-pressed', flight.home);
  $('#flygo').lastChild.textContent = flight.home ? 'Going home' : 'Return home';
  const { missiles, state } = flight;
  $('#flyfire').hidden = !missiles.fight || !state.missiles;
  $('#flyfire b').textContent = state.missiles;
  drawFlightHint(flight);
}

/** Over a fight it says who is who. Otherwise it is gone once somebody takes the stick. */
function drawFlightHint({ missiles, state, touched, home }) {
  const hint = $('#flyhint');
  const canFire = Boolean(missiles.fight) && state.missiles > 0;
  if (canFire) hint.textContent = 'Attackers wear red. Put the ring on them';
  hint.classList.toggle('over-fire', canFire);
  hint.hidden = !canFire && (touched || home);
}

/** How far the thumb is from the middle, never further than the edge of the stick. */
function thumbOffset(event, stick) {
  const box = stick.getBoundingClientRect();
  const x = event.clientX - box.left - box.width / 2;
  const y = event.clientY - box.top - box.height / 2;
  const scale = Math.min(1, STICK_RADIUS / (Math.hypot(x, y) || 1));
  return { x: x * scale, y: y * scale };
}
const axis = (offset) => (Math.abs(offset) < STICK_DEAD_ZONE ? 0 : offset / STICK_RADIUS);

function connectStick(flight) {
  const stick = $('#stick');
  const thumb = $('i', stick);
  let pointerId = null;
  const move = (event) => {
    if (event.pointerId !== pointerId) return;
    const { x, y } = thumbOffset(event, stick);
    thumb.style.transform = `translate(${x}px,${y}px)`;
    flight.home = false;
    flight.stick = { x: axis(x), y: axis(y) };
  };
  const release = (event) => {
    if (event.pointerId !== pointerId) return;
    pointerId = null;
    thumb.style.transform = '';
    flight.stick = { x: 0, y: 0 };
  };
  stick.addEventListener('pointerdown', (event) => {
    pointerId = event.pointerId;
    try {
      stick.setPointerCapture(pointerId);
    } catch {
      // a made-up pointer cannot be captured, and does not need to be
    }
    move(event);
  });
  stick.addEventListener('pointermove', move);
  stick.addEventListener('pointerup', release);
  stick.addEventListener('pointercancel', release);
}

function connectBoost(flight) {
  const button = $('#boost');
  const setBoost = (isOn) => () => {
    flight.boost = isOn;
  };
  button.addEventListener('pointerdown', setBoost(true));
  for (const type of ['pointerup', 'pointercancel', 'pointerleave'])
    button.addEventListener(type, setBoost(false));
}
