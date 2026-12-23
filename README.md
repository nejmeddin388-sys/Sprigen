# Sprigen — Light War AR

An Android augmented-reality laser-tag game prototype built with Unity.

## Planned modes
- **Solo:** fight AI targets/bots.
- **Training:** practice aiming and shooting at targets.
- **Multiplayer:** online matches with friends.

## Current starter
This repository contains the first Unity gameplay scripts:
- mode selection (Solo / Training / Multiplayer)
- raycast-based laser shooting
- destructible training targets and score tracking

**Important:** this is starter source code, not a finished APK. The multiplayer mode is currently a mode placeholder; online networking, matchmaking, synchronized players/targets, and server authority still need to be implemented.

## Unity setup
1. Install a Unity version that supports Android builds.
2. Create a 3D (URP optional) Unity project.
3. Install **AR Foundation** and the ARCore XR Plug-in using Package Manager.
4. Add an AR Session and XR Origin (AR) to the scene, and configure ARCore in Project Settings.
5. Copy the scripts from `Assets/Scripts/` into the matching folder in your Unity project.
6. Add a camera reference to `LaserShooter`, put `TrainingTarget` on target objects with a Collider, and connect the UI buttons to `GameModeManager`.
7. Build Settings → Android → Switch Platform, then build an APK.

## First prototype controls
- Connect a UI button to `LaserShooter.Fire` to shoot.
- Connect mode buttons to `GameModeManager.StartTraining`, `StartSolo`, and `StartMultiplayer`.
- Training targets award points when hit.

## Roadmap
1. Finish AR scene and target placement.
2. Add solo bot behavior and waves.
3. Add online multiplayer (lobby, rooms, player synchronization, hit validation).
4. Add menus, sound, effects, settings, and Android performance testing.
