// The C# simulation, running as WebAssembly. Every rule of the game lives behind this file.
let bridge;

export async function loadSim() {
  const { dotnet } = await import(/* @vite-ignore */ new URL('sim/dotnet.js', document.baseURI).href);
  const { getAssemblyExports, getConfig } = await dotnet.create();
  bridge = (await getAssemblyExports(getConfig().mainAssemblyName)).Bridge;
}

// Everyday names, the same on every screen.
const PLAIN_NAMES = {
  'Solar Array': 'Solar panels',
  'Water Reclaimer': 'Water recycler',
  'Hydroponics Bay': 'Greenhouse',
  'Agricultural Dome': 'Garden dome',
  'Inflatable Shelter': 'Shelter',
  'Habitat Ring': 'Big dome',
  'Sabatier Reactor': 'Fuel plant',
  'Deep Space Array': 'Big antenna',
  'Comms Array': 'Antenna',
  'Shielded Quarters': 'Bunker',
  'Storage Depot': 'Storage',
  'Vehicle Bay': 'Vehicle bay',
  'Pressurised Rover': 'Rover',
  'Suborbital Hopper': 'Hopper',
  'Sentry Turret': 'Turret',
  'Drone Pad': 'Drone pad',
  'Sensor Mast': 'Sensor mast',
  'Radar Array': 'Radar array',
  'Robot Bay': 'Robot bay',
  'Fusion Reactor': 'Fusion reactor',
  'Heat Well': 'Heat well',
};
const FULL_NAMES = new RegExp(Object.keys(PLAIN_NAMES).join('|'), 'g');

/** Puts everyday names in a text, and the verb that goes with them. */
const inPlainWords = (text) =>
  text
    .replace(FULL_NAMES, (name) => PLAIN_NAMES[name])
    .replace(/(Solar panels(?: II)?) has/g, '$1 have')
    .replace(/(Solar panels(?: II)?) is/g, '$1 are');

const call =
  (name) =>
  (...args) =>
    bridge[name](...args);
/** Answers a sentence for the screen. */
const say =
  (name) =>
  (...args) =>
    inPlainWords(bridge[name](...args));
/** Answers data. */
const json =
  (name) =>
  (...args) =>
    JSON.parse(inPlainWords(bridge[name](...args)));

export const sim = {
  sites: json('Sites'),
  state: json('State'),
  tick: json('Tick'),
  start: call('New'),
  save: call('Save'),
  load: call('Load'),
  // commands answer '' or the reason they were refused
  build: say('Build'),
  upgrade: say('Upgrade'),
  outpost: say('Outpost'),
  upgradeVehicle: say('UpgradeVehicle'),
  order: say('Order'),
  guardOutpost: say('GuardOutpost'),
  sendGuard: say('SendGuard'),
  callGuardHome: say('CallGuardHome'),
  buildHumanoid: say('BuildHumanoid'),
  rush: say('Rush'),
  launch: say('Launch'),
  teamWorth: json('TeamWorth'),
  lastTrips: json('LastTrips'),
  recallTrip: say('RecallTrip'),
  sendHelp: say('SendHelp'),
  huntGang: say('HuntGang'),
  huntOdds: call('HuntOdds'),
  finishShootout: say('FinishShootout'),
  payGang: say('PayGang'),
  postBounty: say('PostBounty'),
  offerHome: say('OfferHome'),
  post: say('Post'),
  workAt: say('WorkAt'),
  sendDiplomat: say('SendDiplomat'),
  acceptTerms: say('AcceptTerms'),
  sendNeed: say('SendNeed'),
  standDown: say('StandDown'),
  askForHelp: say('AskForHelp'),
  kit: say('Kit'),
  setTesting: call('SetTesting'),
  cheat: say('Cheat'),
  forecast: (rivalId, kind, crew, building = '') => json('Forecast')(rivalId, kind, crew, building),
  sendMission: (rivalId, kind, crew, building = '') => say('SendMission')(rivalId, kind, crew, building),
  ransom: say('Ransom'),
  trade: say('Trade'),
  gift: say('Gift'),
  buyLuxury: say('BuyLuxury'),
  swapLuxury: say('SwapLuxury'),
  sendLuxury: say('SendLuxury'),
  shareDiscovery: say('ShareDiscovery'),
  sendPerson: say('SendPerson'),
  engrave: say('Engrave'),
  sellLuxury: say('SellLuxury'),
  shareWithPeople: say('ShareWithPeople'),
  makeKeepsake: say('MakeKeepsake'),
  propose: say('Propose'),
  letThemJoin: say('LetThemJoin'),
  speak: json('Speak'),
  takeAtWord: say('TakeThemAtTheirWord'),
  bid: say('Bid'),
  buy: say('Buy'),
  declareWar: say('DeclareWar'),
  sendDrone: say('SendDrone'),
  prisoner: say('Prisoner'),
  takeOff: say('TakeOff'),
  below: json('Below'),
  fly: json('Fly'),
  strike: json('Strike'),
  armDrones: say('ArmDrones'),
  tag: call('Tag'),
  land: call('Land'),
  raidBegin: json('RaidBegin'),
  raidJoin: call('RaidJoin'),
  raidStep: json('RaidStep'),
  raidEnd: json('RaidEnd'),
};
