using System;
using System.Collections.Generic;
using Frontier.Contracts;

namespace Frontier.Fakes
{
    /// <summary>
    /// Deterministic stand-in for <see cref="ISurvivalStats"/>. Nothing changes on its own: set values with
    /// <see cref="Set"/>, give a stat a base rate with <see cref="SetBaseRatePerHour"/>, and move time with
    /// <see cref="Advance"/>. Modifiers are combined exactly as the contract describes, so consumers can test
    /// fires, clothing and illness against it. Threshold crossings are raised on <see cref="ThresholdCrossed"/>
    /// (wire it to the event bus in the fake installer).
    /// </summary>
    public sealed class FakeSurvivalStats : ISurvivalStats
    {
        private readonly float[] _values = new float[SurvivalStatLimits.All.Length];
        private readonly float[] _baseRates = new float[SurvivalStatLimits.All.Length];
        private readonly List<IStatModifier> _modifiers = new List<IStatModifier>();
        private readonly List<StatDelta> _applied = new List<StatDelta>();

        /// <summary>Raised whenever a stat changes severity band.</summary>
        public event Action<StatThresholdCrossed> ThresholdCrossed;

        /// <summary>Every delta passed to <see cref="Apply"/>, in order, for assertions.</summary>
        public IReadOnlyList<StatDelta> AppliedDeltas => _applied;

        /// <summary>Modifiers currently added, in the order they were added.</summary>
        public IReadOnlyList<IStatModifier> Modifiers => _modifiers;

        public FakeSurvivalStats()
        {
            Reset();
        }

        /// <summary>Back to a fresh character: default values, zero base rates, no modifiers, no history. Raises no events.</summary>
        public void Reset()
        {
            foreach (var stat in SurvivalStatLimits.All)
            {
                _values[(int)stat] = SurvivalStatLimits.Default(stat);
                _baseRates[(int)stat] = 0f;
            }
            _modifiers.Clear();
            _applied.Clear();
        }

        public float Get(StatId stat)
        {
            return _values[(int)stat];
        }

        public StatSeverity GetSeverity(StatId stat)
        {
            return SurvivalStatLimits.SeverityOf(stat, _values[(int)stat]);
        }

        public float GetRatePerHour(StatId stat)
        {
            float multiply = 1f, add = 0f;
            for (int i = 0; i < _modifiers.Count; i++)
            {
                var m = _modifiers[i];
                if (m.Stat != stat) continue;
                if (m.Type == StatModifierType.RateMultiply) multiply *= m.Value;
                else add += m.Value;
            }
            return _baseRates[(int)stat] * multiply + add;
        }

        public void Apply(StatDelta delta)
        {
            _applied.Add(delta);
            Set(delta.Stat, _values[(int)delta.Stat] + delta.Amount);
        }

        public void AddModifier(IStatModifier modifier)
        {
            if (modifier == null) throw new ArgumentNullException(nameof(modifier));
            if (!_modifiers.Contains(modifier)) _modifiers.Add(modifier);
        }

        public bool RemoveModifier(IStatModifier modifier)
        {
            return _modifiers.Remove(modifier);
        }

        /// <summary>Sets a stat (clamped) and raises <see cref="ThresholdCrossed"/> if its band changed.</summary>
        public void Set(StatId stat, float value)
        {
            var before = GetSeverity(stat);
            _values[(int)stat] = SurvivalStatLimits.Clamp(stat, value);
            var after = GetSeverity(stat);
            if (before != after)
            {
                ThresholdCrossed?.Invoke(new StatThresholdCrossed
                {
                    Stat = stat,
                    Previous = before,
                    Current = after,
                    Direction = SurvivalStatLimits.DirectionOf(stat, _values[(int)stat]),
                    Value = _values[(int)stat],
                });
            }
        }

        /// <summary>Rate the stat changes with no modifiers, units per game hour (default 0 for every stat).</summary>
        public void SetBaseRatePerHour(StatId stat, float ratePerHour)
        {
            _baseRates[(int)stat] = ratePerHour;
        }

        /// <summary>Moves every stat forward by <paramref name="gameHours"/> at its current net rate, in one step.</summary>
        public void Advance(float gameHours)
        {
            if (gameHours < 0f) throw new ArgumentOutOfRangeException(nameof(gameHours), "Time only moves forward.");
            foreach (var stat in SurvivalStatLimits.All)
            {
                float rate = GetRatePerHour(stat);
                if (rate != 0f) Set(stat, _values[(int)stat] + rate * gameHours);
            }
        }
    }
}
