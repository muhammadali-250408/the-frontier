# Frontier.Player

First-person player: movement, stance, look and input. Implements `Frontier.Contracts.IPlayer`.

- `Runtime/FirstPersonController.cs`: CharacterController walker. Origin at the feet; yaw on the root, pitch on `CameraPivot`.
- `Runtime/PlayerMovementMath.cs`: pure maths (speeds, jump velocity, acceleration). Keep logic here when it can be tested without a scene.
- `Runtime/PlayerInputReader.cs`: reads input through the Input System, or the legacy Input Manager if that is the active handler. Action names: Move, Look, Jump, Sprint, Crouch. Workstream 1.4 replaces this with the shared InputActions asset.
- `Runtime/PlayerDebugOverlay.cs`: on-screen readout, F1 toggles.
- `Editor/PlayerPrefabBuilder.cs`: builds `Prefabs/Player.prefab` from code (Frontier > Player > Rebuild Player Prefab).

Units: metres, seconds, degrees. Defaults: walk 3.2 m/s, sprint 6.0 m/s, crouch 1.6 m/s, jump 1.0 m, gravity -18 m/s², height 1.8 m standing and 1.1 m crouched, slope limit 45°, step 0.35 m.

Other systems slow the player through `IPlayer.AddMovementModifier`; the controller multiplies every modifier's `SpeedMultiplier`.

Tests: EditMode, `Tests/PlayerMovementMathTests.cs`. Run in Unity via Window > General > Test Runner > EditMode, or in batch mode with `-runTests -testPlatform EditMode -assemblyNames Frontier.Player.Tests`.

Test scene: Frontier > Build Test Scene (owned by `Frontier.Game.Editor`) builds `Assets/Frontier/Game/Scenes/Bootstrap.unity` with the obstacle course.
