using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frontier.Game.Tests.PlayMode
{
    /// <summary>
    /// Proves the PlayMode pipeline works in CI: the player loop runs, frames advance
    /// and physics steps. The Bootstrap smoke test (workstream 1.5) replaces or extends this.
    /// </summary>
    public class PlayModeHarnessTests
    {
        [UnityTest]
        public IEnumerator FramesAdvanceInPlayMode()
        {
            int start = Time.frameCount;
            yield return null;
            yield return null;
            Assert.That(Time.frameCount, Is.GreaterThan(start));
        }

        [UnityTest]
        public IEnumerator PhysicsStepsInPlayMode()
        {
            var go = new GameObject("FallingBody");
            try
            {
                var body = go.AddComponent<Rigidbody>();
                float y = go.transform.position.y;
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                Assert.That(body.position.y, Is.LessThan(y));
            }
            finally
            {
                Object.Destroy(go);
            }
        }

        [Test]
        public void GameAssemblyLoads()
        {
            var asms = System.AppDomain.CurrentDomain.GetAssemblies();
            Assert.That(System.Array.Exists(asms, a => a.GetName().Name == "Frontier.Game"), Is.True);
        }
    }
}
