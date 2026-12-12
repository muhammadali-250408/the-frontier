using System.Collections.Generic;
using Frontier.Contracts;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>Linear-scan <see cref="IPerceivableRegistry"/>. Results come back in registration order.</summary>
    public sealed class FakePerceivableRegistry : IPerceivableRegistry
    {
        private readonly List<IPerceivable> all = new List<IPerceivable>();

        public IReadOnlyList<IPerceivable> All => all;

        public void Register(IPerceivable perceivable)
        {
            if (perceivable != null && !all.Contains(perceivable)) all.Add(perceivable);
        }

        public void Unregister(IPerceivable perceivable) => all.Remove(perceivable);

        public int QueryNearby(Vector3 centre, float radiusMetres, List<IPerceivable> results)
        {
            results.Clear();
            float r2 = radiusMetres * radiusMetres;
            for (int i = 0; i < all.Count; i++)
                if ((all[i].Position - centre).sqrMagnitude <= r2) results.Add(all[i]);
            return results.Count;
        }
    }
}
