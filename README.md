# Sprigen — Light War AR

An Android augmented-reality laser-tag game prototype built with Unity.

## Game modes
- **Solo:** single-player mode (AI opponents/waves are still to be added).
- **Training:** practice aiming and shooting at targets.
- **Multiplayer:** menu selection is implemented; online rooms and synchronized gameplay are not connected yet.

## Current source
- `GameModeManager.cs` — switches between the three game modes.
- `MainMenuController.cs` — main menu navigation and button callbacks.
- `LaserShooter.cs` — camera raycast shooting and optional laser-line effect.
- `TrainingTarget.cs` — hit handling and basic training score.

**Important:** this repository is starter Unity source, not a finished APK. The scene, UI objects, AR setup, gameplay content, and Android build still need to be assembled in Unity. Multiplayer requires a networking service and implementation.

## Unity setup
1. Install Unity Hub and a Unity Editor version compatible with the current AR Foundation packages.
2. Create a 3D Unity project.
3. In Package Manager, install **AR Foundation** and **Google ARCore XR Plug-in**.
4. In Project Settings → XR Plug-in Management, enable ARCore for Android.
5. Add an **AR Session** and **XR Origin (Mobile AR)** to your scene.
6. Copy this repository's `Assets/Scripts/` folder into your Unity project's `Assets/Scripts/` folder.
7. Create an EventSystem and a Canvas. Add four panels: MainMenu, ModeSelection, Settings, and MultiplayerInfo.
8. Add an empty GameObject named `GameModeManager`, attach `GameModeManager.cs`, and assign the Training, Solo, and Multiplayer content roots if available.
9. Add an empty GameObject named `MainMenuController`, attach `MainMenuController.cs`, and drag the four Canvas panels plus the GameModeManager into its Inspector fields.
10. Connect Canvas Button **On Click** events:
    - Main menu Play → `MainMenuController.OpenModeSelection`
    - Main menu Settings → `MainMenuController.OpenSettings`
    - Main menu Quit → `MainMenuController.QuitGame`
    - Mode Training → `MainMenuController.StartTraining`
    - Mode Solo → `MainMenuController.StartSolo`
    - Mode Multiplayer → `MainMenuController.StartMultiplayer`
    - Back buttons → `MainMenuController.ShowMainMenu` or `BackToModeSelection`, as appropriate
    - Multiplayer info Close → `MainMenuController.CloseCurrentPanel`
11. For training, add a Collider to each target and attach `TrainingTarget.cs`. Assign the AR camera to `LaserShooter` and connect a fire button to `LaserShooter.Fire`.
12. In Build Profiles (or Build Settings), select Android, switch platform, set the package name, then build an APK.

## Notes
- The menu controller manages existing UI panels; it does not automatically create or visually style the Canvas.
- If the optional status Text is assigned, the menu displays mode and setup messages.
- The Solo mode currently selects its content root only; AI behavior and waves remain to be implemented.
- Multiplayer is a placeholder until networking, lobby/room management, player synchronization, and hit validation are added.

## Next development steps
1. Build and test the AR scene and target placement on a real ARCore-supported Android phone.
2. Implement solo bots and wave progression.
3. Add online multiplayer using a networking solution.
4. Improve UI art, sound, effects, settings, and Android performance.
