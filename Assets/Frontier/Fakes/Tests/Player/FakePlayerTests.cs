using Frontier.Contracts;
using NUnit.Framework;

namespace Frontier.Fakes.Tests
{
    public class FakePlayerTests
    {
        sealed class Mod : IMovementModifier
        {
            public float SpeedMultiplier { get; set; }
        }

        [Test]
        public void ModifiersMultiplyAndIgnoreDuplicates()
        {
            var p = new FakePlayer();
            var half = new Mod { SpeedMultiplier = 0.5f };
            p.AddMovementModifier(half);
            p.AddMovementModifier(half);
            p.AddMovementModifier(new Mod { SpeedMultiplier = 0.5f });
            Assert.That(p.Modifiers.Count, Is.EqualTo(2));
            Assert.That(p.SpeedMultiplier, Is.EqualTo(0.25f).Within(1e-6f));
            p.RemoveMovementModifier(half);
            Assert.That(p.SpeedMultiplier, Is.EqualTo(0.5f).Within(1e-6f));
        }

        [Test]
        public void NegativeModifierClampsToZero()
        {
            var p = new FakePlayer();
            p.AddMovementModifier(new Mod { SpeedMultiplier = -1f });
            Assert.That(p.SpeedMultiplier, Is.EqualTo(0f));
        }
    }
}
