# Sprigen — Light War AR

An Android augmented-reality laser-tag game prototype built with Unity.

## Game modes
- **Training:** practice aiming and shooting at targets.
- **Solo:** a basic wave-survival prototype with enemies that approach the camera/player, attack at close range, take laser damage, and award score.
- **Multiplayer:** room creation and join-by-code use Unity Relay + Netcode for GameObjects. A networked player avatar and server-side player spawning are now included. Shared arena alignment, synchronized shooting/damage, and authoritative hit validation remain future work.

## Current source
- `GameModeManager.cs` — switches between the three game modes.
- `ARPlacementController.cs` — detects AR planes and lets the player place, reposition, or reset the arena with a screen tap.
- `MainMenuController.cs` — main menu navigation and button callbacks.
- `LaserShooter.cs` — camera raycast shooting; hits training targets and solo enemies.
- `TrainingTarget.cs` — training target hit handling and score.
- `SoloEnemy.cs` — simple enemy movement, attack cooldown, health, and defeat handling.
- `SoloPlayerHealth.cs` — player health with optional Slider, color-changing fill, damage flash, healing, and game-over trigger.
- `SoloWaveManager.cs` — waits for AR arena placement, then spawns each Solo wave around the placed arena; handles score, HUD updates, and restart.\n- `MultiplayerRoomManager.cs` — initializes Unity services, creates a Relay room and join code, joins by code, and leaves the session.\n- `MultiplayerPlayerSpawner.cs` — spawns a NetworkObject player prefab for each connected client.\n- `MultiplayerPlayerAvatar.cs` — syncs each player's position and facing in arena-local coordinates, and synchronizes health and kill score.\n- `MultiplayerRoundManager.cs` — tracks eliminations, declares the winner after the configured kill target, resets health after a delay, and lets the host restart a round.

**Important:** this repository is Unity starter source, not a finished APK. The scene, UI objects, AR setup, prefabs, gameplay content, and Android build still need to be assembled and tested in Unity. Solo is a basic prototype, not finished polished gameplay. Multiplayer room connections and basic arena-relative player avatar position sync are implemented in source. The two phones still need their AR arenas manually aligned to the same origin and rotation. Basic laser-hit damage is sent to the server; player health and kill score are synchronized. `MultiplayerRoundManager.cs` adds a configurable elimination target, winner announcement, host-only round restart, and a delayed health reset after elimination. Automatic shared-world alignment and robust server-side hit validation (the server currently trusts the reported hit) are still future work.

## Unity setup
1. Install Unity Hub and a Unity Editor version compatible with the AR Foundation packages.
2. Create a 3D Unity project.
3. In Package Manager, install **AR Foundation** and **Google ARCore XR Plug-in**.
4. In Project Settings → XR Plug-in Management, enable ARCore for Android.
5. Add an **AR Session** and **XR Origin (Mobile AR)** to your scene.
6. Copy this repository's `Assets/Scripts/` folder into your Unity project's `Assets/Scripts/` folder.
7. Add an `ARRaycastManager` and `ARPlaneManager` to the XR Origin. Add `ARPlacementController.cs` to a scene object, assign the raycast manager and an arena prefab, and ensure an EventSystem exists for UI touch detection. The arena prefab should contain the content you want placed in the real world.
8. Create a Canvas and EventSystem. Add panels for Main Menu, Mode Selection, Settings, Multiplayer Info, and Solo Game Over.
9. Add a GameObject with `GameModeManager.cs` and assign its Training, Solo, and Multiplayer content roots.
10. Add a GameObject with `MainMenuController.cs` and assign the menu panels and GameModeManager.
11. Add a Solo scene object with `SoloWaveManager.cs`. Assign the `ARPlacementController`, enemy prefab, AR camera/player Transform, and optional Wave, Score, and Game Over UI fields. Keep `Require Arena Placement` enabled for the AR flow. Set `Spawn Radius` to fit inside the arena prefab. Create an enemy prefab with a Collider and `SoloEnemy.cs`.
12. Add `SoloPlayerHealth.cs` to the AR camera or a player object. Assign the optional health Text, Slider, Slider Fill Image, and a full-screen damage overlay CanvasGroup (use a red Image behind the HUD, set alpha to 0, and disable raycast blocking). Set Max Health and Starting Health in the Inspector.
13. Connect the Solo Game Over panel's Restart button to `SoloWaveManager.RestartRun`.
14. Add `LaserShooter.cs` to an appropriate scene object, assign the AR camera and optional LineRenderer, muzzle/impact effect prefabs, AudioSource, and sound clips; connect the on-screen fire button to `LaserShooter.Fire`. Configure the LineRenderer with a visible material and width.
15. On the enemy prefab, optionally assign hit/defeat effect prefabs and an AudioSource with hit/defeat clips in `SoloEnemy`. Effects should be short-lived particle prefabs.
16. For Training, add a Collider and `TrainingTarget.cs` to each target; add a `TrainingScore` component to a scene object.
17. Connect menu buttons to the matching public methods in `MainMenuController`.
18. Select Android in Build Profiles (or Build Settings), switch platform, set the package name, then build an APK.

## Prototype notes
- The health HUD can work with only a Text, or with a Slider and Fill Image for a visual bar. The optional CanvasGroup briefly flashes when the player takes damage. `Heal(amount)` can be called by future medkit or bonus pickups.\n- Arena placement requires AR Foundation plane detection; tap a detected horizontal plane to place the assigned prefab. Set `Allow Repositioning` to false to lock the first placement. Solo wave one waits until an arena has been placed, then enemies spawn around the arena pivot within the configured spawn radius.
- Enemy movement is deliberately simple and uses direct Transform movement, not NavMesh pathfinding.
- Enemy spawn positions are placed around the player's current position. Ensure your scene has suitable floor/placement logic and colliders before testing.
- The Solo prototype uses the AR camera as the default player target. Assign references explicitly in the Inspector where possible.
- The menu controller manages existing UI panels; it does not create or visually style the Canvas.
- Multiplayer is a placeholder until networking is implemented.

## Next development steps
1. Test the AR scene, target placement, and Solo loop on a real ARCore-supported Android phone.
2. Add better enemy animations, collision avoidance, and difficulty balancing.
3. Add online multiplayer using a networking solution.
4. Improve UI art, sound, effects, settings, and Android performance.
