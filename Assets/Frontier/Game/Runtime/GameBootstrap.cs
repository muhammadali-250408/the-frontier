using System;
using Frontier.Contracts;
using Frontier.Core;
using Frontier.Fakes;
using Frontier.Player;
using UnityEngine;

namespace Frontier.Game
{
    /// <summary>
    /// Composition root for the Phase 0 test scene: the only place modules meet.
    /// Creates the core kernel (clock, ticks, event bus, debug commands, save registry), registers the real
    /// player, fills every other service with a fake, drives the kernel each frame, and points the sun
    /// along the sky service so time of day is visible.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] FirstPersonController player;
        [SerializeField] Light sun;
        [Tooltip("Sun intensity at full daylight")]
        [SerializeField] float sunMaxIntensity = 1.3f;
        [Tooltip("In-game start time, HH:MM")]
        [SerializeField] string startTime = "09:00";

        GameKernel _kernel;
        FakeContext _fakes;
        ISkyService _sky;
        Color _ambientSky, _ambientEquator, _ambientGround;

        public IPlayer Player => player;

        void Awake()
        {
            DateTime start = new DateTime(1851, 9, 14, 9, 0, 0);
            if (TimeSpan.TryParse(startTime, out var t)) start = start.Date + t;

            _kernel = GameKernel.Create(start);

            if (player == null) player = FindAnyObjectByType<FirstPersonController>();
            if (player != null) Services.Register<IPlayer>(player);   // before fakes, so FakePlayer doesn't take the slot
            else Debug.LogWarning("[Frontier.Game] No FirstPersonController in the scene; IPlayer is the fake.");

            _fakes = FakeServices.InstallAll();
            foreach (var line in _fakes.Installed) Debug.Log("[Frontier.Game] fake " + line);

            Services.TryGet(out _sky);
            if (sun == null) sun = RenderSettings.sun;
            _ambientSky = RenderSettings.ambientSkyColor;
            _ambientEquator = RenderSettings.ambientEquatorColor;
            _ambientGround = RenderSettings.ambientGroundColor;
        }

        void Update()
        {
            _kernel?.Update(Time.deltaTime);
            UpdateSun();
        }

        void FixedUpdate() => _kernel?.FixedUpdate(Time.fixedDeltaTime);

        void OnDestroy()
        {
            _fakes?.Dispose();
            _kernel?.Dispose();
            _fakes = null;
            _kernel = null;
            RenderSettings.ambientSkyColor = _ambientSky;
            RenderSettings.ambientEquatorColor = _ambientEquator;
            RenderSettings.ambientGroundColor = _ambientGround;
        }

        void UpdateSun()
        {
            if (_sky == null || sun == null) return;
            Vector3 toSun = _sky.SunDirection;
            if (toSun.sqrMagnitude < 1e-6f) return;
            sun.transform.rotation = Quaternion.LookRotation(-toSun.normalized, Vector3.up);
            float aboveHorizon = Mathf.Clamp01(toSun.normalized.y * 4f);   // fade over the last ~15° before sunset
            sun.intensity = sunMaxIntensity * Mathf.Clamp01(_sky.SunIntensity01) * aboveHorizon;
            sun.enabled = sun.intensity > 0.001f;

            float ambient = Mathf.Lerp(0.08f, 1f, Mathf.Clamp01(_sky.AmbientLight01));
            RenderSettings.ambientSkyColor = _ambientSky * ambient;
            RenderSettings.ambientEquatorColor = _ambientEquator * ambient;
            RenderSettings.ambientGroundColor = _ambientGround * ambient;
        }
    }
}
