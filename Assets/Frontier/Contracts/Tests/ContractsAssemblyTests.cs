using NUnit.Framework;

namespace Frontier.Contracts.Tests
{
    /// <summary>Placeholder so the test assembly is never empty. The module owner replaces it with real tests.</summary>
    public class ContractsAssemblyTests
    {
        [Test]
        public void RuntimeAssemblyLoads()
        {
            var asm = System.AppDomain.CurrentDomain.GetAssemblies();
            Assert.That(System.Array.Exists(asm, a => a.GetName().Name == "Frontier.Contracts"), Is.True);
        }
    }
}
