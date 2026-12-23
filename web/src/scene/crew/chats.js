// People and robots who meet outside sometimes stop for a talk: one walks over, they face each other, and
// they take turns.
import { personalityOf } from '../../content/personalities.js';
import { randomBetween } from '../maths.js';
import { NO_WAY } from './walker.js';

const LOOK_EVERY = 0.5, // seconds between looking for a pair
  EARSHOT = 6, // metres
  APART = 0.9,
  CHANCE = 0.14, // each time they are looked at, for the most sociable pair
  LONGEST_WALK = 10,
  GOODBYE = 1.4,
  MOST_AT_ONCE = 3,
  /** Work that can wait. */
  LIGHT_WORK = /check|watch|point/;

const isWalking = ([job]) => Boolean(job && !job.carry && (job.go || (job.enter && !job.near)));
const canPause = ([job]) => LIGHT_WORK.test(job?.do);

export class Chats {
  constructor(crew) {
    this.crew = crew;
    this.running = new Set();
    this.untilLook = 0;
    this.clock = 0;
  }

  step(dt) {
    this.clock += dt;
    for (const chat of this.running) this.stepChat(chat, dt);
    this.untilLook -= dt;
    if (this.untilLook > 0) return;
    this.untilLook = LOOK_EVERY;
    if (this.running.size < MOST_AT_ONCE) this.lookForPair();
  }

  isFree(person) {
    person.quietUntil ??= this.clock + randomBetween(0, 12);
    const isTaken = person.chat || person.hello > 0 || person.fight || person.c?.infirm;
    if (!person.out || isTaken || this.clock < person.quietUntil) return false;
    return isWalking(person.todo) || canPause(person.todo);
  }

  lookForPair() {
    const everybody = [...this.crew.people.values()];
    if (everybody.some((person) => person.fight)) return;
    const free = everybody.filter((person) => this.isFree(person));
    for (const guest of free) {
      if (!isWalking(guest.todo)) continue;
      const host = free.find((other) => other !== guest && this.wouldTalk(guest, other));
      if (host && this.begin(guest, host)) return;
    }
  }

  wouldTalk(guest, host) {
    if (Math.hypot(guest.x - host.x, guest.z - host.z) > EARSHOT) return false;
    const liking = Math.sqrt(personalityOf(guest.c).sociable * personalityOf(host.c).sociable);
    return Math.random() < CHANCE * liking;
  }

  /** The guest walks over; the host waits. */
  begin(guest, host) {
    const dx = guest.x - host.x,
      dz = guest.z - host.z,
      share = APART / (Math.hypot(dx, dz) || 1),
      { nav } = this.crew,
      spot = share >= 1 ? [guest.x, guest.z] : nav.open(host.x + dx * share, host.z + dz * share, 0.6);
    if (!spot || !nav.free(host.x, host.z)) return false;
    const chat = {
      guest,
      host,
      spot,
      isTalking: false,
      speaker: guest,
      untilTurn: randomBetween(1.5, 3),
      left: randomBetween(8, 16),
      walking: 0,
    };
    guest.chat = host.chat = chat;
    guest.path = null;
    this.running.add(chat);
    return true;
  }

  stepChat(chat, dt) {
    const { guest, host } = chat;
    if ([guest, host].some((person) => !person.out || person.fight || person.hello > 0)) {
      this.end(chat);
      return;
    }
    if (!chat.isTalking) {
      chat.walking += dt;
      if (chat.walking > LONGEST_WALK) this.end(chat);
      return;
    }
    chat.left -= dt;
    chat.untilTurn -= dt;
    if (chat.untilTurn < 0) {
      chat.speaker = chat.speaker === guest ? host : guest;
      chat.untilTurn = randomBetween(1.8, 4);
    }
    if (chat.left < 0) this.end(chat);
  }

  end(chat) {
    this.running.delete(chat);
    for (const person of [chat.guest, chat.host]) {
      person.chat = person.path = null;
      person.quietUntil = this.clock + randomBetween(15, 30) / personalityOf(person.c).sociable;
    }
  }

  /** Somebody has been given something better to do. */
  leave(person) {
    if (person.chat) this.end(person.chat);
  }

  /** Moves one of the two. Returns their speed and what their body is doing. */
  act(person, dt) {
    const { chat } = person,
      other = chat.guest === person ? chat.host : chat.guest;
    if (!chat.isTalking && person === chat.guest) {
      const speed = this.crew.walker.follow(person, chat.spot, dt);
      if (speed === NO_WAY) this.end(chat);
      if (speed > 0) return { speed, action: '' };
      chat.isTalking = speed === 0;
    }
    person.face = [other.x, other.z];
    return { speed: 0, action: this.poseOf(person, chat) };
  }

  poseOf(person, chat) {
    const { talks, listens, waves } = personalityOf(person.c);
    if (!chat.isTalking) return '';
    if (chat.left < GOODBYE) return waves ? 'wave' : 'nod';
    return chat.speaker === person ? talks : listens;
  }
}

export const isSpeaking = (person) => Boolean(person.chat?.isTalking && person.chat.speaker === person);
