using System;
using System.Collections.Generic;
using Frontier.Contracts;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// Deterministic <see cref="IWoundService"/>. Stores wounds, applies treatment flags by
    /// <see cref="TreatmentRules"/>, and changes nothing over time until a test calls <see cref="Advance"/>.
    /// <para>Fake rules (simple on purpose; the real module owns the tuning):</para>
    /// <list type="bullet">
    /// <item>Opening bleeding = <see cref="BaseBleedingPerHour"/> for the type x severity.</item>
    /// <item>Bandage halves bleeding, stitch or poultice sets it to a quarter of the opening rate, cautery stops it.</item>
    /// <item>Extraction succeeds unless <see cref="FailNextExtraction"/> is set; a failed one raises severity by 0.1.</item>
    /// <item><see cref="Advance"/> deals bleeding to <see cref="Body"/> (if set) and heals at
    /// <see cref="HealingPerHour"/>; wounds with a retained projectile do not heal. Infection only via
    /// <see cref="SetInfection"/>.</item>
    /// </list>
    /// Raises plain C# events; no bus publishing until the bus and fake installers are on main.
    /// </summary>
    public sealed class FakeWoundService : IWoundService
    {
        private readonly List<WoundState> _wounds = new List<WoundState>();
        private readonly List<TreatmentRequest> _treatments = new List<TreatmentRequest>();
        private readonly Dictionary<int, float> _openingBleed = new Dictionary<int, float>();
        private int _nextId = 1;

        /// <summary>Damage target for bleeding during <see cref="Advance"/>. Optional.</summary>
        public IDamageable Body { get; set; }

        /// <summary>Healing per game hour on treated or minor wounds (adds to <see cref="WoundState.Healing01"/>).</summary>
        public float HealingPerHour { get; set; } = 0.01f;

        /// <summary>Game hours since save start, used for <see cref="WoundState.OpenedAtGameHours"/>. Advance moves it.</summary>
        public double NowGameHours { get; set; }

        /// <summary>When true the next <see cref="TreatmentKind.ExtractProjectile"/> fails, then the flag clears.</summary>
        public bool FailNextExtraction { get; set; }

        public IReadOnlyList<TreatmentRequest> Treatments => _treatments;

        public event Action<WoundState> Opened;
        public event Action<TreatmentRequest, TreatmentOutcome> Treated;
        public event Action<WoundState> Infected;
        public event Action<WoundState, bool> Closed;

        public IReadOnlyList<WoundState> Wounds => _wounds.ToArray();

        public float TotalBleedingPerHour
        {
            get
            {
                var total = 0f;
                foreach (var w in _wounds)
                    total += w.BleedingPerHour;
                return total;
            }
        }

        /// <summary>Health points per game hour a wound of this type bleeds at severity 1, before treatment.</summary>
        public static float BaseBleedingPerHour(WoundType type)
        {
            switch (type)
            {
                case WoundType.Cut: return 4f;
                case WoundType.Laceration: return 40f;
                case WoundType.Gunshot: return 60f;
                case WoundType.Puncture: return 20f;
                case WoundType.Bite: return 30f;
                default: return 0f;
            }
        }

        public bool TryGet(int woundId, out WoundState wound)
        {
            var i = IndexOf(woundId);
            wound = i >= 0 ? _wounds[i] : default;
            return i >= 0;
        }

        public int Open(WoundType type, BodyRegion region, float severity01, string sourceId, bool projectileRetained = false)
        {
            var severity = Mathf.Clamp01(severity01);
            var wound = new WoundState
            {
                Id = _nextId++,
                Type = type,
                Region = region,
                Severity01 = severity,
                BleedingPerHour = BaseBleedingPerHour(type) * severity,
                Flags = projectileRetained ? WoundFlags.ProjectileRetained : WoundFlags.None,
                OpenedAtGameHours = NowGameHours,
                SourceId = sourceId ?? string.Empty,
            };
            _wounds.Add(wound);
            _openingBleed[wound.Id] = wound.BleedingPerHour;
            Opened?.Invoke(wound);
            return wound.Id;
        }

        public TreatmentOutcome Treat(in TreatmentRequest request)
        {
            var outcome = Apply(request);
            _treatments.Add(request);
            Treated?.Invoke(request, outcome);
            return outcome;
        }

        private TreatmentOutcome Apply(in TreatmentRequest request)
        {
            var i = IndexOf(request.WoundId);
            if (i < 0)
                return TreatmentOutcome.UnknownWound;
            var w = _wounds[i];
            if (!TreatmentRules.Applies(request.Kind, w.Type))
                return TreatmentOutcome.NotApplicable;
            if (TreatmentRules.IsBlocked(request.Kind, w))
                return TreatmentOutcome.Blocked;

            var flag = TreatmentRules.FlagFor(request.Kind);
            if (flag != WoundFlags.None && w.Has(flag))
                return TreatmentOutcome.AlreadyApplied;

            var opening = _openingBleed[w.Id];
            switch (request.Kind)
            {
                case TreatmentKind.Bandage:
                    w.BleedingPerHour *= 0.5f;
                    break;
                case TreatmentKind.Stitch:
                case TreatmentKind.Poultice:
                    w.BleedingPerHour = Mathf.Min(w.BleedingPerHour, opening * 0.25f);
                    break;
                case TreatmentKind.Cauterise:
                    w.BleedingPerHour = 0f;
                    break;
                case TreatmentKind.ExtractProjectile:
                    if (!w.Has(WoundFlags.ProjectileRetained))
                        return TreatmentOutcome.AlreadyApplied;
                    if (FailNextExtraction)
                    {
                        FailNextExtraction = false;
                        w.Severity01 = Mathf.Clamp01(w.Severity01 + 0.1f);
                        _wounds[i] = w;
                        return TreatmentOutcome.Failed;
                    }
                    w.Flags &= ~WoundFlags.ProjectileRetained;
                    break;
            }
            w.Flags |= flag;
            _wounds[i] = w;
            return TreatmentOutcome.Applied;
        }

        public float ImpairmentOf(BodyRegion region)
        {
            var worst = 0f;
            foreach (var w in _wounds)
            {
                if (region != BodyRegion.None && w.Region != region)
                    continue;
                var impairment = w.Type == WoundType.Fracture && !w.Has(WoundFlags.Splinted)
                    ? 1f
                    : w.Severity01 * (1f - w.Healing01);
                worst = Mathf.Max(worst, impairment);
            }
            return Mathf.Clamp01(worst);
        }

        public bool Remove(int woundId)
        {
            var i = IndexOf(woundId);
            if (i < 0)
                return false;
            var w = _wounds[i];
            _wounds.RemoveAt(i);
            _openingBleed.Remove(woundId);
            Closed?.Invoke(w, false);
            return true;
        }

        /// <summary>Test setter: sets infection and the <see cref="WoundFlags.Infected"/> flag (on when above 0).</summary>
        public void SetInfection(int woundId, float infection01)
        {
            var i = IndexOf(woundId);
            if (i < 0)
                return;
            var w = _wounds[i];
            var wasInfected = w.IsInfected;
            w.Infection01 = Mathf.Clamp01(infection01);
            if (w.Infection01 > 0f)
                w.Flags |= WoundFlags.Infected;
            else
                w.Flags &= ~WoundFlags.Infected;
            _wounds[i] = w;
            if (!wasInfected && w.IsInfected)
                Infected?.Invoke(w);
        }

        /// <summary>Moves fake time forward: deals bleeding to <see cref="Body"/> and heals wounds.
        /// Wounds that reach Healing01 = 1 are removed and raise <see cref="Closed"/> with healed = true.</summary>
        public void Advance(float gameHours)
        {
            if (gameHours <= 0f)
                return;
            NowGameHours += gameHours;

            var bleeding = TotalBleedingPerHour * gameHours;
            if (Body != null && bleeding > 0f)
                Body.TakeDamage(DamageInfo.Unlocated(bleeding, DamageType.Bleeding, "wounds")
                    .With(DamageFlags.OverTime | DamageFlags.IgnoresProtection));

            for (var i = _wounds.Count - 1; i >= 0; i--)
            {
                var w = _wounds[i];
                if (w.Has(WoundFlags.ProjectileRetained))
                    continue;
                w.Healing01 = Mathf.Clamp01(w.Healing01 + HealingPerHour * gameHours);
                if (w.Healing01 >= 1f)
                {
                    _wounds.RemoveAt(i);
                    _openingBleed.Remove(w.Id);
                    Closed?.Invoke(w, true);
                }
                else
                {
                    _wounds[i] = w;
                }
            }
        }

        private int IndexOf(int woundId)
        {
            for (var i = 0; i < _wounds.Count; i++)
                if (_wounds[i].Id == woundId)
                    return i;
            return -1;
        }
    }
}
