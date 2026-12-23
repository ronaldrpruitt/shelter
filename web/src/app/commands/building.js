// Building things, here and out there.
import { isPlacedByHand } from '../../content/buildings.js';
import { sim } from '../../data/sim.js';
import { isOverlayOpen } from '../../view/overlays.js';

export const buildingCommands = (game) => {
  const { ui, world, placement } = game;
  const attemptAndClose = (refusal, news) => {
    const worked = game.attempt(refusal, news);
    if (worked) ui.close();
    return worked;
  };
  /** The build window stays where it is, ready for the next order. Any other window closes. */
  const order = (refusal, news) => {
    if (ui.sheet !== 'build') return attemptAndClose(refusal, news);
    const worked = game.attempt(refusal, news);
    if (worked) ui.showBuildMenu(ui.tabs.build);
    return worked;
  };
  return {
    build(type, tier, kind) {
      const plan = { type: Number(type), tier: Number(tier), kind };
      if (isPlacedByHand(kind)) {
        placement.begin(plan);
        return;
      }
      if (!order(sim.build(plan.type, plan.tier), 'Construction started')) return;
      const project = game.state.projects.at(-1);
      if (project && !ui.sheet) world.focus(project.id, false);
    },
    placeHere: () => placement.confirm(),
    moveBuilding: (id) => placement.beginMove(game.state.modules.find((m) => m.id === id)),
    upgrade: (id) => order(sim.upgrade(id), 'Upgrade started'),
    buildHumanoid: () => game.attempt(sim.buildHumanoid(), 'The robot bay is on it'),
    /** Extra materials, and it is done in two sols. */
    rush(id) {
      if (isOverlayOpen()) game.carryOn();
      game.attempt(sim.rush(id), 'Everyone is on it. Ready in 2 sols');
    },
    upgradeVehicle: () => order(sim.upgradeVehicle(), 'The workshop is on it'),
    outpost: (site, name) => attemptAndClose(sim.outpost(site, name), `${name} started`),
  };
};
