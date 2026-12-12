using System;
using System.Collections.Generic;
using Frontier.Core;

namespace Frontier.Fakes
{
    /// <summary>
    /// Fills every service the real modules haven't registered yet with a fake.
    /// The bootstrap calls <see cref="InstallAll(FakeContext)"/> after registering real services; tests call it after
    /// <see cref="GameKernel.Create"/>.
    /// </summary>
    public static class FakeServices
    {
        /// <summary>Run every <see cref="IFakeInstaller"/> in this assembly against the active Services registry.</summary>
        public static FakeContext InstallAll()
        {
            var ctx = FakeContext.FromServices();
            InstallAll(ctx);
            return ctx;
        }

        /// <summary>Run every <see cref="IFakeInstaller"/> in this assembly, ordered by Order then type name.</summary>
        public static void InstallAll(FakeContext ctx)
        {
            foreach (var installer in FindInstallers())
            {
                try { installer.Install(ctx); }
                catch (Exception e)
                {
                    Log.Error("Fakes", $"{installer.GetType().Name} failed: {e.Message}");
                    Log.Exception(e);
                }
            }
        }

        public static List<IFakeInstaller> FindInstallers()
        {
            var list = new List<IFakeInstaller>();
            foreach (var t in typeof(FakeServices).Assembly.GetTypes())
            {
                if (t.IsAbstract || t.IsInterface || !typeof(IFakeInstaller).IsAssignableFrom(t)) continue;
                if (t.GetConstructor(Type.EmptyTypes) == null)
                {
                    Log.Warn("Fakes", $"{t.Name} has no parameterless constructor; skipped.");
                    continue;
                }
                list.Add((IFakeInstaller)Activator.CreateInstance(t));
            }
            list.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : string.CompareOrdinal(a.GetType().FullName, b.GetType().FullName));
            return list;
        }
    }
}
