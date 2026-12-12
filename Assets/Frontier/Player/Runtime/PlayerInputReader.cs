using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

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
    /// Reads input through the Input System package when the project enables it, or through the
    /// legacy Input Manager otherwise, so the controller works with either Active Input Handling
    /// setting. With "Both", the Input System path is used.
    /// Phase 1 (workstream 1.4) is expected to swap this for the shared InputActions asset; keep
    /// the action names Move, Look, Jump, Sprint, Crouch.
    /// </summary>
    public sealed class PlayerInputReader : System.IDisposable
    {
#if ENABLE_INPUT_SYSTEM
        readonly InputActionMap map;
        readonly InputAction move, lookMouse, lookStick, jump, sprint, crouch;

        public PlayerInputReader()
        {
            map = new InputActionMap("Player");

            move = map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");

            lookMouse = map.AddAction("Look", InputActionType.PassThrough, "<Mouse>/delta", expectedControlLayout: "Vector2");
            lookStick = map.AddAction("LookStick", InputActionType.Value, "<Gamepad>/rightStick", expectedControlLayout: "Vector2");

            jump = map.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            jump.AddBinding("<Gamepad>/buttonSouth");

            sprint = map.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            sprint.AddBinding("<Gamepad>/leftStickPress");

            crouch = map.AddAction("Crouch", InputActionType.Button, "<Keyboard>/leftCtrl");
            crouch.AddBinding("<Keyboard>/c");
            crouch.AddBinding("<Gamepad>/buttonEast");
        }

        public void Enable() => map.Enable();
        public void Disable() => map.Disable();
        public void Dispose() { map.Disable(); map.Dispose(); }

        public PlayerInputFrame Read()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            return new PlayerInputFrame
            {
                Move = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f),
                LookPixels = lookMouse.ReadValue<Vector2>(),
                LookStick = lookStick.ReadValue<Vector2>(),
                JumpPressed = jump.WasPressedThisFrame(),
                SprintHeld = sprint.IsPressed(),
                CrouchHeld = crouch.IsPressed(),
                CrouchPressed = crouch.WasPressedThisFrame(),
                ReleaseCursorPressed = kb != null && kb.escapeKey.wasPressedThisFrame,
                CaptureCursorPressed = mouse != null && mouse.leftButton.wasPressedThisFrame,
                ToggleOverlayPressed = kb != null && kb.f1Key.wasPressedThisFrame,
            };
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        // The legacy "Mouse X/Y" axes report pixels × 0.1 with default Input Manager settings.
        const float LegacyMouseToPixels = 10f;

        public void Enable() { }
        public void Disable() { }
        public void Dispose() { }

        public PlayerInputFrame Read()
        {
            return new PlayerInputFrame
            {
                Move = Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f),
                LookPixels = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * LegacyMouseToPixels,
                LookStick = Vector2.zero,
                JumpPressed = Input.GetKeyDown(KeyCode.Space),
                SprintHeld = Input.GetKey(KeyCode.LeftShift),
                CrouchHeld = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C),
                CrouchPressed = Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.C),
                ReleaseCursorPressed = Input.GetKeyDown(KeyCode.Escape),
                CaptureCursorPressed = Input.GetMouseButtonDown(0),
                ToggleOverlayPressed = Input.GetKeyDown(KeyCode.F1),
            };
        }
#else
        public void Enable() { }
        public void Disable() { }
        public void Dispose() { }
        public PlayerInputFrame Read() => default;
#endif
    }
}
