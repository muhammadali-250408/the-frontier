using NUnit.Framework;
using UnityEngine;

namespace Frontier.Player.Tests
{
    public class PlayerMovementMathTests
    {
        static readonly PlayerMovementSettings S = PlayerMovementSettings.Default;

        [Test]
        public void JumpVelocity_ReachesRequestedHeight()
        {
            float v = PlayerMovementMath.JumpVelocity(1f, -18f);
            float apex = v * v / (2f * 18f);
            Assert.That(apex, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void JumpVelocity_ZeroForInvalidInput()
        {
            Assert.That(PlayerMovementMath.JumpVelocity(0f, -9.81f), Is.EqualTo(0f));
            Assert.That(PlayerMovementMath.JumpVelocity(1f, 9.81f), Is.EqualTo(0f));
        }

        [Test]
        public void TargetSpeed_NoInputIsZero()
        {
            Assert.That(PlayerMovementMath.TargetSpeed(S, Vector2.zero, true, false), Is.EqualTo(0f));
        }

        [Test]
        public void TargetSpeed_WalkSprintCrouch()
        {
            Assert.That(PlayerMovementMath.TargetSpeed(S, Vector2.up, false, false), Is.EqualTo(S.walkSpeed));
            Assert.That(PlayerMovementMath.TargetSpeed(S, Vector2.up, true, false), Is.EqualTo(S.sprintSpeed));
            Assert.That(PlayerMovementMath.TargetSpeed(S, Vector2.up, true, true), Is.EqualTo(S.crouchSpeed));
        }

        [Test]
        public void Sprint_OnlyWhenMovingForward()
        {
            Assert.That(PlayerMovementMath.CanSprint(Vector2.up), Is.True);
            Assert.That(PlayerMovementMath.CanSprint(Vector2.down), Is.False);
            Assert.That(PlayerMovementMath.CanSprint(Vector2.right), Is.False);
            Assert.That(PlayerMovementMath.TargetSpeed(S, Vector2.down, true, false), Is.EqualTo(S.walkSpeed));
        }

        [Test]
        public void TargetSpeed_ScalesWithAnalogueInput()
        {
            Assert.That(PlayerMovementMath.TargetSpeed(S, new Vector2(0f, 0.5f), false, false),
                Is.EqualTo(S.walkSpeed * 0.5f).Within(1e-5f));
        }

        [Test]
        public void StepHorizontal_NeverOvershootsTarget()
        {
            Vector3 v = Vector3.zero;
            Vector3 target = new Vector3(0f, 0f, 3f);
            for (int i = 0; i < 100; i++) v = PlayerMovementMath.StepHorizontal(v, target, 30f, 40f, 0.02f);
            Assert.That(Vector3.Distance(v, target), Is.LessThan(1e-4f));
        }

        [Test]
        public void StepHorizontal_IgnoresVerticalComponent()
        {
            Vector3 v = PlayerMovementMath.StepHorizontal(new Vector3(0f, 5f, 0f), new Vector3(1f, 5f, 0f), 100f, 100f, 1f);
            Assert.That(v.y, Is.EqualTo(0f));
        }

        [Test]
        public void ClampPitch_Limits()
        {
            Assert.That(PlayerMovementMath.ClampPitch(120f, 85f), Is.EqualTo(85f));
            Assert.That(PlayerMovementMath.ClampPitch(-120f, 85f), Is.EqualTo(-85f));
            Assert.That(PlayerMovementMath.ClampPitch(10f, 85f), Is.EqualTo(10f));
        }
    }
}
