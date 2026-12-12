using NUnit.Framework;

namespace Frontier.Player.Tests
{
    /// <summary>Placeholder so the test assembly is never empty. The module owner replaces it with real tests.</summary>
    public class PlayerAssemblyTests
    {
        [Test]
        public void RuntimeAssemblyLoads()
        {
            var asm = System.AppDomain.CurrentDomain.GetAssemblies();
            Assert.That(System.Array.Exists(asm, a => a.GetName().Name == "Frontier.Player"), Is.True);
        }
    }
}
