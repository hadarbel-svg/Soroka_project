# Known problems

Status: **Open**, **Fixed** (tested on headset), **Resolved** (no code change needed), **Superseded** (handled by the refactor).
Tested on Muhamad's Quest 3S. Last update: 2026-12-29.

| # | Problem | Status | Notes |
|---|---|---|---|
| P1 | No proper way to end a round; thumbstick gesture ends it without saving; End buttons have "No Function" / invisible | Fixed | Step 7, part 2: an End button on the score panel asks first, saves the round and shows a summary. Holding Y or B for 2 seconds does the same. Tested on the headset |
| P2 | Participant ID can't be entered; every file is P001 | Fixed | Migration step 7, part 3: patient screen, "New patient" and our own keyboard. Tested on the headset 2026-12-29 |
| P3 | Objects outside the walls | Resolved | Caused by an old room scan; rescan when the room changes |
| P4 | Menus fixed in space, not in front of the user. Sometimes they open far away or reversed | Fixed | Step 7, part 1: every menu opens in front of the person. Tested on the headset |
| P5 | Auto difficulty buttons did nothing | Fixed | Direct calls to SetDifficulty*; real level rules come with the refactor (see DECISIONS) |
| P6 | Walking into chairs/viruses rarely detected in Auto | Fixed | Likely cause: the old code waits for a body part tagged `Player`, and none was found in `NM.unity`. Fixed in Auto by the new detection (step 3): body and hand hits on chairs and viruses are logged |
| P7 | Manual counts each hit several times; two end routines | Fixed | New code in step 4: one hit is reported once, and there is one way to end |
| P8 | Moving obstacles logged as viruses | Fixed | DynamicObstacle keeps its own tag |
| P9 | Live score panel not visible | Fixed | Step 7, part 2: a score panel follows the patient in every mode. Tested on the headset |
| P10 | Movement log: one file per launch, no events, no tracking flag, end may be lost | Fixed | The new loggers write one folder per session, with events and tracking columns. The old movement log is removed since step 6 |
| P11 | Each Auto hit cost 3 points | Fixed | One registration path in DestroyOnTouch |
| P12 | Chairs never detected in Manual (body check starts 0.5 m above floor) | Fixed | The new detection reaches the floor. In Manual since step 4 |
| P13 | Two menus visible at once | Fixed | Step 7, part 1: all menus use one panel, so two can't be open together. Tested on the headset |
| P14 | Preset stage 3 spawns objects on the player | Superseded | Preset is being redefined as save/load |
| P15 | Player rig free-falls on first launch after install (looks like flickering) | Open | Investigate floor/gravity at startup |
| P16 | Preset score panel too big | Superseded | New shared score panel |
| P17 | Manual: placed objects appear away from the hand | Fixed | Used the tracking-space position as world position. Step 4 uses the controller anchor and shows a preview |
| P18 | Tracked hands float far away from the real hands, so they can't touch anything | Fixed | `_updateRootPose` was on for both hands in `NM.unity`, so their movement was added twice. Soroka menu command 3 turns it off |
| P19 | Auto: objects outside the headset's safety boundary | Fixed | Only the room scan was used. Now the boundary limits them too |
| P20 | The headset's app library shows the old name "final" | Open | The APK says `SorokaRehabAR`. Probably remembered by the headset |
| P21 | Chairs move by themselves when another chair comes near | Fixed | The new chair prefab still had the old chair's NavMeshAgent (radius 1 m), which pushes chairs apart. It was also in Auto since step 3, so in logs recorded before 2026-12-23 14:40 a chair may have stood somewhere else than `objects.csv` says when chairs were close together. Menu command 3 removed it |
| P22 | A coin can react slightly before the hand reaches it, near its corners | Fixed | Found in the logs. The touch shape of a coin was a square box around the round coin, so its corners stuck out: up to about 15 cm for the big coin, less for the others. Since step 2, in Auto and Manual. Step 5 replaces the box by a disc of the coin's size (menu command 3 updates the coins). Tested on the headset |
| P23 | The app goes back to the headset's library once each time it is opened | Fixed | Likely cause: the built app asked for camera and eye tracking permission through its Android manifest, and said it requires eye tracking, which the Quest 3S does not have. Fixed by two changes made together: `SkipPermissionsDialog` is `true` in `Assets/Plugins/Android/AndroidManifest.xml` (the Meta SDK still asks for the room scan permission), and the Eye Gaze Interaction Profile is removed from the OpenXR settings for Android. Tested on the headset 2026-12-23 |
| P24 | In another room only a circle around the person is visible, the rest is white | Resolved | A headset setting, not the app. Close the app and open it again in the new room |
| P25 | A room that is scanned again can count as another room | Open | Reported on the headset 2026-12-23. The headset gives each scan an id, and the app compares ids. In the logs of that day, the first room got its old id back at 15:45, so this does not always happen. The layouts still open. Workaround: fix the positions with Change and save as a new layout |
| P26 | The Auto menu opened with Right and Easy in yellow, while the game used Both and Medium | Fixed | Found in the code. The colors and the real choice were kept in two places. Since step 6 they are kept in one place (now `GameChoices`). Tested on the headset |
| P27 | A round only starts after both controllers are put down | Open | The headset looks for either hands or controllers. Meta's mode for both was tried on 2026-12-29 and taken out, because pinching buttons with hands stopped working (see DECISIONS.md) |

## Test log
- 2026-12-20: full baseline test (P1–P16 checks). Quick-wins branch confirmed P5, P8, P11 fixed; P15 seen twice.
- 2026-12-22: touch test (`SorokaRehabTest`, migration step 2). Hadar reports that everything works: objects, hands, controller, body and sounds. Logs checked (3 sessions, 6 rounds): points, scores and summaries agree with the events, and motion runs at about 50 Hz.
  - Found in the logs: putting the headset back on made the position jump and gave a false virus hit. Fixed; tested with the recorded motion and confirmed on the headset.
  - If the app is killed during a round (for example by reinstalling it), that round has events and motion but no `round_end` and no summary row.
- 2026-12-23: Auto mode on the new core (migration step 3). Hadar reports that all tests pass, and that Manual and Preset still work. Logs checked (4 sessions, 10 rounds, including the first test on 2026-12-22): scores and counts in every summary agree with the events, Left rounds have every object on the left, objects are at least 50 cm apart, and motion runs at 50 Hz without gaps.
  - Rounds stopped with Y or B are saved with `end_button`.
  - Compared with one old round (3 coins, 1 virus, 1 chair): the old game took a point for a chair, the new one takes 0 by design (DECISIONS.md). Movement was not compared with the old `KinematicLog`.
- 2026-12-23: Manual mode on the new core (migration step 4). Hadar reports that building, moving, deleting, the coin order and playing work, and that a placed chair stays still. Logs checked (3 sessions, 6 rounds: 4 Manual, 2 Auto): scores and counts in every summary agree with the events, coin orders were followed, repeated hits on one object are at least 2 seconds apart, chair hits are logged, and motion runs at 50 Hz (longest gap 0.08 s).
  - After new script files are written from outside Unity, Unity may not compile them. If a Soroka menu command behaves like the old version, restart Unity.
- 2026-12-23: Preset as save and load on the new core (migration step 5). Hadar reports that everything works except P23 to P25 (P23 was fixed and tested the same day). Logs checked (2 sessions, 6 rounds, 2 saved layouts): scores and counts in every summary agree with the events, repeated rounds have the same positions as the saved file, the coin order was followed, changed layouts and other rooms are logged, and motion runs at 50 Hz (longest gap 0.03 s, apart from one round where the game was paused).
- 2026-12-23: old game removed (migration step 6). Hadar reports that all three modes, the menus and the yellow buttons work, and that no old screens appear. Logs checked (1 session, 5 rounds: 3 Auto, 1 Manual, 1 Preset): scores and counts in every summary agree with the events, the wrong-order rule worked, the loaded layout has the same positions as the saved file, and motion runs at 50 Hz (longest gap 0.04 s).
  - Only 1 coin of the 5 objects asked for fit in the Auto rounds (left side, a room not seen in earlier logs). So viruses and chairs were not in this test.
- 2026-12-29: new menus (migration step 7, part 1). Hadar reports that everything works on the headset. Logs checked (1 session, 3 rounds: 2 Auto, 1 Manual): scores and counts in every summary agree with the events, the wrong-order rule worked, and motion runs at 50 Hz (longest gap 0.03 s).
- 2026-12-29: score panel, End button and summary (migration step 7, part 2). Hadar reports that everything works on the headset. Logs checked (2 sessions, 7 rounds: 4 Auto, 1 Manual, 2 Preset; 4 of them ended early): scores and counts in every summary agree with the events, the wrong-order rule worked, and motion runs at 50 Hz (longest gap 0.04 s).
  - These logs have no round from a saved layout and no round stopped with Y or B. Check both in the test of part 2.
- 2026-12-29: patient code, New patient and layout names (migration step 7, part 3). Hadar reports that everything works on the headset. Logs checked (3 sessions, 5 rounds: 3 Auto, 1 Manual, 1 Preset): the code is in every file, scores and counts in every summary agree with the events, and motion runs at 50 Hz.
  - The same code typed again after "New patient" gets its own folder with the date and time, next to the earlier one: `P014/2026-12-29_12-50-38` and `P014/2026-12-29_12-52-10`.
  - A renamed layout has its new name inside its file and in the round's `round_start` event. The file name still said `Layout_7`; since part 4 the typed name is in it too.
- 2026-12-29: layout screens and start messages (migration step 7, part 4). Hadar reports that everything works on the headset. Logs checked (2 sessions, 4 rounds: 3 Auto, 1 Preset): scores and counts in every summary agree with the events, the named layout and its changed coin order are logged, and motion runs at 50 Hz (longest gap 0.05 s).
  - One Auto round ran for 93 seconds without a touch and ended because the app was closed. It was saved correctly. Hadar closed it because everything was gray except a small circle, which looks like P24, a headset setting.
- 2026-12-29: old menus deleted, and choosing an earlier patient from a list (migration step 7, part 5). Hadar reports that everything works on the headset. Logs checked (2 sessions, 3 rounds: 2 Auto, 1 Manual): both patients chosen from the list have their code in every file and a new folder next to the earlier ones, scores and counts in every summary agree with the events, and motion runs at 50 Hz (longest gap 0.03 s).
  - These logs have no round from a saved layout. The logs of part 4 do.
