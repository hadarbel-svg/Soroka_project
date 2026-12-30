# Product decisions

Decisions made by Hadar and Shachar. They override behaviour found in the old code.
Add new decisions at the bottom with a date.

## 2026-12-21 / 22 (meeting with Shachar)

### Modes
- **Auto**: the game generates the environment. The clinician sets the **side** (Left / Right / Both), the **counts** (+/- for coins, viruses, chairs) and the **difficulty** (Easy / Medium / Hard). Each difficulty level has **fixed rules defined by us**: which coin sizes appear, the collection order and the spacing. (Updated 2026-12-22.)
- Only **Manual** and **Preset** depend on what the clinician builds.
- **Manual**: the clinician builds an environment by placing objects.
- **Preset** is NOT a fixed sequence of difficulty stages. It is a way for clinicians to **save** an environment built in Manual mode and **load** it later.
  - A saved environment belongs to a specific room (the room scan / guardian it was built in). Positions are stored relative to the room.
  - Loading it in a different room shows a **warning** (it does not refuse).
  - **No timer** in Preset mode.

### Input
- **Clinician set-up uses controllers.**
- **Patient game sessions use hand tracking.**

### Objects and collisions
- **Chairs (static obstacles): no score penalty**, but every collision is still **recorded in the log**.
- Touching an obstacle **with a hand counts as a collision** (not only walking into it).
- Later, last priority: chairs could move when touched, like real chairs.

### Auto-mode difficulty
- **Easy**: regular coins only.
- **Medium**: regular + big coins, collected **in order** (bigger before smaller).
- **Hard**: small, medium and big coins, with collection order and different spacing.
- The final numbers are under "Auto difficulty levels" (2026-12-29).

### End of round
- The End button **saves the round and returns to the menu**.

### Look and feel
- Menus, End button and score panel should match the lab's **Soroka Hands** project (Yoav and Shahd, repo `SpatialRealityLab/SorokaHandsMetrics`): Meta Interaction SDK UI templates styled at runtime (`RehabMenuSkin.cs`).
- The score panel exists but is placed too high above the user's view; it must be placed in view.

### Out of scope
- **Eye tracking is ignored.** The eye-tracking permission request can be removed.

### Logs (2026-12-22)
- One folder per session (`Logs/<participant>/<date_time>/`) with three files: a **50 Hz motion file** for all rounds (head, left hand, right hand, tracked flag per hand, `round_id` column), an **events file** (round start with settings, coins, hits, collisions, round end), and the **round summary** (one row per round). All share the same clock and IDs.
- Every file name and row carries the participant ID.
- Details in docs/ARCHITECTURE.md ("Log format"). Shachar to be informed; change if he objects.

### Core rules (Hadar, 2026-12-22)
- Coin points, for now: regular 1, big 3, small 5. May change (one place: `ObjectRules.cs`).
- A coin touched in the wrong order stays, gives 0 points, and the touch is logged.
- A moving obstacle stays after a hit and can count again after 2 seconds. Auto mode has no moving obstacles.
- Motion is recorded only while a round runs.
- The clinician can type a patient code at game set-up (see "Patient code" under the menus). If it is empty, the logs are named by the date and time the session started. `P001` is never filled in automatically.

### Touch rules (Hadar, 2026-12-22)
The numbers are in one place: `TouchRules.cs`.
- **Hand touch**: the palm or a fingertip (or a controller) is within 3 cm of the object. A hand that the headset does not see cannot touch.
- **Body**: an upright shape, 40 cm wide, from the top of the head to the floor.
- **Repeat hits** (chairs, moving obstacles, wrong-order coins): a new hit needs both that the patient moved away and that 2 seconds passed. Coming back within 2 seconds is the same hit. Viruses disappear, so they count once.
- Hand and body on the same object together are one collision, logged with whichever touched first.
- A touch that is already there when the round starts is ignored until the patient moves away.
- **Objects never start on the player**: at least 40 cm of free space between the body and the object. Each mode starts using this check in its own migration step (Auto 3, Manual 4, Preset 5).
- A chair is its real seat, back and legs, not one big box.
- A moving obstacle stops and turns grey for 2 seconds after a hit, then continues.
- Sounds and effects stay as they were. A coin touched in the wrong order plays a soft, different sound. No vibration.

### Auto mode rules (Hadar, 2026-12-22)
The numbers are in `AutoRules.cs` (the same for every difficulty) and `DifficultyRules.cs`.
- **Start**: the clinician presses Start and hands over the headset. The round begins 5 seconds after the patient raises a bare hand; one hand is enough. The hands must be down for 1 second first, so that putting the headset on does not start it. Taking the headset off, or moving the head more than 40 cm, starts the countdown over.
- **Controllers must be put down** for the round. Meta's "simultaneous hands and controllers" mode was tried on 2026-12-29 so that the clinician could keep holding them, and taken out again: pinching the menu buttons with hands stopped working. Pointing with hands is more important.
- **Coin sizes** are split evenly. Where extra coins go, and the **height** of coins and viruses, depend on the level (see "Auto difficulty levels"). Chairs stand on the floor.
- **Side**: the left or right half of the room, measured from where the patient faces when the round starts, also behind them. Nothing crosses the middle line.
- **Spacing**: replaced in step 8 by one rule per level, see "Auto difficulty levels".
- **Safety boundary**: objects stay inside the scanned floor and also inside the largest rectangle that fits in the headset's safety boundary (the headset does not give the drawn line itself). Without a boundary, only the room scan counts, and a message says so.
- **When not everything fits**: leave out chairs first, then viruses, then coins. The patient's screen shows "Placed 11 of 15", and the log has both numbers.
- Every round has a new random layout. A round needs at least 1 coin and a room scan.
- **Stopping a round**: the End button on the score panel (step 7), or hold Y (left controller) or B (right controller) for 2 seconds.
- **Going back to the menu** during an Auto round ends it and saves it.
- The logs have a fourth file, `objects.csv`: where every object was.
- Between patients, press "New patient" on the main menu, so their rounds do not share a folder.

### Manual mode rules (Hadar, 2026-12-23)
The numbers are in `ManualRules.cs`.
- **Objects**: the clinician places all six kinds by hand (three coin sizes, virus, chair, moving obstacle). No random chairs.
- **Buttons while building**: right thumbstick left/right chooses, A places, B finishes. With the right controller touching a placed object, the side button (held) moves it and the trigger deletes it. The left trigger deletes too. A list of the buttons stays in view, to the left of where the clinician looks (changed after the first headset test).
- **Preview**: a see-through copy in front of the right controller shows exactly where the object will be. It is red where the object isn't allowed: outside the scanned floor or safety boundary, overlapping another object (real shapes), or a chair in real furniture. Coins and viruses may hang above furniture. A moved object that is let go in a place that isn't allowed goes back.
- **Height**: coins, viruses and moving obstacles stay at the height where they are held. Chairs stand on the floor. Everything turns with the controller.
- **Moving obstacle**: a 1.5 m line, shown while building. The whole line must fit and cross nothing. It moves from the start of the round, at 0.5 m per second.
- **Coin order**: two buttons next to each other in the Manual menu, "Any order" (when the app opens) and "In order". The chosen one is yellow. "In order" opens a list of the three sizes that the clinician can rearrange. It stays until someone changes it or the app closes. The patient sees the order before the round, not during it. It is in the log (`coin_order`).
- **Start**: as in Auto. The objects stay hidden until the countdown ends. If the patient is less than 40 cm from an object, only that object is shown and the countdown waits.
- After B, pressing A goes back to building until the countdown starts. Going to the main menu before the round deletes the layout and logs nothing.
- At least 1 coin and a room scan are needed. The layout is cleared after the round; saving comes with Preset (step 5).
- Manual writes only the new logs, no old `RehabReport`.

### Preset mode rules (Hadar, 2026-12-23)
- **Saving**: after building (B), a menu offers Play, "Save this layout", Back to building and Main menu. "Save this layout" is also offered after a round. It only appears while something is not saved.
- **Name**: automatic, for example "Layout 3, 23 Dec 14:40", with what it holds. Typing a name comes in step 7.
- **List**: the Presets button opens one list for all patients, newest first. Layouts of this room are on top, the others say "other room". The old three stages can't be reached any more.
- **A chosen layout** is shown in the room with Play, Coin order, Change, Delete and Back. Delete asks "Are you sure?".
- **Coin order** is saved with the layout. The clinician can change it after loading: that lasts until they leave the layout, also for Repeat, and does not change the saved one. If they then save changed objects, the order on the screen is saved too.
- **Change** opens the building screen. Saving asks "Replace" or "Save as new". Playing without saving is allowed and is in the log.
- **Another room**: a warning, no refusal. Changed and saved there, it always becomes a new layout of that room. The whole layout can't be turned at once for now.
- **Objects that do not fit** (outside the floor or safety boundary, or a chair in real furniture) are red and left out of the round. They stay in the saved layout. At least 1 coin must fit.
- **After a round**: Manual offers Repeat, "Save this layout" and Main menu. Preset offers Repeat and Layouts list, and "Save this layout" if it was changed.
- **Leaving** a layout that is not saved asks "This layout is not saved. Leave?".
- **Holding Y or B** during a round ends and saves it and shows the summary, in every mode (Auto since step 7). Before the round it goes back to the mode's own menu.
- **Hands and controllers** both work on all these menus. Building needs controllers.

### Removing the old game (Hadar, 2026-12-23)
- The Auto menu opens with **Both** and **Medium**, and the yellow buttons always show what the game will use. The other buttons are blue.
- The prefabs in `Assets/Prefab/Core/` are the originals. Menu command 1 no longer makes them from the old ones.
- Unused old prefabs and the scenes `COPY`, `NF` and `MainGameScene` are deleted. Models, sounds and materials stay.
- The walking map (NavMesh) is removed. The invisible boxes on the floor and furniture stay until P15 is handled (step 9).
- Old log files (`KinematicLog`, `RehabReport`) are kept, on the PC and on the headset. Do not uninstall the app to clean up: that also deletes the saved layouts.

### Menus and display (Hadar, 2026-12-23)
- **Place**: a menu opens about 1 m in front of the person, just below the eyes, always with its front to them. It stays still, and comes back in front when they walk or turn away. The small menu at the left hand goes away.
- **Main menu**: the title asks "How do you want to set up the room?". The choices are **Automatic**, **Build it yourself** and **Saved layouts**, each with one line of explanation. The logs keep the words Auto, Manual and Preset.
- **Difficulty** shows one line about the chosen level.
- **End button**: on the score panel, pressed by pointing and pinching. It asks "End the round?" with End and Continue, and the round keeps running meanwhile. Holding Y or B for 2 seconds stays.
- **Score panel**: small, slightly above eye level, follows the patient. Score, "Coins 3 of 8" and a progress bar. No clock.
- **Summary**: "Well done!" with score, coins and time in large text, and hits and wrong-order touches in small text. It stays until someone presses a button. After an Automatic round: Repeat (same settings, new places), Change settings and Main menu.
- **Patient code**: the app opens on "Who is playing?" with "Choose an earlier patient", "Type a new code" and "Continue without code". The list shows every code that has logs on this headset, the latest first; it is read from the log folders, so deleting a patient's logs also removes them from the list. The main menu shows the code and a "New patient" button. Names are allowed for now, up to 20 characters. Always capitals. An empty box means no code. "Used before" is shown when the code already has logs on the headset. It can be changed until the first round, and after that only with "New patient".
- **New patient** closes the log folder, clears the code and returns all settings to their starting values. Saved layouts stay.
- **Keyboard**: our own, in the menu. English letters, numbers, dash, space, delete, clear and Done.
- **Layout names**: saving opens the keyboard with the automatic name as a grey shadow, so typing replaces it. A saved layout has a Rename button, which keeps its date. Up to 24 characters. The name is also in the file name, for example `Layout_7_Easy_2026-12-29_12-56-57.json`. Files from before 2026-12-29 keep their old file name until they are renamed or replaced.

### Auto difficulty levels (Hadar, 2026-12-29)
The numbers are in `DifficultyRules.cs`. They were chosen for the real rooms, which are **corridors about 2 m wide** and of different lengths.

| | Easy | Medium | Hard |
|---|---|---|---|
| Coin sizes | regular | regular, big | small, regular, big |
| Order at the start | any | big, regular | big, regular, small |
| Extra coins go to | - | regular first | small first |
| Clear way to every coin | 90 cm | 65 cm | 55 cm |
| Free space between edges | 40 cm | 30 cm | 20 cm |
| Height of coins and viruses | 100-120 cm | 90-130 cm | 75-145 cm |

- **Clear way**: the patient can get to every coin without touching a virus, chair or wall. The game leaves out an object that would block a coin. Only when the room itself is too narrow for the level's way does the game use 50 cm.
- **Chairs** are tried close to a wall first, because otherwise they rarely fit in a corridor.
- **Not everything fits**: each level keeps its own space and leaves out objects (chairs, then viruses, then coins). So in a small room Easy stays open and Hard stays full.
- **Warning before the round**: the Automatic menu says what will not fit, for the chosen counts, side and level. It is measured from where the person with the headset stands, so the round can differ a little. Start still works, except when not even one coin fits.
- **No space for coins** (Hadar, 2026-12-30): the countdown does not begin. Start stays in the menu with a message. When the patient then stands or looks where no coin fits, a message asks to move or look another way, and the countdown waits.
- **Hospital corridors** (checked in a simulation, 2026-12-30): 4 coins, 2 viruses and 2 chairs fit on every level from 2.1 by 6 m of free floor. A UK guideline asks for at least 2.15 m where beds pass (HBN 00-04). The lab corridor is narrower, so there it is fine that chairs are left out.
- **Coin order**: on Medium and Hard, "Change order" in the Automatic menu opens a list with "Move up". There is no "Any order" there. Each level keeps its own order until someone changes it or presses "New patient". The patient sees the order before the round, during the countdown, and in the first 5 seconds of the round (Hadar, after the first headset test). This is the same in all three modes.
- **Start values**: 4 coins, 2 viruses and 2 chairs (before: 5 of each), because that fits in 2 by 6 m on every level.
- **Controllers do not touch objects** during a round, in every mode. They still work for the menus, for building, and for holding Y or B. In the touch test app they do touch.

Where the numbers come from:
- 90 cm: close to the 91.5 cm (36 inch) that the US accessibility standard asks for a walking route (ADA Standards, 403.5.1).
- 65 cm: Hadar's choice, near an estimate of 60 cm. A study says that people tend to turn their shoulders in a gap under 1.3 times their body width (PMC3483222), and shoulders of about 45 cm were assumed.
- 55 cm: Hadar's choice, tight on purpose. The game counts the body as 40 cm wide.
- Free space between edges and heights: chosen by us, **without a source**. Check the heights of Hard (bending, and reaching above the shoulder) with Shachar or a physiotherapist.

Rounds from before this change used other rules, so do not compare their levels with later rounds.

### Preview in the list of saved layouts (Hadar, 2026-12-30)
- Pointing at a layout in the list shows it next to the list, before it is chosen. So nobody has to open layouts to remember what they look like.
- It is a small map from above, with the sizes true to scale, the coin order, and for a layout of this room also the floor, the real furniture and where the person stands and looks. A map was chosen instead of the real objects, because the list would stand in front of those. Choosing a layout still shows the real objects in the room.
- It does not show heights.
