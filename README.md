# Beyond Ape

A VR horror game for up to 12 players. You have no legs. You push, swing, climb and throw yourself through the Backrooms with your arms, and something in there is listening.

## [Download the whole game (one ZIP)](https://github.com/thisdudeistuff-wq/-Beyond-Ape/archive/refs/heads/claude/vr-horror-gorilla-tag-5xzjyf.zip)

That link always gives you the newest version of the Unity game, about 480 MB. Then:

1. Right-click the ZIP and choose **Extract All**. Use a new, empty folder with a short name, such as `C:\BeyondApe`.
2. In Unity Hub choose **Add > Add project from disk** and pick the **`unity`** folder inside.
3. Open **Assets > BeyondApe > Scenes > Boot** and press **Play**.

The [set-up guide](unity/README.md) has the Unity version you need and help if something goes wrong.

## Two versions

There are two complete versions in this repository:

- **[Unity](unity/README.md):** a Unity 6.3 project in the `unity` folder, for Quest 2, 3, 3S and PC VR. Open that folder in Unity Hub and press Play. [Set-up guide](unity/README.md).
- **Browser:** described below. It is not in the ZIP above; clone the repository to get its code. There is nothing to install: open the link and press **Enter VR**.

**Plays on:** Quest 2, Quest 3S, Quest 3, and SteamVR headsets on a Windows PC (Chrome or Edge). It is VR only. On a phone, a tablet, a Mac or any other headset, the page explains how to open the game on one that works.

![The lobby](docs/lobby.jpg)

| Yellow Halls | Pipeworks | Drowned Baths |
| --- | --- | --- |
| ![The Lank](docs/yellow.jpg) | ![The Hark](docs/pipes.jpg) | ![The Bather](docs/baths.jpg) |

## Play it

**Host it for friends (about five minutes):** press the button, sign in, and Render builds and runs it. You get an `https://` link that works in a headset.

[![Deploy to Render](https://render.com/images/deploy-to-render-button.svg)](https://render.com/deploy?repo=https://github.com/thisdudeistuff-wq/-Beyond-Ape)

The free plan sleeps when nobody is playing (the first visit then takes about a minute) and forgets saved progress when it restarts. `render.yaml` says how to add storage.

**Run it on your own computer** (Node 22.18 or newer):

```
npm install
npm run build
npm start          # http://localhost:8080
```

Browsers only allow VR on `https://` or `localhost`, so a SteamVR headset on that computer works straight away. For a Quest on the same network, put a tunnel such as `cloudflared tunnel --url http://localhost:8080` in front, or use the Dockerfile on any host with HTTPS.

## Your name, color and lobby code

Type them on the computer beside the arch where you arrive. Poke the keys with a fingertip, or point and pull the trigger. In a headset on a PC, the PC's own keyboard types there too.

- **NAME:** type it, then press `ENTER`.
- **COLOR:** press a number from 0 to 9 for red, green and blue.
- **CODE:** type any code of 3 to 8 letters and numbers, then press `ENTER`. If friends are using it you join them; if not, you open a private lobby with that code.
- **PUBLIC:** takes you to an open lobby.

If no server answers, the game carries on by itself: the lobby and every expedition work solo.

**On SteamVR:** start SteamVR first. In its settings, under OpenXR, make SteamVR the active runtime. Then open the link in Chrome or Edge.

## How to move

| | |
|---|---|
| Move | Put your hands on a surface and push yourself along |
| Jump | Push down hard with both hands |
| Climb | Grip pipes, vines, ladders and shelves |
| Grab, press, throw | Grip; poke buttons with a fingertip or point and pull the trigger |

The other controls depend on what you hold. The menu hand is the left one unless you change it in settings.

| | Quest and other controllers with two face buttons | Valve Index | Vive wands | Bare hands (Quest) |
|---|---|---|---|---|
| Turn | Right stick | Right stick | Sides of the right trackpad | Turn around |
| Chest lamp | Upper face button | Click a stick | Top of a trackpad | Other palm up, pinch |
| Menu | Lower face button, menu hand | `A`, menu hand | Bottom of the trackpad, menu hand | Menu palm up, pinch |
| Push to talk (if turned on) | Lower face button, other hand | `A`, other hand | Bottom of the trackpad, other hand | Always open |

There is no thumbstick walking anywhere.

## What is in it

- **The lobby.** An atrium around a climbing tree (in Unity with a tree house, rope bridges and painted jungle walls), with a gym of things to swing on, a lounge, a shop, a mirror hall, settings, a leaderboard with a Report button beside every player, a party board, a door for every horror map and, in Unity, a night market, a big mine with a cavern to explore, and the Den behind a red mouth. It also has secrets.
- **Lobbies and parties.** Public and private lobbies of up to 12, codes you choose yourself, quick play, parties that travel together, ready-up, a leader who picks the map and difficulty (in Unity the whole lobby votes on both), and removing or muting players. Latecomers can follow a running expedition, and a dropped connection keeps your seat for a minute.
- **Voice.** Proximity chat that fades with distance, echoes in the room you are in and is muffled by walls. In Unity the apes' mouths move with what is said.
- **Three expeditions, and a fourth in Unity**, each with its own puzzles, tapes, amber to collect and hidden rooms:
  - *The Yellow Halls*: restore the power, read the walls, punch in the code. The **Lank** watches from around corners, creeps in from outside your view, cuts off your escape and, in a group, goes for whoever strayed.
  - *The Pipeworks*: bleed the valves in order, fuel the generators, pull two levers together. The **Hark** is blind. Every slap of your hands tells it where you are, and it stops falling for the same decoy twice.
  - *The Drowned Baths*: return the idols and sing back the floor. The **Bather** only moves when nobody is looking. Count who is looking.
  - *The Hollow Harvest* (Unity): a farm at night in thick mist, outdoors, with tall corn, a barn, a mill and a dead tree full of carved heads. The **Husk** stands among the scarecrows and looks like one of them.
- **The building itself** (Unity). Rolling darkness, breath behind you, handprints, faces on the televisions, a friend's voice from an empty room. It gets worse the longer you stay and the more you get done.
- **Being caught.** In Unity the monster drags you to its face and kills you in front of everyone, and a friend can call you back by touching what is left. In the browser version it puts you in a cage that friends can open. The third time you stay.
- **Be the Monster** (Unity): a hunt in which players are the monsters. Four modes: One Player, Two Players, Infection and Shapeshifter. It has a map of its own, the Sanctuary, an abandoned ape park at night, indoors and out. There are two monsters: the Howler, with two big fists, and from level 10 the Skulk, whose right arm is a sword. Everything is done by hand: grab, drag, slam, throw, punch. What is left can be picked up, carried and thrown by anyone.
- **Party games** (Unity): Simon Says, Red Light Green Light, The Floor Is Lava and Hot Potato, for 1 to 12 players. The red machine in the lobby takes you to the Party Room, a separate lobby with its own code and computer, where everybody votes for the next game. Every game has its own map: a TV studio, a giant walled field with a toy that turns her head, a volcano and a diner.
- **The sandbox** (Unity): behind the red button in the lobby. Bring in apes and monsters, turn into any of them, and try the press, the cannon and every takedown. Behind it: a jungle hall with a waterfall and a timed climb, a wind tower that lifts you, toys to throw and stack, and five hidden golden ducks.
- **Loading rooms.** While the game or a map loads you stand inside one of the horror maps, and the lights do not stay on.
- **Amber and cosmetics.** Hats, glasses, scarves and backpacks to buy, wear and admire in the mirror. Fur can be any color, free.
- **Tuned per headset.** Quest 2 runs at 72 frames a second and Quest 3 and 3S at 90, with detail that steps down by itself if a headset falls behind.
- **Comfort.** Snap or smooth turning, vignette, captions for sounds, softer scares, left-handed menu, brightness and quality settings.

## For developers

```
npm run dev         # live-reloading client; also plays with keys or touch, for testing without a headset
npm run check       # type check and tests
npm run build:test  # the same, built into dist-test/; serve it with DIST_DIR=dist-test npm start
npm run build:solo  # static single-player build in dist-solo/, for any plain web host; plays with keys or touch
node tools/loading.mjs  # photograph the maps again for the loading rooms; needs the test build on port 8081
npm run bots -- --n 11 --talk 2 --start yellow    # fill a lobby with simulated players
```

| Folder | What it holds |
|---|---|
| `shared/` | Physics, levels, network protocol, rooms, objectives and monster AI. The same code runs on the server and in the browser when offline. |
| `server/` | Static files, WebSocket lobbies, voice relay, SQLite storage |
| `client/` | three.js renderer, WebXR input, avatars, audio, screens |
| `tools/` | The art and sound pipeline (Blender's Python module and numpy), bots, screenshots |

Server settings (environment variables): `PORT`, `DATA_DIR`, `DIST_DIR`, `ADMIN_TOKEN` (read reports at `/api/reports` with `Authorization: Bearer <token>`), `MAX_PER_IP`.

The server checks every movement against what arms can do, owns all items, puzzles and money, and limits message rates.

## Credits

- Surface scans and several props: [Poly Haven](https://polyhaven.com), CC0. The list is in `tools/art/fetch_polyhaven.py`.
- Fonts: Barlow and Oswald, SIL Open Font License (`client/public/fonts`).
- Apes, monsters, buildings, puzzles, sounds and music were made for this game by the scripts in `tools/`.
- The way of moving follows the approach Another Axiom published for Gorilla Tag. This game is not affiliated with it.
