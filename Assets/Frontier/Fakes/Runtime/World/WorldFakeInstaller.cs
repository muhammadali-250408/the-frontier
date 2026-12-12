using Frontier.Contracts;

namespace Frontier.Fakes
{
    /// <summary>
    /// Registers <see cref="FakeWorldStreaming"/> as <see cref="IWorldStreaming"/> and a flat
    /// <see cref="FakeWorldQuery"/> as <see cref="IWorldQuery"/> over the vertical-slice grid.
    /// The streaming fake loads nothing until a test or sandbox calls Load or UpdateFromSources;
    /// until then the query fake reports cells as not loaded but still answers height and surface.
    /// </summary>
    public sealed class WorldFakeInstaller : IFakeInstaller
    {
        public int Order => 0;

        public void Install(FakeContext ctx)
        {
            var grid = WorldGridSpec.VerticalSlice;
            var streaming = new FakeWorldStreaming(grid, ctx.Events);
            ctx.Registry.Register<IWorldStreaming>(streaming);
            ctx.Registry.Register<IWorldQuery>(new FakeWorldQuery(grid, streaming));
        }
    }
}
