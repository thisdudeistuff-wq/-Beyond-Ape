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
| Services Core / Authentication | 1.18.0 / 3.7.3 | the optional account server |
| Epic Online Services | 6.3.2 | internet play. Not in the download: see [Turn on internet play](#4-turn-on-internet-play) |
| Unity UI (with TextMesh Pro) | 2.0.0 | menus |
| Multiplayer Play Mode / Test Framework | 2.0.2 / 1.6.0 | testing |

## 2. Open and play

1. [Download the game](https://github.com/thisdudeistuff-wq/-Beyond-Ape/archive/refs/heads/claude/vr-horror-gorilla-tag-5xzjyf.zip) (one ZIP, about 480 MB, the same as **Code > Download ZIP** on GitHub) and unzip it into a new, empty folder, or clone the repository.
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
| 1 / 2 / 3 / 4 / 5 | left hand up / right hand up (both: 1 and 2) / clap / arms wide / hands on your head, for Simon Says |

These keys work in the Editor and in development builds, not in a finished build.

### If you can't move

- **Look at the version first.** It is at the bottom of the loading screen, for example "Version 5.1". If it shows an older number, or none, Unity has an old copy open: check the folder under the project's name in Unity Hub.
- **You opened several maps at once and dragged them apart.** They all stand in the same place, so that looks like the natural thing to do, and up to version 1.6 it froze you in every map you had moved: the game believed you were outside the map and put you back many times a second. Since version 1.7 a moved map is put back in its place when you play, and your scene keeps the layout you gave it.
- **Unity's physics may be off.** Unity can run a project with no physics at all, and then no floor or wall is solid. Open **Edit > Project Settings > Physics** and look at **GameObject SDK**. It must say **PhysX**. If you change it, close Unity and open the project again. Since version 1.5 the game checks this by itself, offers to repair it, and moves you with its own copy of the floors and walls until then.
- **Click the game picture first.** Unity only sends keys to it once it has been clicked.
- **A headset is plugged in or SteamVR is open, but you want the keyboard:** lay the headset down for a few seconds and press W. VR switches off and the keyboard takes over until you next press Play. To skip VR every time, tick **Beyond Ape > Play Without Headset**.
- **You are wearing the headset:** there is no stick walking. Pick up both controllers, touch the floor in front of you, pull it back past you, lift that hand and swap. You can stand or sit. In version 1.5 and older, arms that hung below the game's floor were switched off, which left anyone standing up straight frozen; version 1.6 fixes that.
- **You are still in the loading room:** it is a small copy of one of the maps with a name and a loading bar in front of you. You can look around there but not move. If it lasts longer than 30 seconds, the Console says what it is waiting for. After about a minute and a half the game gives up on that place and starts you in a new lobby.
- **Anything else:** the game notices when you should be able to move but can't, frees you after a few seconds, and says why in the Console. If you have not moved for a while, a short line in front of you says what the game sees: the version, the floor and your hands.

If it still happens, keep the game running, open the **Beyond Ape** menu at the top of Unity and choose **Copy Report For Help**. That copies where you are, what is moving you, what is holding you and the last errors, ready to paste to whoever is helping.

### The Night Market and the Amber Mine

**The Canopy**, the lobby, is built around one big tree with a **tree house** in it. Hop up the posts around the trunk or take one of the two rope bridges. Every way out has a coloured sign over it, and the posts at the entrance point to everything. Four doors stand in Departures, one for each horror map.

The lobby has a second hall. Walk through the wide opening to the **Night Market**: shops, a café, chess, places to sit, balconies to climb, and the way into the mine.

**Earn amber:** dig, sell, buy something better, dig deeper.

1. **Dig.** In the mine a pickaxe hangs on your back. Squeeze the grip in the air to take it, then swing it at a rock with something shiny in it. On a keyboard, look at a rock and hold the left mouse button.
   - **Aim for the glowing mark.** A clean hit counts for more, the mark jumps somewhere else, and five clean hits in a row break rocks more than twice as fast. The mark stays on your side of the clump, where you can reach it.
   - **Your pickaxe hand never pushes you away** while it is close to ore. Move with your other hand.
   - **Ore rush.** After a few minutes of digging the whole mine lights up for 40 seconds: everything that was used up is back, and every lump counts double.
2. **Carry.** Every lump goes into your backpack. When it is full you can't collect any more.
3. **Sell.** Take it to a **Crusher** and pull the lever. One stands next to the mine, a second one down in the Great Cavern. It pays amber and XP.
4. **Upgrade** at the **Outfitter**. Harder ore only breaks under a better pickaxe.

| Part of the mine | Ore | Opens for |
|---|---|---|
| The Upper Gallery | coal, copper | everyone |
| The Great Cavern | coal, copper | everyone |
| The Silver Drift | silver, gold, a little copper and coal | 600 amber, level 5 |
| The Heart and the Deep Heart | sapphire, ruby, silver, gold | 3000 amber, level 14 |

**The Great Cavern** is down the tunnel on the left, just inside the mine: a lake with a waterfall, a rope bridge, high rocks with ore on them, and glowing mushrooms that throw you into the air. The mine has 60 places with ore.

**The ores.** Every lump is small, medium or large, and the bigger one is worth more:

| Ore | Small | Medium | Large | Pickaxe |
| --- | --- | --- | --- | --- |
| Coal | 30 | 41 | 51 | Rusty Pick |
| Copper | 60 | 80 | 101 | Silver Pick |
| Silver | 98 | 117 | 137 | Steel Pick |
| Gold | 158 | 195 | 233 | Tungsten Pick |
| Sapphire | 360 | 668 | 975 | Diamond Pick |
| Ruby | 675 | 1065 | 1455 | Heartbreaker |

**The clumps.** Small clumps grow on the walls and give 2 lumps: 85 of 100 are small, 10 medium and 5 large. Large clumps stand on the ground and give 5 lumps: 60 small, 30 medium and 10 large. A clump gets smaller with every lump and grows back after 20 seconds. Ruby only grows in large clumps and takes 3 minutes.

There are six pickaxes, five backpacks (20 to 160 lumps) and five paints. Whatever you can't have yet is chained up, with a padlock and a plate that says what it needs. The host decides what every blow does, so all players see the same ore, and digging faster than your pickaxe allows gives nothing extra.

**Chess.** Two tables, with the full rules. Take a chair on the screen next to the board, then pick a piece up with your hand and put it down; the squares it may go to light up. If nobody is around, press **Play the Caretaker** for a computer player.

**Checkmates.** When you win with a checkmate, the board puts on a show that everybody at the table sees. Press **Checkmates** on the screen next to the board to watch all seven there, buy them and choose yours. The same list is on the **Checkmates** page of the mirror.

| Checkmate | Costs |
|---|---|
| The Long Fall | free |
| Thunderstruck | 900 amber |
| Cold Storage | 1600 amber |
| Coronation | 3200 amber |
| Under The Board | 150 Coins (the Caretaker uses this one on you) |
| Fallen Star | 220 Coins |
| Black Hole | 300 Coins |

**Spawning ore and backpacks.** Open the wrist menu, go to **Mods**, then **Spawn**. It is free for everybody, no mod menu needed. Choose small, medium or large, then press an ore or a backpack and it drops in front of you; everybody in the room sees it and can pick it up and throw it.

- **To wear a backpack**, grab it, hold it behind your shoulder until the controller buzzes, and let go. On a keyboard, clicking it on the page puts it straight on. It holds as much as the real one and is only borrowed: it is gone when you take it off or leave the room. The one you own stays yours.
- **Spawned ore pays nothing.** The Crusher eats it, but only ore you dug gives amber and XP.
- Each player can have 12 spawned things lying about, and a room 48. After that the oldest one goes. It works in the lobby and in the sandbox.

**Mod menus.** The game has three official ones. They are switched on and off on the **Mods** page of the wrist menu.

| | Coins | Adds |
|---|---|---|
| Tinkerer | 400 | longer arms, higher jumps, a glowing trail, night eyes |
| Trickster | 900 | steps in the air, moon gravity, sticky hands, extra speed |
| Architect | 1800 | flying, a grapple, drawing in the air, walking through walls |

Each includes the one before it, and going up only costs the difference. They work in the lobby and in the sandbox. In the horror maps and in Be the Monster they are switched off.

**Coins** buy mod menus, some paints and some clothes. You can [sell them for real money](#selling-coins-for-real-money) in Meta's store. Until that is set up, **the Vault** hands out free test Coins, which stay on your device.

**Your profile** is the **You** page of the wrist menu: player number, level, XP, amber, Coins, pickaxe, backpack, clothes and monsters.

### Going somewhere: the vote

There is no level board. Everyone in the lobby votes on the map and on how scary it gets.

1. **Start a vote** in one of three ways: step into any of the four doors, press **I'm ready** in your menu (the vote starts when more than half of the lobby is ready), or, if you lead the lobby, press **Start a vote** in your menu. On your own, stepping into a door is enough.
2. **Vote.** A screen opens in front of everyone for 30 seconds. Pick one map and one difficulty; you can change your mind until time is up. Stepping into a door also votes for that map. Once everyone has picked both, it ends after 3 seconds.
3. **Most votes win.** Luck settles a tie. If nobody votes, everyone stays in the lobby. Then it counts down from 5 and the whole lobby leaves together.

Closed the screen by accident? Open your menu and press **Vote now**. The leader can call off a vote or a countdown.

### Be the Monster

The red mouth in the lobby, next to the door of the Hollow Harvest, leads to the Den. Press **Go to the Night House** on the screen in there, say yes, and your whole lobby travels to the **Night House**: a lobby of its own, in the animal house of an old zoo. From there you start hunts: rounds in which some of the players **are** the monsters.

**How a hunt starts**

- **Vote for a hunt** at one of the four cages and **for a map** on the big board between them. How scary it is can be picked on the board too. The first vote starts a clock of 30 seconds; when everybody has picked, it ends early.
- **Nobody chooses who the monster is.** When the vote is over the board runs through everyone's names, the lamp over the hall turns to whoever is up, and it stops at one of them. With three or more people, whoever was the monster last time sits the next draw out. In Shapeshifter the board keeps the name to itself and only tells the one it picked. Alone, it is heads or tails.
- **Which monster you would turn into** is up to you: pick it on the screen in the keeper's room, whenever you like.
- **Codes.** Your lobby keeps its code. The computer under **TYPE A CODE HERE** in the keeper's room works like the one in the lobby: type a friend's code to join them, or a new one to open another Night House. Friends can also type your code on the computer in the ordinary lobby and land right there.
- **After a hunt** everybody is back in the Night House and can vote again. The door under **WAY OUT** leads home.

1. **The four hunts.**

| Mode | Monsters | What makes it different |
|---|---|---|
| One Player | 1 | One monster at full strength. Survivors have one life, find amber to call the lift, and get in. |
| Two Players | 2 | The monsters see each other through walls. Nobody gets a second chance. |
| Infection | 1, then more | Whoever dies gets up as a monster. There is no lift: the last apes have to last three minutes. |
| Shapeshifter | 1 | The monster looks and sounds like one of the others until it drops the disguise. A lamp held on its eyes makes them shine, and holding it there longer burns the disguise off. |

2. **The two monsters.** The second unlocks as you level up. You earn XP in every round, on either side.

| Monster | Unlocks at | Strong | Weak |
|---|---|---|---|
| The Howler | level 1 | strong hands and a hard punch | has to get close to hurt anyone |
| The Skulk | level 10 | its right arm is a sword, a long reach, quiet steps | only its left hand can grab |

   The host checks that the level you arrive with allows your monster, and gives you the Howler if it does not. In Infection, everybody who is turned gets up as the monster they picked last.

3. **The maps.** **The Sanctuary** was made for these hunts and is only played here: an abandoned ape park at night, 96 by 96 metres, with a visitor centre, a café, an ape house, a clinic, a wood, a hedge maze, a lake, an aviary and a pit. The three horror maps can be hunted in as well.
4. **Your whole lobby goes there together** and keeps its code, so nobody lands among strangers. Simulated apes fill empty places.
5. **The survivors get a 9 second head start.** Then the monster can use its hands.

#### What the monster can do

There are no powers on buttons. Everything is done with your hands, and nothing happens just because a hand touches something.

| | In a headset | Keyboard and mouse |
|---|---|---|
| Grab | put a hand on them, then squeeze the grip. A hand that was already shut takes hold of nothing | right-hand button (E) |
| Throw or put down | open the hand. If it was moving they fly; if it was still they are put down unhurt | the same button again |
| Slam | drive whoever you hold into the floor or a wall | R while holding them |
| Punch | shut the hand first (or hold the trigger), then hit | R |
| Push | hit with an open hand | |
| The Skulk's sword arm | swing your right arm to cut, or push it point first to stab. The cut goes exactly where the blade goes, at the angle it goes. A full swing cuts right through; a lighter one leaves a wound, and just brushing past only scratches. Grab with the left hand. With the sword in them, take hold with the left and pull: that takes off whatever you hold | T, and Y to stab |
| Disguise (Shapeshifter only) | press the right stick | G |

You can take hold of any part of somebody: head, chest, back, waist, arms, and the left or right side at the bottom. Apes have no legs, so those two sides are what you grab instead. Where a punch or a cut lands decides how much it hurts and what they do. Health comes back after a while without being hit.

**Survivors cannot fight a player's monster.** They run, hide, shut doors, help each other and share what they find. Nobody gets out of a monster's hands by running or waving their arms: it lets go, throws them, or kills them. It cannot hold somebody for ever either. After eight seconds it finishes them by itself.

**In the Sanctuary** survivors can shut doors. The monster has to open them or break them down, and only the monster can smash through boarded-up ones. It can tear fuse boxes out to put out the lights of an area, and survivors can pump the lever to repair them. It can also pick up heavy crates and throw them, or block a way with them.

When the round is over everyone returns to a lobby together, as apes.

#### Takedowns

Where your hands take hold decides how it ends, and the other hand can still change it until it does.

| Hold | What happens |
|---|---|
| the head | the head comes off |
| one arm | that arm comes off |
| both arms | both come off |
| the waist, or chest and waist | the body parts across the middle |
| the front of the chest with both hands | the chest tears open and shows the ribs, the lungs, the heart and the guts. The heart can come out |
| the back with both hands | it splits from top to bottom |
| a swing of the Skulk's sword | cut through right there, at any angle: a slanted piece of a head, half a hand, a shoulder with the arm on it. What lies on the floor, flies past or hangs from your left hand can be cut again, up to six times |
| a stab with the Skulk's sword | thrust it point first and it goes through. Flick your arm to fling them off, or lift them off the ground with it |

After about a second, **pull your hands apart** to tear. What you tore off stays in your hand.

#### Throwing

Squeeze the hand you hold somebody with, swing, and **open it to let go**. They fly the way your hand was going, and how hard they land decides the rest:

- **Softly:** they get up, dazed for a moment, and you can go after them.
- **Hard, or badly twice in a row:** that was it for them.
- **Very hard:** they come apart where they hit.

Anybody in the way goes down too.

The host decides who is held, how, and when, and every headset plays the same thing from that, so everybody finds the same pieces in the same places.

### When a monster gets you

Nobody is put in a cage any more. The monster drags you to its face, and everyone near sees and hears what follows. **Dead is dead:** nobody comes back until the round is over, and until then you watch the others. Only the Sandbox brings everybody back.

**What is left of somebody is real.** It falls, flops, slides and hangs from the hand that has it. Anyone, ape or monster, can grip any piece, carry it, hand it over and throw it. A thrown piece knocks one of the maps' own monsters off whoever it is holding, and a hard enough slap sends a piece flying. In Be the Monster nobody can hurt or stop the monster. Bodies stay where they are until the round ends, for everyone. Only small scraps are cleared away when there are very many of them.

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
- **The power goes out.** Somewhere in a round all of the lights die, the far ends of the building first and your part last, and they stay out for two to three minutes. The monster comes closer while it is dark. Your lamp still works, but the air is thicker and its light fades away before it reaches the far wall. A section whose power you repair in the meantime stays lit. It never happens in the sandbox or in the party games.
- **The Duplicate.** In about one round in three somebody is there twice. It has the name, colour and accessories of one of your friends, moves the way that friend was moving, and says things that friend has said. It comes up to whoever is most alone and stands there. Then it stops pretending. Count your friends, and if one of them is behaving oddly, slap them: a slap unmasks it, and a second one drives it off. Play alone and it looks like you.
- **Seen by everyone near:** darkness that rolls down a corridor and takes your lamp for a moment, fists on a nailed-up door, a face on the televisions, something that runs from one doorway to another.
- **Seen by you alone:** handprints that slap towards you, breath on your neck until you turn round, a figure that stands closer after every blink of the lights.
- **Your friends' voices.** When you are by yourself you may hear the last thing a friend said, from somewhere they are not. That phrase is kept in your headset's memory only, for a few minutes, is never saved, and never comes from somebody you have muted.
- **The monsters take their time.** The Lank draws itself up to its full height and looks at you before it runs, so you know what is coming. The Hark glows from inside and opens its head over yours. You hear something breathing behind you, and the lamps along your way fail while you are being chased.
- **It comes looking for you.** If no monster has been near anybody for a while, it moves closer, always out of sight.

**Gentler scares** in the settings leaves out the worst of this, keeps your lamp on and never uses your friends' voices.

### The sandbox

The **big red button** in the lobby opens a place of its own with no goal and no score. Push it down with a hand; three seconds later you are there. If you lead a lobby, everyone in it comes along, and others can join while you are in there. Pressing it again within the three seconds calls it off.

The screens on the walls do everything, for everybody in there:

| Buttons | What they do |
|---|---|
| Bring in apes | one that stands there, walks around, runs away or fights back, or a whole crowd |
| Bring in monsters | the three from the maps, at most three at a time |
| Monster apes | a Howler or a Skulk that hunts by itself |
| Turn me into | either of the two monster apes, whatever your level, and back |
| The place | freeze everyone, slow motion, low gravity, lights out, faster hits, and new apes for the ones you use up |
| Nothing can hurt me | monsters leave you alone. Only for you |
| Take one apart | every takedown, on the ape nearest to you |
| Clean up, send everyone away, reset | start over |

Around the hall: **the press** (put an ape under it, or stand there yourself), **the range** with a cannon that fires apes at pins, **launch pads**, a mirror, and **the copy**, a dark piece of the Yellow Halls to meet a monster in. The gore level can be changed on the control board.

**Toys.** Balls, rubber ducks, tyres, foam blocks, kegs and melons can be picked up, thrown, and batted about with an open hand. Everybody sees the same bounce. Blocks and kegs can be stacked and stood on. A keg that hits something hard goes up, and takes the kegs beside it along. At most 32 are out at once; after that the one that has been lying there longest is used again.

Past the hall:

- **The Canopy:** an old ape house gone wild, with trees and lianas to climb, a mound, a pond and a waterfall. Nine rings make a timed course; the board there keeps the best times of everyone in the room, and your own best is remembered.
- **The Shaft:** a round tower where the air holds you up. Spread your arms wide to rise, pull them in to drop. Whatever you throw in goes up too.
- **Secrets:** five golden ducks to find and squeeze, and two rooms nobody mentions.

The door with the amber light leads home: whoever leads takes everyone along, anybody else goes alone.

### Party games

The red **PARTY GAMES** machine stands in the lobby. Press its button and it asks: *Do you want to go to the Party Games?* Say yes and your whole lobby travels to the **Party Room**, a separate place to meet.

- **Voting.** Four machines stand by the stage, one for each game. Press **Vote for this** on the one you want. The first vote starts a 30 second clock on the big board, and it ends early once everybody has voted. You can change your mind, and you can also vote for how hard it should be. A tie is settled by chance.
- **Codes.** Your lobby keeps its code in the Party Room. The board shows it. The computer under **TYPE A CODE HERE** works like the one in the lobby: type a friend's code to join them, or a new one to open another Party Room. A Party Room's code also works on the computer in the normal lobby.
- **Who comes along.** Everyone in your lobby, and it stays private if it was. Only in a lobby that is open to everybody does a guest go alone: into a public Party Room if there is one. The others can follow from the machine.
- **After a game** everybody is back in the Party Room and can vote again. To go home, push the green door under **WAY OUT**.

Empty places in a game are filled by computer apes, so it also works alone.

Every game has a scene and a map of its own, used for nothing else:

| Game | Its place (scene) | How it goes |
|---|---|---|
| **Simon Says** | **Studio Nine**, an old TV studio with an audience, a colour floor and a big colour wheel (`SimonSays`) | The Lank stands on the show's stage and calls out what to do: hands up, clap, jump, turn around, get in the ring. Do it only if he says "Simon says". 18 orders, each a little faster. The wheel spins for every order and gives nothing away |
| **Red Light, Green Light** | **Mother's Field**, a giant walled field of sand, 104 metres long, with a painted sky, toys as big as houses and somebody watching from behind the little windows (`RedLight`) | Cross the whole field while the song plays. At the far end stands a giant toy. When the song stops she turns her head around and looks. Whoever still moves goes back to the start and loses a chance. The first one over the line wins |
| **The Floor Is Lava** | **The Crater**, a volcano full of stone pillars to climb (`FloorIsLava`) | The lava comes up eight times, higher every time, and in between you have to touch the ring in the middle again. The first three times cost you one chance at most |
| **Hot Potato** | **The Hot Potato Diner**, open all night, with a kitchen, a potato store and a cold room (`HotPotato`) | Somebody holds a potato with a burning fuse. Touch another ape to pass it on. It cannot come straight back, and the fuse gets shorter every round |

Everyone has three chances (two in Hot Potato), shown as dots in front of you and on the scoreboards on the wall. When the last one is gone the game gets you, and you watch the rest. In Simon Says and Red Light it is the monster that comes over. It uses the takedowns, so your gore setting counts here too. Playing pays coins and XP, and winning pays more.

The host's game decides who moved, who was too slow and who holds the potato, so everyone sees the same result.

### Sound

Hands and bodies sound different on carpet, tile, wood, metal, concrete, glass and in water, and running, jumping and landing have sounds of their own. The room around every sound, and around every voice, is measured from the map while you play: a small room answers a little, a hall answers late, a corridor answers from its far end, and the big pool of the Drowned Baths answers longest of all. Under open sky almost nothing answers. With your head under water everything goes dull, friends' voices included, and a wall or the water's surface between you and a sound muffles it. If footsteps are too quiet, raise **Effects** in the settings.

### Faces

When somebody talks, their ape talks: the mouth opens with the loudness, widens on an "ee", rounds on an "oo" and closes when they stop. Every headset works that out from the voice it receives, so nothing extra is sent. Somebody you have muted keeps their mouth shut.

## 3. Build it

The **Beyond Ape** menu at the top of the Editor:

- **Build And Run On Connected Quest:** needs developer mode on the headset (Meta Horizon phone app > your headset > Developer mode) and a USB cable.
- **Build For Quest:** makes `Builds/Quest/BeyondApe.apk`, for Quest 2, 3 and 3S.
- **"Prefab_command.bat", "CMake" or "path is too long"** in an error means that the folder is too deep for Windows. Before a Quest build the game notices this and offers **Copy And Open It**, which puts a copy right on your drive, for example `C:\BeyondApe-5.1`. Then press the build button again.
- **Build For PC VR (Windows):** makes `Builds/PC/BeyondApe.exe`. Start SteamVR first, with SteamVR as the active OpenXR runtime.
- **Share Quest Build With Friends:** builds for Quest, uploads the build to Meta and gives you a private link. See below.
- **Check Project:** looks for missing scripts, broken references, shader errors and wrong settings, and lists what it finds in the Console.

### Share it with friends through Meta

**Beyond Ape > Share Quest Build With Friends** (Windows). Friends install the game from a link and get your later builds as updates. It isn't in the store and nobody reviews it. Up to 200 people can join, and Meta only lets people of 18 or older join.

1. Set up [internet play](#4-turn-on-internet-play) first, so the build has it inside.
2. Choose the menu item. Unity builds the game, then a text window opens and does the rest. The first time, it installs Meta's own upload tool, asks you to sign in to your Meta developer account, and opens the pages for anything that account still needs: registering as a developer, a developer team, and Meta's distribution agreement.
3. When it says **It is uploaded**, a message with the link is on your clipboard. Send it to your friend privately. Whoever has the link can join.
4. Your friend opens the link, signs in with the Meta account their headset uses, presses Join, then **Install on headset**. A new build can take up to an hour before it installs.

Always share from the same computer. The build is signed with a key that Unity keeps there (`.android\debug.keystore` in your user folder), and Meta refuses updates that are signed with another one. Copy that file along if you change computers. The link stops taking new people 90 days after your last upload; sharing a new build opens it again.

The store itself is something else: Meta reviews every game there, and its content rules don't allow this much gore.

### Selling Coins for real money

The Vault in the Night Market sells four packs of Coins in Meta's store. **Until you finish these steps nobody can be charged**, and the Vault hands out free test Coins. Coins never make anybody stronger in a match.
It works on Quest, in the copy of the game that comes from Meta (the private upload is enough). It does not work in the Unity Editor, in a build copied to the headset by hand, or on SteamVR.

Everything is in **Beyond Ape > Real Money Shop**. The window says what is still missing.

1. **Meta's dashboard.** Paste your **App ID** (API page) into the window and press **Save**. Then on Meta's site:
   - **Monetization > Add-ons**: make four add-ons of the type **Consumable**. The SKUs have to be exact, and the window has a Copy button for each: `coins_250`, `coins_700`, `coins_1500`, `coins_4000`. Set your prices and publish them.
   - **Requirements > Data Use Checkup**: ask for **User ID**, **User Profile** and **In-App Purchases**, and send it in.
   - **Payout and tax details** of your organization, so that Meta can pay you. Meta keeps a share of every sale.
2. **Get Meta's Shop Files.** Unity downloads them from its own package server.
3. **The account server.** Link the project to Unity Cloud, add the two secrets there, and upload the server. [Click by click](Cloud/README.md#setting-it-up).
4. **Test The Account Server.** It says if a secret is missing or wrong. Then build for Quest and upload the build to Meta.

**Try it without paying:** make a **test user** on Meta's site, or give the store a test card, before you let anybody else buy.

| The Vault says | What it means |
|---|---|
| Not for sale yet | This build has no shop: the App ID or Meta's files were missing when it was made. Also on PC. |
| Coins can only be bought in the copy of the game that comes from Meta | The build was copied to the headset by hand. Install it from Meta. |
| The store has no Coins on sale yet | The add-ons aren't published, or a SKU is spelled differently. |
| Meta did not say who you are | The Data Use Checkup isn't approved yet. |
| Coins can be bought once you are connected to the account server | The server isn't uploaded, or the player is offline. |
| You paid, and the Coins are on their way | Meta took the payment and the server hasn't answered yet. The game goes on trying by itself, also after a restart, and never charges twice for the same pack. |

Unity remembers the App ID and the Unity Cloud project on this computer, so the next version of the game has them right away. The **App Secret** belongs only in Unity Cloud's Secret Manager.

## 4. Turn on internet play

Without this step, lobby codes only work between headsets on the same Wi-Fi. The player board and the lobby computer say "Wi-Fi only" while this is the case, and why.

The game plays over the internet with **Epic Online Services**. It is free, there is no server to rent, and players don't need an Epic account. You set it up once, on a Windows PC.

**First, on Epic's site.** Names on the site may differ a little from the ones here.

1. Sign in at [dev.epicgames.com/portal](https://dev.epicgames.com/portal) with an Epic Games account. Epic asks for two-factor sign-in, for the name of an organization (any name you like), and for you to accept the terms of Epic Online Services.
2. **Create Product**, and call it Beyond Ape.
3. Open the product, then **Product Settings**, then the **Clients** tab. Under Client Policies press **Add New Client Policy**, give it a name, and choose the type **Peer2Peer**. Save it.
4. On the same tab press **Add New Client**, give it a name, choose the policy you just made, and save. The site now shows a **Client ID** and a **Client Secret**.
5. **Product Settings** also shows the **Product ID**, **Sandbox ID** and **Deployment ID**. If there are several sandboxes, take one, and the deployment that belongs to it.

**Then, in Unity.** Open **Beyond Ape > Online Play**.

1. Press **Get Epic's Files**. Unity downloads Epic's official add-on (127 MB), checks that it is the real one, and unpacks what the game needs.
2. Paste the five values and press **Save Keys**.
3. Press **Test**. It signs in, opens a lobby and finds it again, or says what is wrong.
4. Press **Play**. When "Wi-Fi only" is gone from the player board, your code works from anywhere.

**Your friends** need the same version of the game and the same five values. Press **Copy For A Friend** and send them the line in a private message. If they open the project in Unity, they press Get Epic's Files and **Paste From A Friend**. If you give them a finished build (`BeyondApe.apk` or the PC folder), everything is already inside, and they do nothing.

Unity remembers the files and the keys on this computer, so the next version of the game has them right away. Both are left out of the project's Git history on purpose: Epic's terms don't allow passing its files on by themselves, and the keys are yours. Don't post them in public.

**It still says "Wi-Fi only"?** The words next to it say what is missing. **Beyond Ape > Online Play** says the same in the box at the top.

| The board says | What to do |
|---|---|
| This copy was made without Epic's files | In Unity: Online Play, **Get Epic's Files**. Then build again. |
| This copy was made without the online keys | In Unity: Online Play, fill in the five values, **Save Keys**. Then build again. |
| "Play On This Wi-Fi Only" is ticked in Unity | Open Online Play and press **Turn Online Play Back On**, or untick it in the Beyond Ape menu. |
| Epic doesn't accept the online keys | One of the five values is wrong. Compare them with Epic's site, save, and press **Test**. |
| The online keys may not open lobbies | On Epic's site, the client needs a policy of the type **Peer2Peer**. |
| Epic's files are missing or don't fit this device | In Unity: Online Play, **Get Epic's Files** again. Then build again. |
| Can't reach the internet | The device is offline, or its network blocks Epic. The game keeps trying by itself. |

Quest builds made before version 4.4 stay Wi-Fi only, whatever the keys are. A finished build only has what was in Unity when it was made. After every change here, **build again** and give your friends the new build.

**Two copies on one computer** are the same player to Epic, so they can't meet over the internet. A Quest and the PC next to it can.

One player's headset runs each lobby. If that player leaves, the others meet in a new lobby by themselves.

**Accounts.** Every player has a permanent Player ID, and level, amber, clothes and monsters belong to it, not to the name. Out of the box the account is kept on the player's own device. To keep accounts on a server that players cannot edit, follow [`Cloud/README.md`](Cloud/README.md). For that the project has to be linked to Unity Cloud: make one at [cloud.unity.com](https://cloud.unity.com), then **Edit > Project Settings > Services > Use an existing cloud project**. Internet play doesn't need this.

**Cheating and mods that aren't ours.** The player who runs the lobby checks what everybody else's headset claims: speed, reach, hits, and, with the account server on, level and unlocked monsters. Somebody who keeps moving faster than anybody can, or hangs in the open air for six seconds without one of the game's own mod menus, is banned from that lobby. The game itself also refuses to start with a known mod loader inside it (MelonLoader, LemonLoader, BepInEx, QuestLoader and a few more). It only looks at its own folder and its own memory.

Whoever is caught gets the **ban screen**: for about nine seconds the game seems to have been taken over. It is only a picture, nothing on the headset or the computer is touched, and the last page says so and says why they were banned. With **soft scares** on, only the last page is shown. To see it in the Editor while the game runs, use **Beyond Ape > Show The Ban Screen**. Nobody can rule out cheating completely: a game on somebody's own headset can always be changed by them.

**Player reports** are saved on the reporter's and the host's devices. To collect them yourself, put the address of a web service that accepts JSON into **Moderation Url** on the `App` prefab.

**Two players on one computer:** tick **Beyond Ape > Play On This Wi-Fi Only** (it unticks itself when you close Unity), then Window > Multiplayer > Multiplayer Play Mode, tick a second player, press Play, and type one player's code on the other's lobby computer.

### If a connection breaks

Nobody is left standing alone. A player whose Wi-Fi drops goes back to the same lobby by themselves. If the host is the one who disappears, the round ends, but the next player in line opens the lobby again and the others meet there. On the same Wi-Fi it keeps its code; over the internet it gets a new one.

## 5. Tests

**Window > General > Test Runner**

- **EditMode:** the project check, plus the arm-movement, monster, puzzle and lobby rules played against the real maps.
- **PlayMode:** starts the game, moves by pushing with the arms, then opens every map, waits for its monster and returns to the lobby.

### Test it in the cloud

`.github/workflows/unity.yml` runs those tests in the real Editor on GitHub's machines, then builds the Quest and Windows versions for you to download. It needs your Unity licence:

1. Sign in to Unity Hub on a computer. That creates a licence file: `C:\ProgramData\Unity\Unity_lic.ulf` on Windows, `/Library/Application Support/Unity/Unity_lic.ulf` on a Mac.
2. On GitHub, open the repository's **Settings > Secrets and variables > Actions** and add three secrets: `UNITY_LICENSE` (everything in that file), `UNITY_EMAIL` and `UNITY_PASSWORD`. Never put them anywhere else.
3. Open **Actions > Unity > Run workflow**. The finished builds appear at the bottom of the run's page.

## Keeping it smooth

On **Auto** (Settings > Game > Detail) the game starts at what each headset can do, and then watches every frame.

| | Quest 2 | Quest 3S | Quest 3 | PC VR |
|---|---|---|---|---|
| Size of the picture at its fullest, next to what the headset asks for | 100% (starts at 94%) | 105% | 120% | 115% |
| The least it may shrink to, as a share of that | 76% | 78% | 74% | 70% |
| Torches that throw shadows | yours | everybody's | everybody's | everybody's |
| Friends' torches at once | 1 | 2 | 2 | 3 |
| Drops, sparks and splinters | 80% | 100% | 100% | 100% |

- **When frames come late,** it takes small steps, four at most. Each one makes the picture slightly smaller and lets simpler models take over a little nearer to you. The edges of the view soften early on, and your own torch loses its shadow last. When it is the processor that is late, it leaves the picture alone and lets far-off players move their fingers and faces less often.
- **When there is room again,** it takes the steps back. If that turns out to be too soon, it waits longer the next time, so the picture does not keep changing.
- **When the headset gets warm,** it says so, and the game eases off until it has cooled down.
- **New surfaces are prepared behind the loading screen,** so the first torch or the first monster does not make the picture stop. The first visit to each place takes a little longer for that.
- **In a loud lobby** each player hears the six nearest voices, which keeps the host's connection free.

**To see how it is doing,** open Settings > Game on the wrist menu. The line at the bottom shows the frame rate, the headset, the size of the picture and whether it is warm.

## How it is set up

You should not need to change any of this. **Check Project** tells you if something is off.

| Setting | Value |
|---|---|
| XR Plug-in Management | OpenXR on for Windows and Android, started with the game, single-pass instanced |
| OpenXR controllers | Oculus Touch, Quest Touch Pro and Plus; on Windows also Valve Index, HTC Vive, Windows Mixed Reality and HP Reverb G2 |
| OpenXR on Android | Meta Quest Support (Quest 2, 3, 3S), Foveated Rendering, and XR Performance Settings, which reports heat |
| Android player | IL2CPP, ARM64, Vulkan, Android 12L (API 32) or newer |
| Rendering | URP Forward, linear colour, 4x MSAA. `Settings/Rendering/Quest` and `PC` hold the two quality levels |
| Speed | The game knows which headset it is on and adjusts itself. See [Keeping it smooth](#keeping-it-smooth) |
| Physics | PhysX. The player is moved by the game itself once per drawn frame, so hands never lag behind the headset, and the game keeps its own copy of each place's floors and walls in case Unity's physics is off |
| Input | Input System only; every binding is in `Settings/Controls` |

| Folder in `Assets/BeyondApe` | |
|---|---|
| `Scenes` | Boot, Lobby, YellowHalls, Pipeworks, DrownedBaths, Sandbox, Sanctuary, PartyRoom, SimonSays, RedLight, FloorIsLava, HotPotato |
| `Scripts/Core` | arm movement, monster thinking, puzzles and prices, with no scene code |
| `Scripts/Runtime` | everything that lives in a scene: player, networking, voice, monsters, UI, sound |
| `Scripts/Editor` | the Beyond Ape menu |
| `Prefabs` | the player rig, network objects, monsters, props, clothes, screens |
| `Art`, `Levels`, `Settings` | meshes, textures, materials, shaders, sounds; walk grids and baked light; project assets |
| `Tests` | EditMode and PlayMode tests |

**To change how movement feels**, open `Prefabs/App`, select the Player Rig, unfold **Feel**, and try values while playing.

The scenes, prefabs and materials were first written by the Python scripts in `tools/unity`. You don't need those scripts: edit everything in Unity as usual. Running them again would overwrite your changes.
