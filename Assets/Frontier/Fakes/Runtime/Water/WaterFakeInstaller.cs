using System.Globalization;
using Frontier.Contracts;

namespace Frontier.Fakes
{
    /// <summary>
    /// Installs an empty (dry) <see cref="FakeWaterQuery"/> if no real <see cref="IWaterQuery"/> is registered, plus
    /// debug commands to add a test river or clear the water while testing in a sandbox.
    /// </summary>
    public sealed class WaterFakeInstaller : IFakeInstaller
    {
        public int Order => 0;

        public void Install(FakeContext ctx)
        {
            bool hadWater = ctx.Registry.IsRegistered<IWaterQuery>();
            var water = ctx.Offer<IWaterQuery>(() => new FakeWaterQuery());
            if (hadWater || !(water is FakeWaterQuery fake)) return;

            ctx.Command("water.river", "water.river [centreX=0] [flowMetresPerSecond=0.3]  add a 20 m wide test river running north", args =>
            {
                float x = args.Length > 0 && float.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var cx) ? cx : 0f;
                float v = args.Length > 1 && float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var cv) ? cv : 0.3f;
                fake.AddTestRiver(x, v);
                return "Added test river at x=" + x.ToString(CultureInfo.InvariantCulture) + ", flow " + v.ToString(CultureInfo.InvariantCulture) + " m/s";
            });
            ctx.Command("water.clear", "water.clear  remove all fake water", args =>
            {
                fake.Clear();
                return "Cleared fake water";
            });
        }
    }
}
