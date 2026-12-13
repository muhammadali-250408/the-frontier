using System.Collections.Generic;
using Frontier.Contracts;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Frontier.Player
{
    /// <summary>
    /// First-person walker on a CharacterController: walk, sprint, crouch, jump and mouse look.
    /// The transform's origin is at the player's feet; yaw turns this transform, pitch turns
    /// <see cref="cameraPivot"/>.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class FirstPersonController : MonoBehaviour, IPlayer
    {
        [Header("References")]
        [SerializeField] Transform cameraPivot;
        [Tooltip("Shared input actions (Player map). Assigned by the prefab builder.")]
        [SerializeField] InputActionAsset inputActions;

        [Header("Movement")]
        [SerializeField] PlayerMovementSettings movement = PlayerMovementSettings.Default;
        [Tooltip("Seconds a jump press is remembered before landing")]
        [SerializeField] float jumpBuffer = 0.12f;
        [Tooltip("Seconds after walking off a ledge that a jump still works")]
        [SerializeField] float coyoteTime = 0.12f;

        [Header("Body (metres)")]
        [SerializeField] float standingHeight = 1.8f;
        [SerializeField] float crouchHeight = 1.1f;
        [SerializeField] float eyeBelowTop = 0.14f;
        [SerializeField] float stanceChangeSpeed = 6f;
        [SerializeField] bool toggleCrouch = false;

        [Header("Look")]
        [Tooltip("Degrees per mouse pixel")]
        [SerializeField] float mouseSensitivity = 0.1f;
        [Tooltip("Degrees per second at full stick")]
        [SerializeField] float stickSensitivity = 180f;
        [SerializeField] float pitchLimit = 85f;
        [SerializeField] bool invertY = false;
        [SerializeField] bool lockCursorOnStart = true;

        CharacterController body;
        PlayerInputReader input;
        PlayerInputFrame frame;
        readonly List<IMovementModifier> modifiers = new List<IMovementModifier>();
        Vector3 horizontalVelocity;
        float verticalVelocity;
        float yaw, pitch;
        float currentHeight;
        float lastGroundedTime = float.NegativeInfinity;
        float lastJumpPressedTime = float.NegativeInfinity;
        bool crouchToggled;

        public PlayerStance Stance { get; private set; } = PlayerStance.Standing;
        public bool IsGrounded => body != null && body.isGrounded;
        public bool IsSprinting { get; private set; }
        public Vector3 Velocity => body != null ? body.velocity : Vector3.zero;
        public Vector3 Position => transform.position;
        public Transform CameraPivot => cameraPivot;

        /// <summary>The input read this frame, for debug tools.</summary>
        public PlayerInputFrame LastInput => frame;

        /// <summary>Product of every active modifier's SpeedMultiplier (encumbrance, injury, exhaustion).</summary>
        public float SpeedMultiplier
        {
            get
            {
                float m = 1f;
                for (int i = 0; i < modifiers.Count; i++)
                    if (modifiers[i] != null) m *= Mathf.Max(0f, modifiers[i].SpeedMultiplier);
                return m;
            }
        }

        public void AddMovementModifier(IMovementModifier modifier)
        {
            if (modifier != null && !modifiers.Contains(modifier)) modifiers.Add(modifier);
        }

        public void RemoveMovementModifier(IMovementModifier modifier) => modifiers.Remove(modifier);

        /// <summary>Settings exposed for other systems (e.g. encumbrance) to adjust at runtime.</summary>
        public PlayerMovementSettings Movement { get => movement; set => movement = value; }

        void Reset()
        {
            var cc = GetComponent<CharacterController>();
            ConfigureBody(cc, standingHeight);
        }

        void Awake()
        {
            body = GetComponent<CharacterController>();
            currentHeight = standingHeight;
            ConfigureBody(body, currentHeight);
            yaw = transform.eulerAngles.y;
            input = CreateInputReader();
        }

        PlayerInputReader CreateInputReader()
        {
#if UNITY_EDITOR
            if (inputActions == null)
                inputActions = UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>(PlayerInputReader.DefaultAssetPath);
#endif
            if (inputActions == null)
            {
                Debug.LogError($"{name}: no input actions asset assigned; the player can't be controlled. Rebuild the player prefab (Frontier > Player > Rebuild Player Prefab).", this);
                return null;
            }
            return new PlayerInputReader(inputActions);
        }

        void OnEnable()
        {
            input?.Enable();
            if (lockCursorOnStart) SetCursorLocked(true);
        }

        void OnDisable()
        {
            input?.Disable();
            SetCursorLocked(false);
        }

        void OnDestroy() => input?.Dispose();

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            frame = input != null ? input.Read() : default;
            HandleCursor();
            UpdateLook(dt);
            UpdateStance(dt);
            UpdateMovement(dt);
        }

        void HandleCursor()
        {
            if (frame.ReleaseCursorPressed) SetCursorLocked(false);
            else if (frame.CaptureCursorPressed && Cursor.lockState != CursorLockMode.Locked)
                SetCursorLocked(true);
        }

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void UpdateLook(float dt)
        {
            Vector2 delta = frame.LookStick * (stickSensitivity * dt);
            if (Cursor.lockState == CursorLockMode.Locked)
                delta += frame.LookPixels * mouseSensitivity;

            yaw = Mathf.Repeat(yaw + delta.x, 360f);
            pitch = PlayerMovementMath.ClampPitch(pitch + (invertY ? -delta.y : delta.y), pitchLimit);

            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(-pitch, 0f, 0f);
        }

        void UpdateStance(float dt)
        {
            bool wantsCrouch;
            if (toggleCrouch)
            {
                if (frame.CrouchPressed) crouchToggled = !crouchToggled;
                wantsCrouch = crouchToggled;
            }
            else
            {
                wantsCrouch = frame.CrouchHeld;
            }

            if (wantsCrouch) Stance = PlayerStance.Crouching;
            else if (Stance == PlayerStance.Crouching && HasHeadroom(standingHeight))
            {
                Stance = PlayerStance.Standing;
                crouchToggled = false;
            }

            float target = Stance == PlayerStance.Crouching ? crouchHeight : standingHeight;
            float next = Mathf.MoveTowards(currentHeight, target, stanceChangeSpeed * dt);
            // Never grow into a ceiling while standing up.
            if (next > currentHeight && !HasHeadroom(next)) next = currentHeight;
            if (!Mathf.Approximately(next, currentHeight))
            {
                currentHeight = next;
                ConfigureBody(body, currentHeight);
            }

            if (cameraPivot != null)
            {
                var p = cameraPivot.localPosition;
                p.y = currentHeight - eyeBelowTop;
                cameraPivot.localPosition = p;
            }
        }

        bool HasHeadroom(float height)
        {
            if (height <= currentHeight) return true;
            float r = body.radius * 0.95f;
            Vector3 bottom = transform.position + Vector3.up * (currentHeight - r);
            float distance = height - currentHeight;
            return !Physics.SphereCast(bottom, r, Vector3.up, out _, distance + body.skinWidth,
                ~0, QueryTriggerInteraction.Ignore);
        }

        void UpdateMovement(float dt)
        {
            bool grounded = body.isGrounded;
            if (grounded) lastGroundedTime = Time.time;
            if (frame.JumpPressed) lastJumpPressedTime = Time.time;

            Vector2 move = frame.Move;
            bool crouching = Stance == PlayerStance.Crouching;
            bool sprintHeld = frame.SprintHeld;
            float speed = PlayerMovementMath.TargetSpeed(movement, move, sprintHeld, crouching) * SpeedMultiplier;
            IsSprinting = grounded && !crouching && sprintHeld && PlayerMovementMath.CanSprint(move);

            Vector3 wishDir = transform.right * move.x + transform.forward * move.y;
            if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();
            Vector3 target = wishDir.sqrMagnitude > 0f ? wishDir.normalized * speed : Vector3.zero;

            horizontalVelocity = grounded
                ? PlayerMovementMath.StepHorizontal(horizontalVelocity, target, movement.groundAcceleration, movement.groundDeceleration, dt)
                : PlayerMovementMath.StepHorizontal(horizontalVelocity, target, movement.airAcceleration, movement.airAcceleration * 0.25f, dt);

            if (grounded && verticalVelocity < 0f) verticalVelocity = -2f; // keep contact on slopes and steps

            bool jumpBuffered = Time.time - lastJumpPressedTime <= jumpBuffer;
            bool canJump = Time.time - lastGroundedTime <= coyoteTime && Stance == PlayerStance.Standing;
            if (jumpBuffered && canJump && verticalVelocity <= 0f)
            {
                verticalVelocity = PlayerMovementMath.JumpVelocity(movement.jumpHeight, movement.gravity);
                lastJumpPressedTime = float.NegativeInfinity;
                lastGroundedTime = float.NegativeInfinity;
            }

            verticalVelocity += movement.gravity * dt;

            var flags = body.Move((horizontalVelocity + Vector3.up * verticalVelocity) * dt);
            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f) verticalVelocity = 0f;
            if ((flags & CollisionFlags.Sides) != 0)
            {
                // Bleed off speed into walls so the player doesn't keep pushing at full speed.
                Vector3 actual = body.velocity; actual.y = 0f;
                if (actual.sqrMagnitude < horizontalVelocity.sqrMagnitude) horizontalVelocity = actual;
            }
        }

        void ConfigureBody(CharacterController cc, float height)
        {
            if (cc == null) return;
            cc.height = height;
            cc.center = new Vector3(0f, height * 0.5f, 0f);
            if (cc.radius > height * 0.5f) cc.radius = height * 0.5f;
            if (cc.stepOffset > height - 0.05f) cc.stepOffset = Mathf.Max(0f, height - 0.05f);
        }

        void OnValidate()
        {
            standingHeight = Mathf.Max(0.5f, standingHeight);
            crouchHeight = Mathf.Clamp(crouchHeight, 0.5f, standingHeight);
            eyeBelowTop = Mathf.Clamp(eyeBelowTop, 0f, crouchHeight * 0.5f);
            pitchLimit = Mathf.Clamp(pitchLimit, 10f, 89f);
        }
    }
}
