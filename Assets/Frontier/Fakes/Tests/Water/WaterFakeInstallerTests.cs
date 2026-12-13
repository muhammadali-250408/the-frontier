using Frontier.Contracts;
using Frontier.Core;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Fakes.Tests
{
    public class WaterFakeInstallerTests
    {
        private sealed class RealWater : IWaterQuery
        {
            public bool TryGetWater(Vector3 worldPos, out WaterSample sample) { sample = default; return false; }
            public bool TryGetSurfaceHeight(Vector3 worldPos, out float surfaceHeightM) { surfaceHeightM = 0f; return false; }
            public bool TryFindNearestWater(Vector3 fromWorldPos, float maxRadiusM, bool potableOnly, out Vector3 point, out WaterSample sample)
            { point = default; sample = default; return false; }
        }

        [Test]
        public void InstallsDryFakeAndRiverCommand()
        {
            using (var kernel = GameKernel.Create())
            using (FakeServices.InstallAll())
            {
                var water = Services.Get<IWaterQuery>();
                Assert.That(water, Is.InstanceOf<FakeWaterQuery>());
                Assert.That(water.TryGetWater(Vector3.zero, out _), Is.False);

                Assert.That(kernel.Commands.Execute("water.river 0 0.5").Success, Is.True);
                Assert.That(water.TryGetWater(Vector3.zero, out var s), Is.True);
                Assert.That(s.FlowSpeedMetresPerSecond, Is.EqualTo(0.5f).Within(1e-4f));

                Assert.That(kernel.Commands.Execute("water.clear").Success, Is.True);
                Assert.That(water.TryGetWater(Vector3.zero, out _), Is.False);
            }
        }

        [Test]
        public void RealWaterWins()
        {
            using (var kernel = GameKernel.Create())
            {
                var real = new RealWater();
                Services.Register<IWaterQuery>(real);
                using (FakeServices.InstallAll())
                {
                    Assert.That(Services.Get<IWaterQuery>(), Is.SameAs(real));
                    Assert.That(kernel.Commands.Execute("water.river").Success, Is.False);
                }
            }
        }
    }
}
