// Everything the screens say about buildings.
/** What it does, then why anybody would want one. */
export const BUILDING_TEXT = {
  Generator: ['Makes power from sunlight.', 'Build more when power shows a minus.'],
  LifeSupport: ['Recycles your water, so less is lost.', 'Build or upgrade it when water shows a minus.'],
  Habitat: ['Bunks for four people.', 'Anybody who wants to join you needs one. Robots do not.'],
  Greenhouse: ['Grows food while people work inside.', 'Good farmers grow more.'],
  Workshop: ['Builds and repairs everything.', 'Nothing gets built when it is empty.'],
  Laboratory: ['Studies what your teams bring home.', 'Each breakthrough gives you something new.'],
  FuelPlant: ['Makes fuel.', 'Every trip and mission burns some.'],
  CommsArray: ['Talks to Earth.', 'Without it nobody knows you are alive.'],
  Infirmary: ['Heals wounds twice as fast.', 'With one, wounds from a fight do not kill.'],
  RadiationShelter: [
    'Rooms dug under the rock.',
    'Safe from flares and most radiation. Fighters are tougher, and raiders need longer to break anything.',
  ],
  StorageDepot: ['Holds more materials and food.', 'Build one when your stores say Full.'],
  VehicleBay: ['A garage for bigger vehicles.', 'You need it to build the hopper, which flies.'],
  Tunnels: [
    'Passages dug under the base.',
    'Rock keeps out radiation and flares, and raiders need longer to break anything.',
  ],
  Reactor: ['Power day and night.', 'Dust storms do not touch it.'],
  HeatWell: ['Steady power from warm rock.', 'It heats the whole base too, so cold sols cost nothing extra.'],
  Shield: ['Half the shots at your people miss.', 'Meteors burn up against it.'],
  Turret: ['A gun that shoots raiders by itself.', 'It needs power. You choose where it stands.'],
  Barracks: ['Your guards learn twice as fast.', 'It also makes the better rifles and suits.'],
  Barricade: ['A bank of rock to fight from behind.', 'Guards near it get hit about half as often.'],
  Watchtower: [
    'Watches the hills by itself. Nobody sits in it.',
    'You see raids 8 sols early, saboteurs get caught more, and guns inside its circle shoot further.',
  ],
  Quarry: [
    'Mines materials and stone at home, every sol.',
    'You can build several. Walls, turrets and other heavy things need stone.',
  ],
  Wall: [
    'A stone wall all the way round.',
    'A rover drives through a fence, but not through this. Raiders have to stop and cut a hole. It moves out by itself when you need more room.',
  ],
  RobotBay: [
    'Builds, stores and charges your robots. Four more charging spots.',
    'They work, learn and fight like people, and need only power.',
  ],
  DronePad: [
    'A drone you can fly yourself.',
    'Find new places and check on far bases. Once anybody has a weapon, it carries a gun and four missiles.',
  ],
};

/** What a better one does that the numbers do not say. Keyed by kind and tier. */
export const UPGRADE_TEXT = {
  Habitat2: 'A real home instead of a landing pod.',
  Habitat3: 'Two floors of flats, with a garden under glass on top.',
  Greenhouse2: 'A glass dome with trees.',
  Greenhouse3: 'Crops stacked up in rings under glass. Bees help the crops, and four people can live inside.',
  LifeSupport2: 'Loses half as much water.',
  Workshop2: 'Builds almost twice as fast, and makes materials out of Mars rock.',
  Laboratory2: 'Studies finds half as fast again.',
  Turret3: 'Two rails and a lightning bolt. Nothing on Mars hits harder or further.',
  FuelPlant2: 'Double the fuel, and bigger tanks.',
  Infirmary2: 'Wounds heal much faster.',
  RadiationShelter2: 'Three quarters less radiation, and tougher fighters.',
  StorageDepot2: 'Holds more than twice as much.',
  StorageDepot3: 'Holds five times as much as the first one.',
  VehicleBay2: 'Your vehicle is ready sooner after each trip.',
  Generator2: 'More power, and batteries for the night.',
  CommsArray2: 'Hears further out.',
  Turret2: 'Bolted to the rock. Shoots further and hits much harder.',
  Barracks2: 'Guards learn 60% faster again.',
  Barricade2: 'Room for two guards.',
  Watchtower2: 'Radar sees raids 12 sols early and covers much more ground.',
  Quarry2: 'Almost twice the materials and twice the stone.',
  Wall2: 'Armour plates, twice as thick. Cutting through takes twice as long.',
  RobotBay2: 'Two storeys, chargers for ten, and repairs go faster.',
  Tunnels2: 'People live down there too: eight more bunks.',
  DronePad2: 'Longer flights, two drones, and they get shot down half as often.',
};

/** The build list, sorted by what you need. */
export const BUILD_GROUPS = [
  ['Get resources', 'Quarry', 'Generator', 'Greenhouse', 'FuelPlant', 'LifeSupport', 'Reactor', 'HeatWell'],
  ['People and robots', 'RobotBay', 'Habitat', 'Infirmary', 'RadiationShelter', 'Laboratory'],
  ['Work and travel', 'Workshop', 'StorageDepot', 'CommsArray', 'VehicleBay', 'DronePad'],
  ['Defence', 'Turret', 'Watchtower', 'Wall', 'Barracks', 'Shield'],
];

/** The reason for each one, in two or three words. */
export const BUILDING_PURPOSE = {
  Generator: 'Makes power',
  LifeSupport: 'Saves water',
  Greenhouse: 'Grows food',
  Reactor: 'Lots of power',
  HeatWell: 'Steady power',
  Habitat: '4 more bunks',
  Infirmary: 'Heals people',
  RadiationShelter: 'Safe from flares',
  Laboratory: 'Discoveries',
  Workshop: 'Builds faster',
  Quarry: 'Digs materials',
  StorageDepot: 'More room',
  FuelPlant: 'Fuel for trips',
  CommsArray: 'Calls Earth',
  VehicleBay: 'For the hopper',
  DronePad: 'Scouts for you',
  Turret: 'Shoots raiders',
  Watchtower: 'Early warning',
  Wall: 'Slows raiders',
  Barracks: 'Trains fighters',
  RobotBay: 'Builds robots',
  Shield: 'Stops bullets',
};

/** What these are built for. Their tile says how much of it they make. */
export const MAIN_OUTPUT = {
  Quarry: 'Materials',
  Generator: 'Power',
  Greenhouse: 'Food',
  FuelPlant: 'Fuel',
  Reactor: 'Power',
  HeatWell: 'Power',
};

/** One is enough of these: once it stands it gets better, not more. */
export const ONE_IS_ENOUGH = new Set([
  'CommsArray',
  'Laboratory',
  'Infirmary',
  'RadiationShelter',
  'VehicleBay',
  'Barracks',
  'RobotBay',
  'DronePad',
  'Wall',
  'Tunnels',
  'HeatWell',
  'Shield',
]);

/** These go round the edge, towards whoever may attack. */
export const DEFENCES = new Set(['Turret', 'Barricade', 'Watchtower']);

/** The player picks the spot for everything but the wall, which goes all the way round. */
export const isPlacedByHand = (kind) => kind !== 'Wall';

/** Names short enough for a tile. Keyed by kind, or by kind and tier. */
export const SHORT_NAMES = {
  Generator: 'Solar panels',
  LifeSupport: 'Water recycler',
  Habitat: 'Shelter',
  Greenhouse: 'Greenhouse',
  Workshop: 'Workshop',
  Laboratory: 'Lab',
  FuelPlant: 'Fuel plant',
  CommsArray: 'Antenna',
  Infirmary: 'Infirmary',
  RadiationShelter: 'Bunker',
  StorageDepot: 'Storage',
  VehicleBay: 'Vehicle bay',
  Turret: 'Turret',
  Turret2: '50mm cannon',
  Turret3: 'Railgun',
  Reactor: 'Fusion reactor',
  HeatWell: 'Heat well',
  Shield: 'Shield',
  Barracks: 'Barracks',
  Barricade: 'Barricade',
  Watchtower: 'Sensor mast',
  Quarry: 'Quarry',
  Quarry2: 'Stone works',
  Wall: 'Stone wall',
  Wall2: 'Fortress wall',
  RobotBay: 'Robot bay',
  RobotBay2: 'Robot hall',
  DronePad: 'Drone pad',
  Greenhouse2: 'Garden dome',
  LifeSupport2: 'Better recycler',
  Generator2: 'Better panels',
  CommsArray2: 'Big antenna',
  Habitat2: 'Home',
  Habitat3: 'Residence',
  Greenhouse3: 'Biosphere',
  Workshop2: 'Factory',
  Laboratory2: 'Institute',
  FuelPlant2: 'Refinery',
  Infirmary2: 'Hospital',
  RadiationShelter2: 'Deep bunker',
  StorageDepot2: 'Warehouse',
  StorageDepot3: 'Great warehouse',
  VehicleBay2: 'Hangar',
  Barracks2: 'Garrison',
  Barricade2: 'Strong point',
  Watchtower2: 'Radar',
  DronePad2: 'Drone hangar',
  Tunnels: 'Tunnels',
  Tunnels2: 'Underground town',
};
