using System;
using System.Collections.Generic;
using Frontier.Contracts;

namespace Frontier.Fakes
{
    /// <summary>
    /// Stand-in for <see cref="IConditionService"/>. Conditions never progress on their own; use
    /// <see cref="SetSeverity"/> and <see cref="AdvanceElapsed"/> to put them in any state. It applies no stat
    /// modifiers. Events are raised on the C# events below (wire them to the event bus in the fake installer).
    /// </summary>
    public sealed class FakeConditionService : IConditionService
    {
        private readonly List<ConditionState> _active = new List<ConditionState>();

        public event Action<ConditionContracted> Contracted;
        public event Action<ConditionSeverityChanged> SeverityChanged;
        public event Action<ConditionEnded> Ended;

        /// <summary>Last remedy id passed to <see cref="Treat"/>, for assertions.</summary>
        public string LastRemedyId { get; private set; }

        public IReadOnlyList<ConditionState> Active => _active;

        public bool Has(string conditionId)
        {
            return IndexOf(conditionId) >= 0;
        }

        public bool TryGet(string conditionId, out ConditionState state)
        {
            int i = IndexOf(conditionId);
            state = i >= 0 ? _active[i] : default;
            return i >= 0;
        }

        public bool Contract(string conditionId, string sourceId, float initialSeverity01 = 0f)
        {
            if (string.IsNullOrEmpty(conditionId)) throw new ArgumentException("Condition id is required.", nameof(conditionId));
            initialSeverity01 = Clamp01(initialSeverity01);
            int i = IndexOf(conditionId);
            if (i >= 0)
            {
                if (initialSeverity01 > _active[i].Severity01) SetSeverity(conditionId, initialSeverity01);
                return false;
            }
            _active.Add(new ConditionState { ConditionId = conditionId, SourceId = sourceId, Severity01 = initialSeverity01 });
            Contracted?.Invoke(new ConditionContracted { ConditionId = conditionId, SourceId = sourceId });
            return true;
        }

        public bool Treat(string conditionId, string remedyId, float effectiveness01)
        {
            int i = IndexOf(conditionId);
            if (i < 0) return false;
            var s = _active[i];
            s.IsTreated = true;
            _active[i] = s;
            LastRemedyId = remedyId;
            return true;
        }

        public bool End(string conditionId, ConditionEndReason reason)
        {
            int i = IndexOf(conditionId);
            if (i < 0) return false;
            _active.RemoveAt(i);
            Ended?.Invoke(new ConditionEnded { ConditionId = conditionId, Reason = reason });
            return true;
        }

        /// <summary>
        /// Sets severity (clamped 0–1). Raises <see cref="SeverityChanged"/> when it crosses a quarter step,
        /// matching the contract. Returns false if the player does not have the condition.
        /// </summary>
        public bool SetSeverity(string conditionId, float severity01)
        {
            int i = IndexOf(conditionId);
            if (i < 0) return false;
            var s = _active[i];
            float before = s.Severity01;
            s.Severity01 = Clamp01(severity01);
            _active[i] = s;
            if (QuarterStep(before) != QuarterStep(s.Severity01))
            {
                SeverityChanged?.Invoke(new ConditionSeverityChanged
                {
                    ConditionId = conditionId, PreviousSeverity01 = before, Severity01 = s.Severity01,
                });
            }
            return true;
        }

        /// <summary>Adds game hours to every active condition's elapsed time.</summary>
        public void AdvanceElapsed(float gameHours)
        {
            for (int i = 0; i < _active.Count; i++)
            {
                var s = _active[i];
                s.ElapsedHours += gameHours;
                _active[i] = s;
            }
        }

        /// <summary>Removes every condition with reason <see cref="ConditionEndReason.Cleared"/>.</summary>
        public void Clear()
        {
            while (_active.Count > 0) End(_active[_active.Count - 1].ConditionId, ConditionEndReason.Cleared);
        }

        private int IndexOf(string conditionId)
        {
            for (int i = 0; i < _active.Count; i++)
                if (_active[i].ConditionId == conditionId) return i;
            return -1;
        }

        private static int QuarterStep(float severity01)
        {
            return (int)Math.Floor(severity01 * 4f);
        }

        private static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }
    }
}
