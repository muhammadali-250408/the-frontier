using Frontier.Contracts;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>An <see cref="IPerceivable"/> with public setters, standing in for the player or an NPC in tests.</summary>
    public sealed class FakePerceivable : IPerceivable
    {
        public FakePerceivable(int id, PerceivableKind kind, Vector3 position, float visibility01 = 1f)
        {
            PerceivableId = id;
            Kind = kind;
            Position = position;
            Visibility01 = visibility01;
        }

        public int PerceivableId { get; }
        public PerceivableKind Kind { get; set; }
        public Vector3 Position { get; set; }
        public Vector3 VelocityMetresPerSecond { get; set; }
        public float Visibility01 { get; set; }
    }
}
