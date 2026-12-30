# Architecture: current state and target

The old game was removed in migration step 6 (2026-12-23). All three modes run on the new core. Its code is still in the Git history, up to commit `52812f0`.

## Why change
Before the refactor, each mode had its own manager, its own touch detection and its own score system:

| Mode | Manager | Touch detection | Score |
|---|---|---|---|
| Auto | `SpawnerManager` | `DestroyOnTouch` (trigger, body needs `Player` tag) | `ScoreManager` |
| Manual | `ManualModeManager` | `TargetObject` (distance to hands/head) | `GameStateManager` + `ScoreManager` |
| Preset | `PresetRehabManager` | `PresetElement` (hand trigger) | counters inside the manager |

Shared: `RehabSessionReporter` (round CSV), `ContinuousTrackingLogger` (motion CSV), `MenuController`.
Every fix or new screen had to be done three times, and the copies already disagreed (P7, P11, P12).

## Target structure
One core that every mode uses. Modes only decide **where objects go**.

```
                Menus / End button / Score panel / Summary   (display only)
                                   |
                         SessionConfig  (all settings)
                                   |
   Auto generator ----+                                  +---- RoundReportLogger
   Manual builder ----+--> EnvironmentData --> SessionManager --+---- MotionLogger
   Preset load/save --+       (object list)     (one score,     +---- EventLogger
                                                 start/end)
                                   ^
                          RehabObject (on every object: reports hits once)
```

### Parts
| Part | Responsibility |
|---|---|
| `SessionConfig` | Plain data: participant ID, mode, side, counts (coins, viruses, chairs), difficulty, timer on/off, input (hands/controllers). Each Auto difficulty level maps to a fixed `DifficultyRules` (coin sizes, starting order, clear way, spacing, heights) defined by us. Menus write it; nothing reads button text. |
| `EnvironmentData` | Plain data: list of objects (type, size, collection order, position and rotation **relative to the room anchor**), plus room identity. Serializable to JSON for Preset save/load. |
| `EnvironmentBuilder`s | `AutoGenerator` (creates EnvironmentData from the clinician's side and counts plus the difficulty level's fixed rules, using the scanned room floor), `ManualBuilder` (clinician places objects with controllers, world positions from the controller anchor), `PresetStore` (save/load JSON; warns if the room differs). |
| `SessionManager` | Single owner of a round: spawns objects from EnvironmentData, keeps the score, applies rules, ends the round (End button, all coins, or timer), raises events. |
| `RehabObject` | Component on every spawned object. Type + rule set. One detection method for hands and body (a vertical capsule following the head, down to the floor). Reports each contact **once** (with cooldown) to SessionManager. |
| Loggers | Subscribe to SessionManager events. No game logic. |
| Display | Menus, End button, score panel, participant ID, summary. Styled like the Soroka Hands project. Reads/writes SessionConfig and calls SessionManager only. |

### Object rules (from DECISIONS.md)
| Type | Score | Hands count | Body counts | Logged |
|---|---|---|---|---|
| Coin (small/medium/big) | + value; order rule may apply | yes (collect) | no | yes |
| Virus | −1 | yes | yes | yes |
| Chair (static obstacle) | 0 (no penalty) | yes | yes | yes (collision) |
| Moving obstacle | −1 | yes | yes | yes |

## Log format (decided 2026-12-22)
What the old game wrote, and what replaced it:

| Old | New |
|---|---|
| `KinematicLog_<time>.csv`: one file per app launch, all rounds and patients mixed | One folder per session (`Logs/<participant>/<date_time>/`) with four files; `round_id` column separates rounds |
| No session / round IDs, no participant ID | `session_id`, `round_id` and participant in every file |
| Rotations as Euler angles (jump 360 -> 0) | Quaternions |
| Untracked hands look like real data (placeholder copies) | `left_tracked` / `right_tracked` columns |
| World coordinates, origin depends on where the app started | Positions relative to the room anchor |
| No events (coins, hits) in the motion data | Separate events file with exact times |
| Data written in chunks, end can be lost on Quest | Flush every second and on `OnApplicationPause` |
| `RehabReport_<id>_<time>.csv`: one summary row per round | Kept (can be generated from the events file) |

One folder per session with four files (motion, events, summary, objects), sharing the same clock and IDs:

1. `motion.csv` – 50 Hz, one row per sample:
   `session_id, participant_id, round_id, t_unix_ms, t_round_s, head_px..pz, head_qx..qw, left_px..pz, left_qx..qw, left_tracked, right_px..pz, right_qx..qw, right_tracked`
   (quaternions instead of Euler angles avoid the 0/360 jump; `*_tracked` marks when a hand is not tracked.)
2. `events.csv` – one row per event:
   `participant_id, round_id, clock_time, t_round_s, event, description, points, score, coins_left, object_id, object_type, object_size, body_part, details, session_id, t_unix_ms`
   (`description` is a plain sentence for people; `score` and `coins_left` are the values right after the event; analysis uses the other columns.)
   Events: `round_start` (with the settings), `coin_collected`, `wrong_order`, `virus_hit`, `chair_collision`, `obstacle_hit`, `round_end` (reason, score, totals).
3. `summary.csv` – the existing per-round summary (one row per round), with `session_id`, `participant_id` and `round_id` first. Chairs and moving obstacles have separate columns.
4. `objects.csv` (added in step 3) – one row per object of every round, with its place when the round started:
   `session_id, participant_id, round_id, object_id, object_type, object_size, collection_order, px, py, pz, turn_deg`
   (`object_id` is the same as in the events file; `turn_deg` is the turn around the vertical axis.)

In Auto mode the `details` of `round_start` hold both what the clinician asked for (`asked_coins`, `asked_viruses`, `asked_chairs`) and what fit in the room (`coins`, `viruses`, `chairs`). Since step 8 they also hold `coin_order`, as in the other modes.

File names start with the patient code: `P014_motion.csv`. Without a code, the folder is `Logs/no-code/<date_time>/`, the files start with the session start time, and `participant_id` is empty.
`t_round_s` does not count time while the app is paused. Motion is recorded only while a round runs.

Why separate files: every row in a file has the same meaning, so analysis needs no row-type filtering and there are fewer empty columns and parsing bugs. Files are joined by `round_id` and time. Positions are stored relative to the room anchor so sessions in the same room are comparable. Data is flushed regularly and on `OnApplicationPause`.

## Touch detection and the test scene (step 2)
| Folder in `Assets/Scripts/` | What it holds |
|---|---|
| `Core/Touch/` | `TouchRules` (all numbers), `TouchTracker` (when a touch is a new hit), `PlacementCheck` (40 cm start gap), `RehabObject`, `MovingObstacle`, `ObjectSpawner` (EnvironmentData to objects), `TouchDetector` (finds touches on every frame, without tags) |
| `Quest/` | `QuestPlayer`: head, hands and controllers from the Meta SDK. The only new script that knows the SDK |
| `TestScene/` | The touch test. For development only, never for patients |
| `Editor/` | The **Soroka** menu in Unity (command 3 is in `New/Editor/`) |

- **Soroka > 1. Create touch test scene** makes `Assets/Scenes/TouchTest.unity` with the objects in `Assets/Prefab/Core/`. Do not edit that scene by hand: it is overwritten. Since step 6 the `Core` prefabs are the originals, so change an object there.
- **Soroka > 2. Build and run touch test on headset** installs a separate app, `SorokaRehabTest`, next to the game.
- Controllers only touch objects when `SessionConfig.input` is `Controllers`. The game uses `Hands`, the touch test uses `Controllers`.
- When the headset corrects the patient's position with a jump (for example after it was taken off and put on), whatever touches at that moment does not count until the patient moves away (`TouchRules.IsJump`).
- The game uses this in Auto mode since step 3, in Manual mode since step 4 and in Preset mode since step 5.
- The touch area of a coin is a disc (`Editor/CoinShape`, `Assets/Prefab/Core/CoinTouchShape.asset`). Menu command 3 makes it for a coin that does not have it.

## Auto mode on the new core (step 3)
| Script in `Assets/Scripts/` | What it does |
|---|---|
| `Core/Auto/AutoRules` | The numbers that are the same for every difficulty (reach, wall gap, countdown). Per difficulty: `Core/Data/DifficultyRules` |
| `Core/Auto/AutoGenerator` | Chooses the objects and their places. Knows no headset, so it has automatic tests |
| `Core/Auto/RoomShape`, `ReachMap` | The floor and furniture seen from above, where the patient can walk, and whether every coin still has a clear way |
| `Core/Auto/ReadyCheck` | Bare hand raised, then a 5-second countdown; starts over when the headset is taken off or the head moves far |
| `Quest/QuestRoom` | Reads the room scan and puts the room anchor on the scanned floor |
| `New/AutoMode` | Connects the Automatic menu (`GameMenus`) to the generator. `CheckSpace` runs the generator in the background for the warning in the menu, and to stop the countdown when no coin fits. The messages and countdown are in `New/RoundFlow` |

- **Soroka > 3. Add the new modes to the game scene** adds the object `Game modes (new)` to `NM.unity`, puts `QuestPlayer` on the camera rig, and since step 7 adds the new menus and switches the old ones off. It can be run again; save the scene afterwards. It rebuilds that object, so do not add anything to it by hand.
- `Core/Data/GameChoices` holds the chosen side, difficulty, counts and coin order (since step 7), and one coin order per difficulty (since step 8).
- `GameMenus.GoToMain` calls `RoundFlow.Stop`, `LayoutMenus.Close` and `PresetMode.Stop`, so every way back to the main menu ends and saves the round.
- The old `RehabReport` and `KinematicLog` files are no longer made (since step 6).
- The room anchor is the scanned floor's own position and direction, so positions stay comparable until the room is scanned again.

## Manual mode on the new core (step 4)
| Script in `Assets/Scripts/` | What it does |
|---|---|
| `Core/Manual/ManualBuilder` | The layout being built, and where objects may stand in the room. Has automatic tests |
| `Core/Manual/ManualRules` | The kinds of objects and the numbers for building |
| `Core/Manual/BuildCopy` | What the clinician sees: the preview and the placed objects. Compares real shapes for overlap |
| `Core/Data/CoinOrder` | Any order, or the order of the sizes. Has automatic tests |
| `New/RoundFlow` | Shared by all modes: hand-over, countdown, score panel, ending a round. A mode only implements `IRoundMode`, and shows the summary with its own buttons |
| `New/TextInView` | Keeps something in view: the panels of step 7 and the building help |
| `New/LayoutEditor` | Reads the controllers while building, and shows the layout in the room. Until step 5 this was in `ManualMode` |
| `New/ManualMode` | Opens an empty layout to build |

- Controller positions come from `QuestPlayer.TryGetController` (the rig's controller anchors, in world space).
- In Manual mode the `details` of `round_start` hold `coin_order`: `any`, or for example `small>big>medium`.

## Preset mode on the new core (step 5)
| Script in `Assets/Scripts/` | What it does |
|---|---|
| `Core/Preset/SavedLayout` | One saved layout: number, date, coin order and `EnvironmentData` (objects and room) |
| `Core/Preset/PresetStore` | Saves, lists, replaces and deletes the files. Skips damaged ones. Has automatic tests |
| `New/PresetMode` | The list of saved layouts, opened by the "Saved layouts" button |
| `Core/Preset/MapView`, `New/Menus/LayoutPreview` | The map next to that list, for the layout someone points at. `MapView` calculates the places and has automatic tests. `New/Menus/PointedAt` tells when someone points at a button |
| `New/LayoutMenus` | Everything around one open layout, for Manual and Preset: play, repeat, save, change, delete, leave |
| `New/ChoicePanel` | The screens around a layout: a text and buttons, shown in the `MenuPanel` of step 7 |

- Files: `Presets/Layout_<number>_<name>_<date_time>.json` (no name when nobody typed one), next to `Logs` in the app's folder. The `adb pull` command in CLAUDE.md copies both. Installing a new build keeps them; uninstalling the app deletes them.
- Whether objects fit is checked when a layout is opened and again when the round starts (`ManualBuilder.FitsInRoom`). `Finish` gives the whole layout, for saving. `FinishForRound` gives only what fits.
- A mode with `IRoundMode.HasOwnMenus` gets its own screen after a round. Auto has none, so it still returns to the main menu.
- In Preset mode the `details` of `round_start` hold `layout` (name and date), `changed`, `other_room`, `left_out` and `coin_order`.

## Menus (step 7)
| Script in `Assets/Scripts/New/Menus/` | What it does |
|---|---|
| `MenuPanel` | A panel with texts and buttons. Every menu uses the same one; the score has its own. Opens 1 m in front of the person, stays still, and comes back when they walk or turn away. Connects the buttons to the rays and fingers of the Meta Interaction SDK |
| `ScorePanel` | The score, the coins with a bar, and End with its question, during a round. The question goes away after 10 seconds without an answer |
| `SummaryScreen` | The screen after every round, in the panel of the menus. The mode gives the buttons |
| `MenuPage` | Puts texts, cards and buttons on the panel |
| `MenuLook` | The colors and round corners, taken from Soroka Hands |
| `MessageScreen` | Messages without buttons: before a round, the countdown, and short notices. In the panel of the menus |
| `Keyboard` | The screen for typing a patient code or a layout name |
| `PatientMenu` | The first screen of the app, the list of earlier patients (`Core/Logging/EarlierPatients`), typing the patient code, and "New patient". The code is kept in `GameChoices`; `RoundFlow` gives it to every round |
| `GameMenus` | The main menu with the patient code, the Automatic menu and the "Build it yourself" menu |

- The menus are made by code when the app starts. There is no menu prefab, and nothing to place in the scene.
- The names on the screen are Automatic, Build it yourself and Saved layouts. In the code and in the logs they are still Auto, Manual and Preset.
- Step 7 was done in 5 parts on one branch: 1. new look and menus in front of the user, 2. score panel, End button and summary, 3. typing the patient code and layout names, 4. layout screens and start messages, 5. deleting the old menus.

## What is left of the old game (after step 7)
| What | Why it is still there |
|---|---|
| `Assets/Prefab/obstecale.prefab`, `Walkable Quad.prefab`, and `Nav mesh` in the scene | Invisible boxes on the scanned furniture and floor. They may help stop the player from falling (P15), so they stay. The walking map itself is gone |

## Migration plan (each step = one branch, tested on the headset)
0. Tag the current state `before-refactor`.
1. Core without connecting it: `SessionConfig`, `EnvironmentData`, `SessionManager`, event definitions, loggers. Game unchanged.
2. `RehabObject` component, tested in a separate test scene. (See "Touch detection and the test scene".)
3. Auto mode on the new core (AutoGenerator + SessionManager). Compare CSVs with the old version.
4. Manual mode on the new core (ManualBuilder; fixes P7, P12, P17).
5. Preset as save/load (PresetStore, room warning, no timer).
6. Delete the old scripts, prefabs and scenes. Done 2026-12-23. (See "What is left of the old game".)
7. New display layer in the Soroka Hands style: menus in front of the user, End button, participant ID, score panel, summary (P1, P2, P4, P9, P13, P16). Also typing a name for a saved layout, together with the patient code. Done 2026-12-29. (See "Menus (step 7)".)
8. Auto difficulty levels as defined in DECISIONS.md; hand tracking for patient sessions, controllers for clinician set-up. Also a preview in the list of saved layouts. Done 2026-12-30, tested on the headset. (See "Auto difficulty levels" in DECISIONS.md.)
9. P15 (player falling) did not come back, so it is closed (Hadar, 2026-12-30). The invisible boxes of `Nav mesh` stay, because they may be what stops the falling. Optional idea for later: chairs that move when touched, like real chairs. (The chairs that moved by themselves were P21, fixed in step 4.)
