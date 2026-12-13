using UnityEngine;

namespace Frontier.Player
{
    /// <summary>Tiny on-screen readout for the sandbox: speed, stance, grounded, FPS and controls. F1 toggles it.</summary>
    [RequireComponent(typeof(FirstPersonController))]
    public sealed class PlayerDebugOverlay : MonoBehaviour
    {
        [SerializeField] bool visible = true;

        FirstPersonController controller;
        float smoothedDelta = 1f / 60f;
        GUIStyle style;

        void Awake() => controller = GetComponent<FirstPersonController>();

        void Update()
        {
            smoothedDelta = Mathf.Lerp(smoothedDelta, Time.unscaledDeltaTime, 0.05f);
            if (controller != null && controller.LastInput.ToggleOverlayPressed) visible = !visible;
        }

        void OnGUI()
        {
            if (!visible || controller == null) return;
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true };

            Vector3 v = controller.Velocity;
            float ground = new Vector2(v.x, v.z).magnitude;
            string text =
                $"<b>Player sandbox</b>   {1f / Mathf.Max(smoothedDelta, 1e-4f):0} fps\n" +
                $"speed {ground:0.0} m/s   vertical {v.y:0.0} m/s\n" +
                $"stance {controller.Stance}   grounded {controller.IsGrounded}   sprinting {controller.IsSprinting}   speed x{controller.SpeedMultiplier:0.00}\n" +
                $"position {controller.Position.x:0.0}, {controller.Position.y:0.0}, {controller.Position.z:0.0}\n\n" +
                "WASD move · mouse look · Shift sprint · Ctrl/C crouch · Space jump\n" +
                "Esc frees the mouse, click to recapture · F1 hides this";

            GUI.Box(new Rect(10, 10, 470, 150), GUIContent.none);
            GUI.Label(new Rect(20, 16, 455, 140), text, style);
        }
    }
}
