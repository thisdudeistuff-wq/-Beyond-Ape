# Beyond Ape for Unity

The whole game as a Unity project: scenes, prefabs, C# scripts, URP shaders, Unity physics, OpenXR, and Netcode for GameObjects for up to 12 players. It does not use the browser version in any way.

## 1. Install

| What | Version | Where |
|---|---|---|
| Unity Hub | latest | unity.com/download |
| Unity Editor | **6000.3.31f1** (Unity 6.3) | Hub > Installs > Install Editor |
| Android Build Support, with **OpenJDK** and **Android SDK & NDK Tools** | same version | tick it while installing the Editor, or later with the gear > Add modules |
| Windows Build Support (Mono) | same version | only needed if your computer is a Mac |

A newer 6000.3 release should also open it. Unity will ask first; say yes.

Every package installs by itself when the project opens. `Packages/manifest.json` and `packages-lock.json` pin the versions:

| Package | Version | Used for |
|---|---|---|
| Universal Render Pipeline | 17.3.0 | drawing |
| XR Plug-in Management / OpenXR | 4.5.4 / 1.17.1 | headsets |
| XR Interaction Toolkit / XR Core Utilities | 3.5.1 / 2.6.0 | pointing at menus, the player's rig |
| Input System | 1.20.0 | controllers |
| Netcode for GameObjects / Unity Transport | 2.13.1 / 2.7.3 | multiplayer |
| Multiplayer Services / Authentication | 2.3.0 / 3.7.3 | lobby codes over the internet |
| Unity UI (with TextMesh Pro) | 2.0.0 | menus |
| Multiplayer Play Mode / Test Framework | 2.0.2 / 1.6.0 | testing |

## 2. Open and play

1. [Download the game](https://github.com/thisdudeistuff-wq/-Beyond-Ape/archive/refs/heads/claude/vr-horror-gorilla-tag-5xzjyf.zip) (one ZIP, about 310 MB, the same as **Code > Download ZIP** on GitHub) and unzip it into a new, empty folder, or clone the repository.
2. In Unity Hub choose **Add > Add project from disk** and pick the **`unity`** folder inside it, not the folder above.
3. Open it. The first time, Unity imports every texture, sound and shader, which takes a while.
4. Open `Assets/BeyondApe/Scenes/Boot` and press **Play**. Play always starts from Boot, whichever of the game's scenes is open.

**With a headset in the Editor (Windows):** start Quest Link or SteamVR *before* pressing Play, and make it the active OpenXR runtime in its own settings.

**Without a headset:** the keyboard moves a pair of simulated arms through the same physics. There is still no walking.

| Key | |
|---|---|
| W A S D | paddle with your arms (Shift: harder) |
| Space | push down with both hands |
| Right mouse button | look |
| Left mouse button, Q, E | reach and grab |
| M or Tab / F / V | menu / chest lamp / talk |

These keys work in the Editor and in development builds, not in a finished build.

### If you can't move

- **Look at the version first.** The loading screen starts with it, for example "Version 2.3". If it shows an older number, or none, Unity has an old copy open: check the folder under the project's name in Unity Hub.
- **You opened several maps at once and dragged them apart.** They all stand in the same place, so that looks like the natural thing to do, and up to version 1.6 it froze you in every map you had moved: the game believed you were outside the map and put you back many times a second. Since version 1.7 a moved map is put back in its place when you play, and your scene keeps the layout you gave it.
- **Unity's physics may be off.** Unity can run a project with no physics at all, and then no floor or wall is solid. Open **Edit > Project Settings > Physics** and look at **GameObject SDK**. It must say **PhysX**. If you change it, close Unity and open the project again. Since version 1.5 the game checks this by itself, offers to repair it, and moves you with its own copy of the floors and walls until then.
- **Click the game picture first.** Unity only sends keys to it once it has been clicked.
- **A headset is plugged in or SteamVR is open, but you want the keyboard:** lay the headset down for a few seconds and press W. VR switches off and the keyboard takes over until you next press Play. To skip VR every time, tick **Beyond Ape > Play Without Headset**.
- **You are wearing the headset:** there is no stick walking. Pick up both controllers, touch the floor in front of you, pull it back past you, lift that hand and swap. You can stand or sit. In version 1.5 and older, arms that hung below the game's floor were switched off, which left anyone standing up straight frozen; version 1.6 fixes that.
- **You are still in the loading room:** it is a small copy of one of the maps with a name and a loading bar in front of you. You can look around there but not move. If it lasts longer than 30 seconds, the Console says what it is waiting for. After about a minute and a half the game gives up on that place and starts you in a new lobby.
- **Anything else:** the game notices when you should be able to move but can't, frees you after a few seconds, and says why in the Console. If you have not moved for a while, a short line in front of you says what the game sees: the version, the floor and your hands.

If it still happens, keep the game running, open the **Beyond Ape** menu at the top of Unity and choose **Copy Report For Help**. That copies where you are, what is moving you, what is holding you and the last errors, ready to paste to whoever is helping.

### Going somewhere: the vote

There is no level board. Everyone in the lobby votes on the map and on how scary it gets.

1. **Start a vote** in one of three ways: step into any of the three doors, press **I'm ready** in your menu (the vote starts when more than half of the lobby is ready), or, if you lead the lobby, press **Start a vote** in your menu. On your own, stepping into a door is enough.
2. **Vote.** A screen opens in front of everyone for 30 seconds. Pick one map and one difficulty; you can change your mind until time is up. Stepping into a door also votes for that map. Once everyone has picked both, it ends after 3 seconds.
3. **Most votes win.** Luck settles a tie. If nobody votes, everyone stays in the lobby. Then it counts down from 5 and the whole lobby leaves together.

Closed the screen by accident? Open your menu and press **Vote now**. The leader can call off a vote or a countdown.

### Be the Monster

The red mouth in the lobby, next to the door of the Drowned Baths, leads to the Den. The screen on its wall starts a hunt: a round in which some of the players **are** the monsters.

1. **Pick a mode.**

| Mode | Monsters | What makes it different |
|---|---|---|
| One Player | 1 | One monster at full strength. Survivors have one life, find amber to call the lift, and get in. |
| Two Players | 2 | Slower powers, but a howl shows the prey to both. Survivors have two lives. |
| Infection | 1, then more | Whoever dies gets up as a monster. There is no lift: the last apes have to last three minutes. |
| Shapeshifter | 1 | The monster looks and sounds like one of the others until it drops the disguise. A lamp held on its eyes for a moment makes them shine, and a slap then forces it out. |

2. **Pick your monster.** There are three, and new ones unlock as you level up. You earn XP in every round, on either side.

| Monster | Unlocks at | What it is like |
|---|---|---|
| The Howler | level 1 | Loud and fair at everything. |
| The Skulk | level 4 | Thin, pale and quiet. It can vanish for 6 seconds, but one slap puts it down for longer than the others. |
| The Goliath | level 8 | Huge and horned. It takes two slaps to get somebody out of its hands, and nothing stops it while it rages. |

   The host checks that the level you arrive with allows your monster, and gives you the Howler if it does not. Levels are kept in your own save on your headset or PC. In Infection, everybody who is turned gets up as the monster they picked last.

3. **Pick a map and how scary it is**, then **Become the monster** or **Survive one instead**.
4. **You leave for a lobby of its own**, standing in that map. Friends you left behind see the hunt on the Den's screen and on their own, and can join it. If you lead a lobby with others in it, they come along, and a private lobby stays private. After a short wait the hunt begins; simulated apes fill empty places.
5. **The survivors get a 9 second head start.** Then the monster can use its hands: close one on somebody and hold on. Friends can slap it off before the first bite, and a thrown bottle stuns it.

| Button: Quest, Index | Keyboard | The Howler | The Skulk | The Goliath |
|---|---|---|---|---|
| B | 1 | Pounce: a leap where you look | Spring: a longer, higher leap | Charge: a low, fast rush |
| Y (Index: left B) | 2 | Howl: shows you everybody through the walls for a few seconds | Vanish: nobody can see you for 6 seconds, or until you grab somebody or are slapped | Ground slam: throws and dazes everybody within 7.5 metres |
| press the left stick | 3 | Lights out: the lights and lamps around you die | Whisper: the nearest ape hears you behind them, and you see where they are | Rage: for 8 seconds nothing can stop you |
| press the right stick | 4 | Disguise (Shapeshifter only) | Disguise (Shapeshifter only) | Disguise (Shapeshifter only) |

The third power is only for whoever started the round as a monster, not for those who were turned.

When the round is over everyone returns to a lobby together, as apes.

#### Takedowns

Where your hands take hold decides how it ends, and the other hand can still change it until it does.

| Hold | What happens |
|---|---|
| the head | the head comes off |
| one arm | that arm comes off |
| both arms | both come off |
| the waist, or chest and waist | the body parts across the middle |
| the chest with both hands | it splits from top to bottom |
| the chest with one hand | you slam them into the floor |

Once friends have run out of time to slap you off (about a second), **pull your hands apart** to tear, or drive somebody you hold by the chest into the floor or a wall. If you do neither, it happens by itself after about three seconds. What you tore off stays in your hand. Apes have no legs, so the lower half of the body comes off instead of a leg. The other monsters do the same with their own hands, each with its favorites.

#### Throwing

Squeeze the hand you hold somebody with, swing, and **open it to let go**. They fly the way your hand was going, and how hard they land decides the rest:

- **Softly:** they get up, dazed for a moment, and you can go after them.
- **Hard, or badly twice in a row:** that was it for them.
- **Very hard:** they come apart where they hit.

Anybody in the way goes down too. On the keyboard, look where you want to throw and click the right-hand button again.

The host decides who is held, how, and when, and every headset plays the same thing from that, so everybody finds the same pieces in the same places.

### When a monster gets you

Nobody is put in a cage any more. The monster drags you to its face, and everyone near sees and hears what follows. In a normal game you come back after a while, or at once if a friend puts a hand on what is left of you. The third death is final. If a friend calls you back, the pieces come together again.

**What is left of somebody is real.** It falls, flops, slides and hangs from the hand that has it. Anyone, ape or monster, can grip any piece, carry it, hand it over and throw it. A thrown piece knocks a monster off whoever it is holding, and a hard enough slap sends one flying. To call somebody back, put a hand on the biggest piece and **keep it there** for a moment. That does not work while somebody is carrying it.

**Settings > Gore** decides how much of this you see. It is on the settings screen in the lobby and in your wrist menu, and you can change it at any time, even in the middle of a round.

| Level | What you see |
|---|---|
| Tame | A few drops. Cuts are covered over and nothing pours |
| Wild | The usual one. Cuts glisten, blood runs out of them, soaks the fur and collects in puddles |
| Savage | It gushes and sprays, reaches further, and the puddles are bigger |

A hit now stops the picture for a blink, shakes the controllers and throws off chunks that bounce, stick and leave marks. The bigger the hit, the more of it.

Below that you can set the amount of blood from none to 250%, and switch off the insides or the blood on your view. **Gentler scares** keeps every body in one piece, with hardly any blood, less shaking and less volume. All of this counts for your headset only: others see the round the way they have it set.

### What the building does to you

The monster is not the only thing in there. The host's game picks frights by itself, more of them and worse ones the longer you stay, the more of the job is done and the harder the difficulty. It never plays the same one twice in a row, and all of the pretending stops the moment something real is after you.

- **It gets darker where the monster is**, and the whole building loses light with every part of the job you finish. When the lift is called, the lights turn red and a siren starts.
- **Seen by everyone near:** darkness that rolls down a corridor and takes your lamp for a moment, fists on a nailed-up door, a face on the televisions, something that runs from one doorway to another.
- **Seen by you alone:** plaster apes that turn their heads when you look away, handprints that slap towards you, breath on your neck until you turn round, a figure that stands closer after every blink of the lights.
- **Your friends' voices.** When you are by yourself you may hear the last thing a friend said, from somewhere they are not. That phrase is kept in your headset's memory only, for a few minutes, is never saved, and never comes from somebody you have muted.
- **It comes looking for you.** If no monster has been near anybody for a while, it moves closer, always out of sight.

**Gentler scares** in the settings leaves out the worst of this, keeps your lamp on and never uses your friends' voices.

### The sandbox

The **big red button** in the lobby opens a place of its own with no goal and no score. Push it down with a hand; three seconds later you are there. If you lead a lobby, everyone in it comes along, and others can join while you are in there. Pressing it again within the three seconds calls it off.

The screens on the walls do everything, for everybody in there:

| Buttons | What they do |
|---|---|
| Bring in apes | one that stands there, walks around, runs away or fights back, or a whole crowd |
| Bring in monsters | the three from the maps, at most three at a time |
| Monster apes | a Howler, a Skulk or a Goliath that hunts by itself |
| Turn me into | any of the three monster apes, whatever your level, with all its powers, and back |
| The place | freeze everyone, slow motion, low gravity, lights out, powers without waiting, and new apes for the ones you use up |
| Nothing can hurt me | monsters leave you alone. Only for you |
| Take one apart | every takedown, on the ape nearest to you |
| Clean up, send everyone away, reset | start over |

Around the hall: **the press** (put an ape under it, or stand there yourself), **the range** with a cannon that fires apes at pins, **launch pads**, a mirror, and **the copy**, a dark piece of the Yellow Halls to meet a monster in. The gore level can be changed on the control board. The door with the amber light leads home: whoever leads takes everyone along, anybody else goes alone.

### Sound

Hands and bodies sound different on carpet, tile, wood, metal, concrete, glass and in water, and running, jumping and landing have sounds of their own. The room around every sound, and around every voice, is measured from the map while you play: a small room answers a little, a hall answers late, a corridor answers from its far end, and the big pool of the Drowned Baths answers longest of all. If footsteps are too quiet, raise **Effects** in the settings.

## 3. Build it

The **Beyond Ape** menu at the top of the Editor:

- **Build And Run On Connected Quest:** needs developer mode on the headset (Meta Horizon phone app > your headset > Developer mode) and a USB cable.
- **Build For Quest:** makes `Builds/Quest/BeyondApe.apk`, for Quest 2, 3 and 3S.
- **Build For PC VR (Windows):** makes `Builds/PC/BeyondApe.exe`. Start SteamVR first, with SteamVR as the active OpenXR runtime.
- **Check Project:** looks for missing scripts, broken references, shader errors and wrong settings, and lists what it finds in the Console.

## 4. Turn on internet play

Without this step, lobby codes work between headsets on the same Wi-Fi, and nothing else is missing.

1. **Edit > Project Settings > Services**: sign in and link the project to a Unity Cloud project (create one if you have none).
2. In the Unity Cloud dashboard, open that project and make sure **Lobby**, **Relay** and **Authentication** are on.

Codes, public lobbies and joining from anywhere then work, with no server to rent. Unity's free allowance has limits; its pricing page has the current ones.

One player's headset runs each lobby. If that player leaves, the lobby closes and everyone else gets a new one of their own.

**Player reports** are saved on the reporter's and the host's devices. To collect them yourself, put the address of a web service that accepts JSON into **Moderation Url** on the `App` prefab.

**Two players on one computer:** Window > Multiplayer > Multiplayer Play Mode, tick a second player, press Play, and type one player's code on the other's lobby computer.

## 5. Tests

**Window > General > Test Runner**

- **EditMode:** the project check, plus the arm-movement, monster, puzzle and lobby rules played against the real maps.
- **PlayMode:** starts the game, moves by pushing with the arms, then opens every map, waits for its monster and returns to the lobby.

### Test it in the cloud

`.github/workflows/unity.yml` runs those tests in the real Editor on GitHub's machines, then builds the Quest and Windows versions for you to download. It needs your Unity licence:

1. Sign in to Unity Hub on a computer. That creates a licence file: `C:\ProgramData\Unity\Unity_lic.ulf` on Windows, `/Library/Application Support/Unity/Unity_lic.ulf` on a Mac.
2. On GitHub, open the repository's **Settings > Secrets and variables > Actions** and add three secrets: `UNITY_LICENSE` (everything in that file), `UNITY_EMAIL` and `UNITY_PASSWORD`. Never put them anywhere else.
3. Open **Actions > Unity > Run workflow**. The finished builds appear at the bottom of the run's page.

## How it is set up

You should not need to change any of this. **Check Project** tells you if something is off.

| Setting | Value |
|---|---|
| XR Plug-in Management | OpenXR on for Windows and Android, started with the game, single-pass instanced |
| OpenXR controllers | Oculus Touch, Quest Touch Pro and Plus; on Windows also Valve Index, HTC Vive, Windows Mixed Reality and HP Reverb G2 |
| OpenXR on Android | Meta Quest Support (Quest 2, 3, 3S) and Foveated Rendering |
| Android player | IL2CPP, ARM64, Vulkan, Android 12L (API 32) or newer |
| Rendering | URP Forward, linear colour, 4x MSAA. `Settings/Rendering/Quest` and `PC` hold the two quality levels |
| Physics | PhysX. The player is moved by the game itself once per drawn frame, so hands never lag behind the headset, and the game keeps its own copy of each place's floors and walls in case Unity's physics is off |
| Input | Input System only; every binding is in `Settings/Controls` |

| Folder in `Assets/BeyondApe` | |
|---|---|
| `Scenes` | Boot, Lobby, YellowHalls, Pipeworks, DrownedBaths, Sandbox |
| `Scripts/Core` | arm movement, monster thinking, puzzles and prices, with no scene code |
| `Scripts/Runtime` | everything that lives in a scene: player, networking, voice, monsters, UI, sound |
| `Scripts/Editor` | the Beyond Ape menu |
| `Prefabs` | the player rig, network objects, monsters, props, clothes, screens |
| `Art`, `Levels`, `Settings` | meshes, textures, materials, shaders, sounds; walk grids and baked light; project assets |
| `Tests` | EditMode and PlayMode tests |

**To change how movement feels**, open `Prefabs/App`, select the Player Rig, unfold **Feel**, and try values while playing.

The scenes, prefabs and materials were first written by the Python scripts in `tools/unity`. You don't need those scripts: edit everything in Unity as usual. Running them again would overwrite your changes.
