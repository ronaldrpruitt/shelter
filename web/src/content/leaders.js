// What the leaders of the other colonies say, and what you can say to them. Who they are is never spelled out
// here: it has to be heard in how they talk.

/** Not a mission: nobody is sent. But it opens in the same place. */
export const SPEAK = -2;

export const LEADER_NAMES = [
  'Irina Volkova',
  'Chen Bo',
  'Elsa Lindqvist',
  'Marcus Okafor',
  'Sana Mirza',
  'Tomas Reyes',
  'Yuki Tanabe',
  'Amara Diallo',
  'Viktor Hale',
  'Leila Haddad',
  'Oskar Brandt',
  'Priya Nair',
  'Dmitri Sorokin',
  'Mei Lin',
  'Jonah Pike',
  'Nadia Kovacs',
  'Samuel Adeyemi',
  'Clara Fontaine',
  'Rafael Costa',
  'Ingrid Moe',
  'Hassan Farah',
  'Wanda Zielinska',
  'Kofi Mensah',
];

/** Only shown once your scouts know them inside out. */
export const CHARACTER_NAMES = {
  Vain: 'Loves praise',
  Proud: 'Will not be pushed',
  Honest: 'Says what they think',
  Nervous: 'Scares easily',
  Shrewd: 'Only cares about the deal',
  Admirer: 'Looks up to you',
};

/** What they open with. */
export const OPENINGS = {
  War: {
    Vain: 'Come to surrender to the greatest colony on Mars?',
    Proud: 'We are at war. Say it quickly.',
    Honest: 'I hate this war. But we did not start walking away yet.',
    Nervous: 'Is this a trick? Are your people outside?',
    Shrewd: 'War is expensive. What do you want?',
    Admirer: 'I never wanted to fight you, of all people.',
  },
  TheyRobbedYou: {
    Vain: 'Ah, you again. Come to see how a real colony is run?',
    Proud: 'You look angry. Be careful what you say.',
    Honest: 'I think I know why you are calling.',
    Nervous: 'Oh. Hello. Is... is something wrong?',
    Shrewd: 'Before you start: can you prove anything?',
    Admirer: 'I was hoping you would not hear about it.',
  },
  YouWrongedThem: {
    Vain: 'You did that. To me. Do you know who I am?',
    Proud: 'You have some nerve calling here.',
    Honest: 'What you did was wrong. You know that.',
    Nervous: 'Please, no more. What do you want from us?',
    Shrewd: 'You cost me a lot. I kept a list.',
    Admirer: 'I looked up to you. Why would you do that?',
  },
  TheyThreaten: {
    Vain: 'Mars has room for one great colony. It is not yours.',
    Proud: 'You are on our ground. Leave, or we will make you.',
    Honest: 'I will be straight with you. My people want you gone.',
    Nervous: 'Stay away from us! We have guns, you know!',
    Shrewd: 'It would be a shame if something happened to your mines.',
    Admirer: 'You were my hero once. Now I would rather see you fall.',
  },
  TheyOweAFavour: {
    Vain: 'My most loyal helper! What have you brought me this time?',
    Proud: 'You helped us. I have not forgotten.',
    Honest: 'You did a lot for us. We have done little for you.',
    Nervous: 'Hello again! You are not angry with us, are you?',
    Shrewd: 'Always a pleasure. You give so freely.',
    Admirer: 'We would be lost without you. We tell everybody.',
  },
  Nothing: {
    Vain: 'You may speak. I have a statue to unveil at noon.',
    Proud: 'We need nothing from anybody. But go on.',
    Honest: 'Good to talk. Say what is on your mind.',
    Nervous: 'Hello? Everything is fine here. Why do you ask?',
    Shrewd: 'Time is money. What have you got for me?',
    Admirer: 'It is really you! We all talk about your colony here.',
  },
};

/** What you can say: kind, plain, and a threat. */
export const REPLIES = {
  War: ['You fought well. Let us stop.', 'This helps nobody. Talk to us.', 'Give up, or we finish this.'],
  TheyRobbedYou: [
    'I am sure you never meant to rob us.',
    'You robbed us. We want it back.',
    'Pay up, or we come and take it.',
  ],
  YouWrongedThem: [
    'We are sorry. You deserved better.',
    'We did it. Let us settle it.',
    'Get over it, or get more of it.',
  ],
  TheyThreaten: [
    'A colony like yours has nothing to fear.',
    'We are staying. Let us talk.',
    'Try it, and see what happens.',
  ],
  TheyOweAFavour: [
    'We were glad to help. Now we could use a hand.',
    'We keep helping you. What do we get back?',
    'Pay us back, or you will regret it.',
  ],
  Nothing: [
    'Nobody runs a colony like you do.',
    'We would like to work with you.',
    'Give us supplies, or else.',
  ],
};
export const WAR_REPLY = 'You want a war? You have one.';

/** What they answer, by how they took it. */
const ANSWERS = {
  PaysAll: {
    Vain: 'A leader like me can afford to be generous. Take it all back.',
    Proud: 'We are not thieves. You will have every bit of it.',
    Honest: 'You are right, and I am sorry. Here it is, all of it.',
    Nervous: 'Sorry! Sorry. Take it. Please do not be angry.',
    Shrewd: 'Fine. You are worth more to me as a neighbour. Here.',
    Admirer: 'I am ashamed. Take it all, and please think well of us.',
  },
  PaysSome: {
    Vain: 'I will spare you half. You may thank me later.',
    Proud: 'Half. And we never speak of it again.',
    Honest: 'Some of it is gone already. You can have what is left.',
    Nervous: 'We ate... I mean, here is half. Is half all right?',
    Shrewd: 'Half now, and we call it even.',
    Admirer: 'I got you half of it. My people would not give up the rest.',
  },
  Denies: {
    Vain: 'Rob you? What could you possibly have that I want?',
    Proud: 'Watch who you call a thief.',
    Honest: 'I asked around. Nobody here admits to it.',
    Nervous: 'What mine? I do not know about any mine.',
    Shrewd: 'Sorry, friend. I do not know what you are talking about.',
    Admirer: 'It was not us. I would tell you. Really.',
  },
  Offended: {
    Vain: 'How dare you talk to me like that?',
    Proud: 'I have thrown people out of airlocks for less.',
    Honest: 'Do not talk to me like I am a fool.',
    Nervous: 'I knew it. You are just like the others.',
    Shrewd: 'Sweet words. What are you hiding?',
    Admirer: 'I expected more from you.',
  },
  Pleased: {
    Vain: 'Finally, somebody with taste. I like you.',
    Proud: 'You show respect. I will remember that.',
    Honest: 'That is a good way to put it. Thank you.',
    Nervous: 'Oh, that is... that is nice of you to say.',
    Shrewd: 'I like people who get to the point.',
    Admirer: 'You have no idea what that means to us.',
  },
  WillListen: {
    Vain: 'Send somebody important. I will make time.',
    Proud: 'Send your diplomat. We will hear them, once.',
    Honest: 'Fair enough. Send somebody and we will work it out.',
    Nervous: 'All right. Send one person. Only one!',
    Shrewd: 'Now we are talking. Send somebody who can count.',
    Admirer: 'For you, always. Send somebody over.',
  },
  BacksDown: {
    Vain: 'There is no need for that. I was about to offer anyway.',
    Proud: 'Today you are stronger. Today.',
    Honest: 'We cannot win this. All right.',
    Nervous: 'No, no, no! Whatever you want. Just stay away.',
    Shrewd: 'This costs less than fighting you. Fine.',
    Admirer: 'You scare me now. I did not think you would.',
  },
  Unmoved: {
    Vain: 'Is that all? I am a busy person.',
    Proud: 'Words. Come back when you mean them.',
    Honest: 'I hear you. It changes nothing.',
    Nervous: 'I... I have to go. Goodbye.',
    Shrewd: 'And what do I get out of that?',
    Admirer: 'I need time to think about it.',
  },
  GoesToWar: {
    Vain: 'You threaten me? Then watch how a great leader wins a war.',
    Proud: 'Then it is war. We will see who is still standing.',
    Honest: 'I am sorry you said that. We will fight you, then.',
    Nervous: 'They are coming for us! Everybody, get your guns!',
    Shrewd: 'You just made this easy. It is war.',
    Admirer: 'So that is who you are. Then we fight.',
  },
};

/** What they answer when told that it is their turn to give something. */
const FAVOUR_ANSWERS = {
  PaysAll: {
    Vain: 'Nobody shall say I am not generous. Here.',
    Proud: 'We pay our debts. Take this.',
    Honest: 'You are right. This should have come long ago.',
    Nervous: 'Of course! Sorry! Here, take this.',
    Shrewd: 'Fair is fair. I want you to keep answering when I call.',
    Admirer: 'We saved this for you. I was too shy to send it.',
  },
  PaysSome: {
    Vain: 'A small token. You already had the honour of helping me.',
    Proud: 'This is what we can spare. It is not charity.',
    Honest: 'It is not enough, I know. It is what we have.',
    Nervous: 'We do not have much. Is this all right?',
    Shrewd: 'Call it a first payment.',
    Admirer: 'I wish it was more.',
  },
  Denies: {
    Vain: 'Helping me was its own reward.',
    Proud: 'I never signed anything.',
    Honest: 'We have nothing to spare. That is the truth.',
    Nervous: 'We thought it was a present. Was it not a present?',
    Shrewd: 'You never named a price. That was your mistake.',
    Admirer: 'We would if we could. Next time, I promise.',
  },
};

/** Said when what they asked for arrives. */
export const THANKS = {
  Vain: 'You did well. I shall mention you in my next speech.',
  Proud: 'We will not forget this.',
  Honest: 'Thank you. People here eat and drink because of you.',
  Nervous: 'Oh, thank you! We were so worried.',
  Shrewd: 'Very kind. Very kind indeed.',
  Admirer: 'I knew you would come through for us!',
};

const FAVOUR_OUTCOMES = {
  PaysAll: (name, amount) => `${name} gave you ${amount} materials for all your help`,
  PaysSome: (name, amount) => `${name} gave you ${amount} materials. It is something`,
  Denies: (name) => `${name} gives you nothing for your help`,
};

/** The same in the log, for when the words are forgotten. */
const OUTCOMES = {
  PaysAll: (name, amount) => `${name} said sorry and gave back ${amount} materials`,
  PaysSome: (name, amount) => `${name} gave back ${amount} materials`,
  Denies: (name) => `${name} says it was not them`,
  Offended: (name) => `You offended the leader of ${name}`,
  Pleased: (name) => `The leader of ${name} liked what you said`,
  WillListen: (name) => `${name} will listen to a diplomat for 15 sols`,
  BacksDown: (name, amount) =>
    amount ? `${name} gave you ${amount} materials to leave them alone` : `${name} backed down`,
  Unmoved: (name) => `Your words did nothing at ${name}`,
  GoesToWar: (name) => `${name} answered your threat with war`,
};

/** What they say and what it comes to, by what the talk was about. */
export const answersAbout = (subject, reaction) =>
  (subject === 'TheyOweAFavour' && FAVOUR_ANSWERS[reaction]) || ANSWERS[reaction];
export const outcomeAbout = (subject, reaction) =>
  (subject === 'TheyOweAFavour' && FAVOUR_OUTCOMES[reaction]) || OUTCOMES[reaction];
