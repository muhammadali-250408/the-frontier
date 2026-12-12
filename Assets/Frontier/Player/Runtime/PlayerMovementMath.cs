using UnityEngine;

namespace Frontier.Player
{
    /// <summary>Pure movement maths, kept free of MonoBehaviour so it can be unit tested.</summary>
    public static class PlayerMovementMath
    {
        /// <summary>Launch speed (m/s) needed to reach <paramref name="heightMetres"/> under <paramref name="gravity"/> (negative, m/s²).</summary>
        public static float JumpVelocity(float heightMetres, float gravity)
        {
            if (heightMetres <= 0f || gravity >= 0f) return 0f;
            return Mathf.Sqrt(2f * heightMetres * -gravity);
        }

        /// <summary>
        /// Target ground speed in m/s. Sprint only applies when standing and moving mostly forward.
        /// </summary>
        public static float TargetSpeed(PlayerMovementSettings s, Vector2 input, bool sprintHeld, bool crouching)
        {
            float magnitude = Mathf.Clamp01(input.magnitude);
            if (magnitude < 0.01f) return 0f;
            float speed = crouching ? s.crouchSpeed
                : (sprintHeld && CanSprint(input)) ? s.sprintSpeed
                : s.walkSpeed;
            return speed * magnitude;
        }

        /// <summary>Sprinting is allowed only when the stick/keys point mostly forward.</summary>
        public static bool CanSprint(Vector2 input) => input.y > 0.5f && input.y >= Mathf.Abs(input.x);

        /// <summary>Moves horizontal velocity toward the target with separate acceleration and braking rates.</summary>
        public static Vector3 StepHorizontal(Vector3 current, Vector3 target, float accel, float decel, float dt)
        {
            current.y = 0f;
            target.y = 0f;
            float rate = target.sqrMagnitude > current.sqrMagnitude ? accel : decel;
            return Vector3.MoveTowards(current, target, rate * dt);
        }

        /// <summary>Camera pitch clamp in degrees (positive looks up).</summary>
        public static float ClampPitch(float pitch, float limit) => Mathf.Clamp(pitch, -limit, limit);
    }

    [System.Serializable]
    public struct PlayerMovementSettings
    {
        [Tooltip("m/s")] public float walkSpeed;
        [Tooltip("m/s")] public float sprintSpeed;
        [Tooltip("m/s")] public float crouchSpeed;
        [Tooltip("m/s² when speeding up on the ground")] public float groundAcceleration;
        [Tooltip("m/s² when slowing down on the ground")] public float groundDeceleration;
        [Tooltip("m/s² of steering while airborne")] public float airAcceleration;
        [Tooltip("metres")] public float jumpHeight;
        [Tooltip("m/s², negative")] public float gravity;

        public static PlayerMovementSettings Default => new PlayerMovementSettings
        {
            walkSpeed = 3.2f,
            sprintSpeed = 6.0f,
            crouchSpeed = 1.6f,
            groundAcceleration = 30f,
            groundDeceleration = 40f,
            airAcceleration = 6f,
            jumpHeight = 1.0f,
            gravity = -18f,
        };
    }
}
