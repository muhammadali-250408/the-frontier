# Frontier.Player

First-person player: movement, stance, look and input. Implements `Frontier.Contracts.IPlayer`.

- `Runtime/FirstPersonController.cs`: CharacterController walker. Origin at the feet; yaw on the root, pitch on `CameraPivot`.
- `Runtime/PlayerMovementMath.cs`: pure maths (speeds, jump velocity, acceleration). Keep logic here when it can be tested without a scene.
- `Data/Input/FrontierInput.inputactions`: the shared input actions asset (workstream 1.4's path). Map `Player`: Move, Look, LookStick, Jump, Sprint, Crouch, ReleaseCursor, CaptureCursor, ToggleOverlay. Edit it in Unity's Input Actions editor; action names are constants in `PlayerInputReader.Actions`.
- `Runtime/PlayerInputReader.cs`: reads the Player map through the Input System package, on its own copy of the asset. The legacy Input Manager is not supported: Active Input Handling must be "Input System Package (New)" (`Frontier.Game.Editor.InputHandlingSetup` sets it on editor load and offers a restart, or Frontier > Setup > Use Input System).
- `FirstPersonController.inputActions` is assigned by the prefab builder; in the editor a missing reference falls back to loading the asset from its path.
- `Runtime/PlayerDebugOverlay.cs`: on-screen readout, F1 toggles.
- `Editor/PlayerPrefabBuilder.cs`: builds `Prefabs/Player.prefab` from code (Frontier > Player > Rebuild Player Prefab).

Units: metres, seconds, degrees. Defaults: walk 3.2 m/s, sprint 6.0 m/s, crouch 1.6 m/s, jump 1.0 m, gravity -18 m/s², height 1.8 m standing and 1.1 m crouched, slope limit 45°, step 0.35 m.

Other systems slow the player through `IPlayer.AddMovementModifier`; the controller multiplies every modifier's `SpeedMultiplier`.

Tests: EditMode, `Tests/PlayerMovementMathTests.cs` and `Tests/PlayerInputActionsTests.cs`. Run in Unity via Window > General > Test Runner > EditMode, or in batch mode with `-runTests -testPlatform EditMode -assemblyNames Frontier.Player.Tests`.

Test scene: Frontier > Build Test Scene (owned by `Frontier.Game.Editor`) builds `Assets/Frontier/Game/Scenes/Bootstrap.unity` with the obstacle course.

Gotchas:
- Never call `UnityEngine.Input` (legacy): with Input System only it throws at runtime. Use the actions asset or `Keyboard.current` / `Mouse.current`.
- `ProjectSettings/ProjectSettings.asset` is not committed, so a fresh checkout starts on the Input Manager until `InputHandlingSetup` switches it and Unity restarts.
