using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// How deep a body (person, horse, animal) is in the water, from the research doc's depth and current bands.
    /// Order matters: higher values are more dangerous, so <c>band &gt;= WadingBand.Wade</c> is a valid test.
    /// </summary>
    public enum WadingBand
    {
        /// <summary>Not in water.</summary>
        Dry = 0,
        /// <summary>Ankle to just below the knee: splash VFX and audio, wet boots.</summary>
        Splash = 1,
        /// <summary>Knee to thigh: slower movement, drag and sideways push from current.</summary>
        Wade = 2,
        /// <summary>Waist to chest: strong push, stamina drain, no long guns, gear starts getting wet.</summary>
        DeepWade = 3,
        /// <summary>Above the chest: feet off the bottom, stamina-limited swimming, pushed downstream.</summary>
        Swim = 4,
        /// <summary>
        /// Current is too strong: knocked off the feet while wading, or unable to make headway while swimming.
        /// Loss of control, drowning risk.
        /// </summary>
        SweptAway = 5,
    }

    /// <summary>
    /// Body dimensions used to turn water depth into a <see cref="WadingBand"/>. Plain data; presets are tuning defaults.
    /// </summary>
    public struct WaderProfile
    {
        /// <summary>Height from feet (or hooves) to the top of the head or withers, metres.</summary>
        public float StandingHeightM;

        /// <summary>
        /// Depth × speed (m²/s) at which the current knocks this body off its feet. Flood-safety research puts the
        /// limit for an adult person at roughly 0.5–0.6 m²/s.
        /// </summary>
        public float SweptAwayDepthTimesSpeedM2PerS;

        /// <summary>
        /// Once swimming, the body is swept away when the horizontal current is faster than this, metres per second
        /// (it can no longer make headway).
        /// </summary>
        public float MaxSwimSpeedMetresPerSecond;

        public WaderProfile(float standingHeightM, float sweptAwayDepthTimesSpeedM2PerS, float maxSwimSpeedMetresPerSecond)
        {
            StandingHeightM = standingHeightM;
            SweptAwayDepthTimesSpeedM2PerS = sweptAwayDepthTimesSpeedM2PerS;
            MaxSwimSpeedMetresPerSecond = maxSwimSpeedMetresPerSecond;
        }

        /// <summary>Clothed adult person: 1.75 m, loses footing at 0.6 m²/s, swims at up to 1.0 m/s.</summary>
        public static WaderProfile Human => new WaderProfile(1.75f, 0.6f, 1.0f);

        /// <summary>
        /// Saddle horse: 1.55 m at the withers, loses footing at 1.2 m²/s, swims at up to 1.5 m/s.
        /// Placeholder values until the Horses workstream tunes them.
        /// </summary>
        public static WaderProfile Horse => new WaderProfile(1.55f, 1.2f, 1.5f);
    }

    /// <summary>Result of <see cref="WadingRules.Evaluate"/> for one body at one moment.</summary>
    public struct WadingState
    {
        /// <summary>The band to drive locomotion, VFX, audio and wetness from.</summary>
        public WadingBand Band;

        /// <summary>How far the water surface is above the feet, metres (0 when dry).</summary>
        public float ImmersionDepthM;

        /// <summary><see cref="ImmersionDepthM"/> divided by standing height, clamped to 0–1. 1 = fully submerged.</summary>
        public float Immersion01;

        /// <summary>Current velocity at this point, metres per second (world space). Apply as push or drag.</summary>
        public Vector3 CurrentVelocityMetresPerSecond;

        /// <summary>Immersion depth × horizontal current speed, m²/s. The wading hazard metric behind <see cref="WadingBand.SweptAway"/>.</summary>
        public float HazardDepthTimesSpeedM2PerS;

        /// <summary>A dry state.</summary>
        public static WadingState Dry => default;
    }

    /// <summary>
    /// Shared depth-band rules so the player, horses and animals agree on what "waist deep" means.
    /// Bands are fractions of <see cref="WaderProfile.StandingHeightM"/>.
    /// </summary>
    public static class WadingRules
    {
        /// <summary>Immersion fraction at which <see cref="WadingBand.Wade"/> starts (about knee height).</summary>
        public const float WadeFromFraction = 0.25f;

        /// <summary>Immersion fraction at which <see cref="WadingBand.DeepWade"/> starts (about the waist).</summary>
        public const float DeepWadeFromFraction = 0.5f;

        /// <summary>Immersion fraction at which <see cref="WadingBand.Swim"/> starts (about the chest).</summary>
        public const float SwimFromFraction = 0.8f;

        /// <summary>
        /// Classifies a body whose feet are at world Y <paramref name="feetHeightM"/> standing in <paramref name="water"/>.
        /// Feet above the surface (on a log, a bridge) are <see cref="WadingBand.Dry"/>. In <see cref="WadingBand.Splash"/>
        /// depth the current never sweeps a body away. While wading, the body is swept away when immersion × current speed
        /// reaches <see cref="WaderProfile.SweptAwayDepthTimesSpeedM2PerS"/>; while swimming, when the current is faster than
        /// <see cref="WaderProfile.MaxSwimSpeedMetresPerSecond"/>.
        /// </summary>
        public static WadingState Evaluate(in WaterSample water, float feetHeightM, in WaderProfile profile)
        {
            float immersion = water.SurfaceHeightM - feetHeightM;
            if (immersion <= 0f || profile.StandingHeightM <= 0f)
                return WadingState.Dry;

            float fraction = Mathf.Clamp01(immersion / profile.StandingHeightM);
            Vector3 v = water.FlowVelocityMetresPerSecond;
            float horizontalSpeed = new Vector2(v.x, v.z).magnitude;
            float hazard = immersion * horizontalSpeed;

            WadingBand band;
            if (fraction >= SwimFromFraction) band = WadingBand.Swim;
            else if (fraction >= DeepWadeFromFraction) band = WadingBand.DeepWade;
            else if (fraction >= WadeFromFraction) band = WadingBand.Wade;
            else band = WadingBand.Splash;

            if (band == WadingBand.Swim)
            {
                if (horizontalSpeed > profile.MaxSwimSpeedMetresPerSecond) band = WadingBand.SweptAway;
            }
            else if (band >= WadingBand.Wade && hazard >= profile.SweptAwayDepthTimesSpeedM2PerS)
            {
                band = WadingBand.SweptAway;
            }

            return new WadingState
            {
                Band = band,
                ImmersionDepthM = immersion,
                Immersion01 = fraction,
                CurrentVelocityMetresPerSecond = v,
                HazardDepthTimesSpeedM2PerS = hazard,
            };
        }
    }
}
