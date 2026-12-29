# Soroka AR Walking-Rehab Tool

Mixed-reality walking and spatial-awareness rehabilitation game for Meta Quest (Tool 2 of the lab's MOST AR-rehab grant).
Final-year biomedical engineering project of Hadar Belogorodski (BGU, supervisor Shachar Maidenbaum), continuing Muhamad's prototype.

The patient walks in their real room and collects virtual coins while avoiding viruses, chairs and moving obstacles.
A clinician sets up each session. Every session produces CSV logs used for clinical research.

## Environment
- Unity **6000.0.62f1** (do not upgrade the editor version without asking).
- Meta XR SDK 201 (`com.meta.xr.sdk.all`), MR Utility Kit (MRUK) for the room scan.
- Target device: **Meta Quest 3S** (no eye tracking). Android build, package `com.hadarbel.soroka.walkingtool`, app name `SorokaRehabAR`.
- The only scene in the build: `Assets/NM.unity`. Project scripts: `Assets/Scripts/` (rules and data in `Core/`, menus and modes in `New/`, see docs/ARCHITECTURE.md). The game objects are the prefabs in `Assets/Prefab/Core/`.
- Everything else under `Assets/` is third-party (Meta samples, TextMesh Pro, asset packs). Do not edit it.

## Read these when relevant (not every time)
- `docs/ARCHITECTURE.md` – the target code structure and the migration plan. Read before any refactor task.
- `docs/DECISIONS.md` – product decisions from Hadar and Shachar. These override assumptions in old code.
- `docs/PROBLEMS.md` – known problems P1–P26 and their status. Update it when a problem is fixed or a test result comes in.

## How we work
- Hadar works in **GitHub Desktop** and the **Unity editor**. Explain git and Unity steps in plain, exact clicks.
- One task per branch. Branch from **main** (never from `upstream/main`). Names: `refactor/...`, `fix/...`, `docs/...`.
- Small steps. After each step the game must still build and run. Old code stays until its replacement is tested on the headset.
- **Do not edit `.unity`, `.prefab` or `ProjectSettings/*` files as text** unless explicitly asked. Instead, write numbered Inspector instructions for Hadar (which object, which component, which field).
- Plan first, then code: for any non-trivial task, present a short plan and wait for approval.
- C# comments in English. Keep MonoBehaviours thin; put logic in plain C# classes where practical.
- Never delete or move files outside the project folder.

## Testing a change
1. Unity: open `Assets/NM.unity`, Console must show no new red errors on Play (headset-missing errors like `ErrorFormFactorUnavailable` are expected in the editor).
2. Build: File > Build Profiles > Android > Build And Run (save the .apk into `Builds/`, which git ignores).
3. Headset: scan the room (Settings > Environment setup > Space setup), turn off Developer > Physical space features, make sure Quest Link is **disconnected**, then open the app.
4. Logs live: Meta Quest Developer Hub > Device manager > Device logs, filter `Unity`.
5. Pull the CSV files to the PC:
   `"C:\Program Files\Unity\Hub\Editor\6000.0.62f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" pull /sdcard/Android/data/com.hadarbel.soroka.walkingtool/files "%USERPROFILE%\Desktop\baseline"`
6. Compare the CSV numbers with what happened in the headset, and record the result in docs/PROBLEMS.md.

## Known gotchas
- The menus are made by code when the app starts (`New/Menus/`), so they are not visible in the scene. The old menu objects (`menu`, `Setting`, `Manaulmenu`, `BubbleMenuContainer`) are switched off on purpose. Do not switch them on again.
- `OVRInput.GetLocalControllerPosition` is tracking-space, not world space. Use the hand/controller anchor transforms for world positions.
- The player rig (`PlayerController` with FirstPersonLocomotor + Rigidbody) can free-fall on the first launch after install (P15).
- In the editor, CSV logs are written to the Windows Downloads folder; on the Quest to `Application.persistentDataPath`.
- `SorokaRehabTest` had no sound when Build and Run started it, but had sound when opened from the headset's app library. For sound checks, quit the app and open it from the library.
- Hands and controllers do not work at the same time (the setting is off). Put both controllers down to test hands.
- Unity rewrites settings files on its own after opening/building. Check such diffs before committing.
