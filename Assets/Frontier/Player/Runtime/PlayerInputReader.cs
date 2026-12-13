using UnityEngine;
using UnityEngine.InputSystem;

namespace Frontier.Player
{
    /// <summary>One frame of player input, already in game units.</summary>
    public struct PlayerInputFrame
    {
        public Vector2 Move;          // -1..1 strafe / forward
        public Vector2 LookPixels;    // mouse movement this frame, in pixels
        public Vector2 LookStick;     // -1..1 gamepad stick
        public bool JumpPressed;
        public bool SprintHeld;
        public bool CrouchHeld;
        public bool CrouchPressed;
        public bool ReleaseCursorPressed;
        public bool CaptureCursorPressed;
        public bool ToggleOverlayPressed;
    }

    /// <summary>
    /// Reads the "Player" action map of the shared input actions asset
    /// (<see cref="DefaultAssetPath"/>) through the Input System package. Each reader works on its
    /// own copy of the asset, so enabling or disabling one player never affects another.
    /// </summary>
    public sealed class PlayerInputReader : System.IDisposable
    {
        public const string DefaultAssetPath = "Assets/Frontier/Player/Data/Input/FrontierInput.inputactions";
        public const string MapName = "Player";

        /// <summary>Action names in the Player map. Other code should use these, not string literals.</summary>
        public static class Actions
        {
            public const string Move = "Move";
            public const string Look = "Look";
            public const string LookStick = "LookStick";
            public const string Jump = "Jump";
            public const string Sprint = "Sprint";
            public const string Crouch = "Crouch";
            public const string ReleaseCursor = "ReleaseCursor";
            public const string CaptureCursor = "CaptureCursor";
            public const string ToggleOverlay = "ToggleOverlay";

            public static readonly string[] All =
                { Move, Look, LookStick, Jump, Sprint, Crouch, ReleaseCursor, CaptureCursor, ToggleOverlay };
        }

        readonly InputActionAsset asset;
        readonly InputActionMap map;
        readonly InputAction move, look, lookStick, jump, sprint, crouch, releaseCursor, captureCursor, toggleOverlay;

        /// <param name="source">The shared actions asset. A copy is made; the source is never enabled.</param>
        public PlayerInputReader(InputActionAsset source)
        {
            if (source == null) throw new System.ArgumentNullException(nameof(source));
            asset = Object.Instantiate(source);
            map = asset.FindActionMap(MapName, throwIfNotFound: true);
            move = map.FindAction(Actions.Move, true);
            look = map.FindAction(Actions.Look, true);
            lookStick = map.FindAction(Actions.LookStick, true);
            jump = map.FindAction(Actions.Jump, true);
            sprint = map.FindAction(Actions.Sprint, true);
            crouch = map.FindAction(Actions.Crouch, true);
            releaseCursor = map.FindAction(Actions.ReleaseCursor, true);
            captureCursor = map.FindAction(Actions.CaptureCursor, true);
            toggleOverlay = map.FindAction(Actions.ToggleOverlay, true);
        }

        public void Enable() => map.Enable();
        public void Disable() => map.Disable();

        public void Dispose()
        {
            map.Disable();
            if (Application.isPlaying) Object.Destroy(asset);
            else Object.DestroyImmediate(asset);
        }

        public PlayerInputFrame Read()
        {
            return new PlayerInputFrame
            {
                Move = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f),
                LookPixels = look.ReadValue<Vector2>(),
                LookStick = lookStick.ReadValue<Vector2>(),
                JumpPressed = jump.WasPressedThisFrame(),
                SprintHeld = sprint.IsPressed(),
                CrouchHeld = crouch.IsPressed(),
                CrouchPressed = crouch.WasPressedThisFrame(),
                ReleaseCursorPressed = releaseCursor.WasPressedThisFrame(),
                CaptureCursorPressed = captureCursor.WasPressedThisFrame(),
                ToggleOverlayPressed = toggleOverlay.WasPressedThisFrame(),
            };
        }
    }
}
