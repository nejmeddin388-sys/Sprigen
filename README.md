# Sprigen — Light War AR

An Android augmented-reality laser-tag game prototype built with Unity.

## Game modes
- **Training:** practice aiming and shooting at targets.
- **Solo:** basic wave survival with enemies, health, score, and restart.
- **Multiplayer:** Unity Relay room creation and join-by-code, networked player avatars, arena-relative position sync, server-managed health and score, delayed respawn, winner announcement, and host-only round restart.

## Current source
- `GameModeManager.cs` — switches between Training, Solo, and Multiplayer.
- `ARPlacementController.cs` — detects AR planes and places/repositions the arena.
- `MainMenuController.cs` — menu navigation and button callbacks.
- `LaserShooter.cs` — raycast shooting and target/player hit routing using selected weapon stats.
- `LaserWeaponSystem.cs` — configurable weapon selection, damage, range, cooldown, laser color, per-weapon magazines, reserve ammo, and reload.
- `CombatHudController.cs` — live weapon/ammo display, hit counter, hit feedback, and reload button callback.
- `TrainingTarget.cs` — training target hit handling and score.
- `SoloEnemy.cs` — basic enemy movement, attacks, health, and defeat handling.
- `SoloPlayerHealth.cs` — player health HUD, damage flash, healing, and game-over trigger.
- `SoloWaveManager.cs` — arena-based Solo waves, score, HUD, and restart.
- `MultiplayerRoomManager.cs` — Unity Services sign-in, Relay room creation/join, connection status, player count, leave, and room-code copy.
- `MultiplayerPlayerSpawner.cs` — server-side player avatar spawning.
- `MultiplayerSkinSelector.cs` — local skin preview and saved pre-match selection.
- `MultiplayerPlayerAvatar.cs` — arena-relative player pose sync, network health/score, and damage handling.
- `MultiplayerRoundManager.cs` — elimination target, delayed health reset, winner announcement, and host restart.

**Important:** this repository contains Unity starter source, not a finished APK. Scene setup, UI, prefabs, AR configuration, and Android build still need to be completed and tested in Unity. No Unity build or two-device test has been performed here.

## Unity and AR setup
1. Install Unity Hub and a Unity Editor version compatible with the selected AR Foundation packages.
2. Create a 3D Unity project.
3. Install **AR Foundation**, **Google ARCore XR Plug-in**, **Netcode for GameObjects**, and **Unity Services Multiplayer** from Package Manager.
4. Link the Unity project to a Unity Cloud project and configure Authentication and Relay in the Unity Dashboard.
5. In Project Settings → XR Plug-in Management, enable ARCore for Android.
6. Add an **AR Session** and **XR Origin (Mobile AR)** to the scene.
7. Add `ARRaycastManager` and `ARPlaneManager` to the XR Origin. Add `ARPlacementController.cs` to a scene object and assign the raycast manager and arena prefab. Ensure an EventSystem exists.
8. Create a Canvas and EventSystem. Add panels for Main Menu, Mode Selection, Settings, Multiplayer, and Solo Game Over.
9. Add `GameModeManager.cs` and assign its Training, Solo, and Multiplayer content roots. Add `MainMenuController.cs` and assign the menu panels and manager.
10. Configure Solo objects and UI as described by the fields in `SoloWaveManager.cs`, `SoloPlayerHealth.cs`, `SoloEnemy.cs`, and `LaserShooter.cs`. Add `LaserWeaponSystem.cs` to the shooting controller object, assign its optional weapon-name Text, and connect Next/Previous weapon buttons to `SelectNext()` and `SelectPrevious()`.

## Multiplayer setup
1. Add a scene GameObject with Netcode `NetworkManager` and `UnityTransport`. Configure Unity Transport to use Relay.
2. Add `MultiplayerRoomManager.cs` to a scene object. Assign the join-code InputField, room-code Text, status Text, Host and Join buttons. Optionally assign Leave and Copy Code buttons, plus the connection-state and player-count Text fields. The script wires assigned buttons automatically; Copy Code copies the active Relay code to the device clipboard.
3. Create a player avatar prefab with a `NetworkObject`, `MultiplayerPlayerAvatar.cs`, and a visible child model. For skins, create one child GameObject per character appearance and assign them in the avatar's `skinVisuals` array; keep them under the visual root. Add a Collider to the visible model so raycasts can hit it. Register this prefab in the NetworkManager's Network Prefabs list.
4. Add `MultiplayerPlayerSpawner.cs` to a scene object. Assign the player prefab and the scene's `ARPlacementController`.
5. Add a scene GameObject with `NetworkObject` and `MultiplayerRoundManager.cs`. Assign the round status and winner Text fields and configure the eliminations needed to win. Connect a host-only restart button to `RequestRestartRound()`.
6. Optionally add a world-space Canvas to the player prefab with HP Text, Score Text, and a Slider, then assign these fields on `MultiplayerPlayerAvatar.cs`.
7. Add `MultiplayerSkinSelector.cs` to the pre-match selection panel. Assign preview GameObjects (one per skin), Previous/Next buttons, and an optional name Text. Use the same skin order in the avatar prefab's `skinVisuals` array on every device. The chosen index is saved locally and synchronized by the server when the player avatar spawns.
8. Both phones must manually place and align their AR arenas to the same physical origin and rotation. The current prototype does not perform automatic shared-world mapping.
9. Add `LaserWeaponSystem.cs` to the object containing `LaserShooter.cs`, assign it in the shooter Inspector, and connect weapon selection buttons to `SelectNext()` / `SelectPrevious()`. Edit weapon names, damage, range, cooldown, magazine size, reserve ammo, and beam color in the weapon array. Add `CombatHudController.cs` to a Canvas object and assign the weapon system, shooter, and optional Text fields. Connect the Reload button to `CombatHudController.Reload()`. The selected weapon is saved locally on the device. Ammo is tracked locally per weapon for the current play session.\n10. Test with two ARCore-supported Android devices. One player hosts and shares the room code; the other joins using that code.

## Multiplayer prototype limitations
- Hit validation is a starter safeguard: the server checks that the sender has a live avatar, rejects self-damage and excessive distance, and rate-limits hits. It still does not verify the actual camera ray, line of sight, or weapon aim, so it is not cheat-proof.
- Arena alignment is manual; no cloud anchors or shared spatial mapping are implemented.
- Weapon selection and ammunition currently apply locally on each device; ammo is not yet synchronized or validated by the multiplayer server. The HUD hit counter records local raycast hits, not confirmed server-side damage. Custom 3D skin assets, animation, robust spawn placement, reconnect handling, and full round lifecycle polish remain future work.
- The room flow depends on Unity Services configuration and package/API compatibility in the chosen Unity Editor version.

## Android build
1. In Build Profiles (or Build Settings), select Android and switch platform.
2. Set the package identifier and Android player settings.
3. Verify ARCore support and permissions on the target device.
4. Build an APK from Unity and test on real hardware.


### Multiplayer hit validation

The server now applies basic checks before accepting avatar damage: the sender must be a connected player with a live avatar, self-damage is rejected, hits beyond the configured maximum distance are rejected, and each attacker is rate-limited by a minimum hit interval. Tune `maximumHitDistance` and `minimumHitInterval` on the player avatar prefab in the Unity Inspector. This is only a starter safeguard: the server does not yet verify the actual camera ray, line of sight, or weapon aim, so it is not cheat-proof.

Remote multiplayer avatars also interpolate their received position and rotation to reduce visible snapping. Adjust `remotePoseSmoothTime` on the player avatar prefab if movement feels too floaty or too abrupt.


## WebAR version (no Unity required)

A browser-based prototype is being developed in `web/`. It uses Three.js and the WebXR immersive-ar API, so it can run on supported Android phones from a secure HTTPS origin. It includes a Training mode, a basic Solo wave mode, selectable laser weapons, ammo/reload, score, health, and a 3D preview fallback.

### Try it
1. Open the repository's **Actions** tab and check the **Deploy Sprigen WebAR** workflow.
2. After the workflow succeeds, open **Settings → Pages** and confirm the site is published by GitHub Actions.
3. Open the published Pages URL in Chrome on an ARCore-compatible Android phone.
4. Allow camera/AR access and choose Training or Solo. If immersive AR is unavailable, use 3D Preview.

The first WebAR commit is an early playable prototype, not a finished game. It has not yet been tested on a physical Android phone. Multiplayer, shared AR anchors, reliable plane placement, and server-authoritative hits are not implemented in this browser version yet. The earlier Unity C# source remains in `Assets/Scripts` as a separate prototype.
