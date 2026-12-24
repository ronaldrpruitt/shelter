// Hints, and the tools of test mode.
import { sim } from '../../data/sim.js';

export const settingsCommands = (game, commands) => {
  const { ui } = game;
  return {
    mute(topic) {
      (game.meta.muted ||= []).push(topic);
      game.update();
      ui.say('note', 'You will not be told that again. Settings brings it back');
    },
    unmute() {
      game.meta.muted = [];
      game.update({ isScreenFresh: true });
    },
    hints(level) {
      game.meta.hints = level;
      game.update({ isScreenFresh: true });
    },
    testing(value) {
      const isOn = value === '1';
      sim.setTesting(isOn);
      ui.say('note', `Test mode is ${isOn ? 'on' : 'off'}`);
      game.update({ isScreenFresh: true });
    },
    cheat(what) {
      if (what === 'raid' || what === 'prisoner') ui.close();
      const news = sim.cheat(what);
      if (!news) {
        ui.say('fail', 'Not now');
        return;
      }
      if (what !== 'raid') ui.say('note', news);
      game.update();
      if (game.state.raid) commands.alarm();
    },
    addColony() {
      const refusal = sim.inviteColony();
      if (game.attempt(refusal, 'A new colony is on its way. It lands in 2 sols')) ui.fill({ isFresh: true });
    },
    skipSols(count) {
      game.isPaused = false;
      for (let i = 0; i < Number(count) && !game.isPaused && !game.raid && !game.state.over; i++)
        commands.passSol();
      if (ui.sheet === 'settings') game.isPaused = true;
    },
  };
};
