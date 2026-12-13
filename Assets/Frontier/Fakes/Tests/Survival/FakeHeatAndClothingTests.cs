using Frontier.Contracts;
using Frontier.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Fakes.Tests
{
    public class FakeHeatAndClothingTests
    {
        [Test]
        public void HeatFallsOffLinearlyAndSums()
        {
            var registry = new FakeHeatSourceRegistry();
            var fire = new FakeHeatSource(Vector3.zero, 10000f, 4f);
            registry.Register(fire);

            Assert.That(registry.HeatWattsAt(Vector3.zero), Is.EqualTo(10000f).Within(1e-3f));
            Assert.That(registry.HeatWattsAt(new Vector3(2f, 0f, 0f)), Is.EqualTo(5000f).Within(1e-3f));
            Assert.That(registry.HeatWattsAt(new Vector3(4f, 0f, 0f)), Is.EqualTo(0f));
            Assert.That(registry.HeatWattsAt(new Vector3(10f, 0f, 0f)), Is.EqualTo(0f));

            registry.Register(new FakeHeatSource(new Vector3(4f, 0f, 0f), 2000f, 4f));
            Assert.That(registry.HeatWattsAt(new Vector3(2f, 0f, 0f)), Is.EqualTo(6000f).Within(1e-3f));
        }

        [Test]
        public void UnlitOrUnregisteredSourcesGiveNoHeat()
        {
            var registry = new FakeHeatSourceRegistry();
            var fire = new FakeHeatSource(Vector3.zero, 10000f, 4f);
            registry.Register(fire);
            registry.Register(fire);
            Assert.That(registry.Sources.Count, Is.EqualTo(1));

            fire.HeatWatts = 0f;
            Assert.That(registry.HeatWattsAt(Vector3.zero), Is.EqualTo(0f));

            fire.HeatWatts = 10000f;
            Assert.That(registry.Unregister(fire), Is.True);
            Assert.That(registry.Unregister(fire), Is.False);
            Assert.That(registry.HeatWattsAt(Vector3.zero), Is.EqualTo(0f));
        }

        [Test]
        public void ThermalProtectionStartsAsWorkClothesAndIsSettable()
        {
            var clothing = new FakeThermalProtectionProvider();
            Assert.That(clothing.Current.InsulationClo, Is.EqualTo(1f));
            clothing.Current = ThermalProtection.None;
            Assert.That(clothing.Current.InsulationClo, Is.EqualTo(0f));
            IThermalProtectionProvider contract = clothing;
            Assert.That(contract.Current.WaterResistance01, Is.EqualTo(0f));
        }
    }
}
