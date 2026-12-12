using System;
using System.Collections.Generic;
using Frontier.Contracts;

namespace Frontier.Fakes
{
    /// <summary>
    /// Offers <see cref="FakeWorldStreaming"/> as <see cref="IWorldStreaming"/> and a flat
    /// <see cref="FakeWorldQuery"/> as <see cref="IWorldQuery"/> over the vertical-slice grid.
    /// A real service registered earlier wins; the query fake then follows whichever streaming service is registered.
    /// The streaming fake loads nothing until a test, sandbox or debug command loads cells; until then the
    /// query fake reports cells as not loaded but still answers height and surface.
    /// Debug commands (only when the streaming fake is the one registered):
    /// <c>world.load x z</c>, <c>world.unload x z</c>, <c>world.cells</c>, <c>world.origin x z</c>.
    /// </summary>
    public sealed class WorldFakeInstaller : IFakeInstaller
    {
        public int Order => 0;

        public void Install(FakeContext ctx)
        {
            var grid = WorldGridSpec.VerticalSlice;
            var streaming = ctx.Offer<IWorldStreaming>(() => new FakeWorldStreaming(grid, ctx.Events));
            ctx.Offer<IWorldQuery>(() => new FakeWorldQuery(streaming.Grid, streaming));

            if (streaming is FakeWorldStreaming fake)
            {
                ctx.Command("world.load", "world.load <x> <z>", a => TryCell(a, out var c) ? (fake.Load(c) ? "loaded " + c : "not loaded " + c) : Usage("world.load"));
                ctx.Command("world.unload", "world.unload <x> <z>", a => TryCell(a, out var c) ? (fake.Unload(c) ? "unloaded " + c : "not loaded " + c) : Usage("world.unload"));
                ctx.Command("world.origin", "world.origin <x> <z>", a =>
                {
                    if (!TryCell(a, out var c)) return Usage("world.origin");
                    fake.ShiftOrigin(c);
                    return "origin " + c;
                });
                ctx.Command("world.cells", "world.cells", a =>
                {
                    var cells = new List<CellCoord>();
                    fake.GetLoadedCells(cells);
                    return cells.Count == 0 ? "no cells loaded" : string.Join(" ", cells);
                });
            }
        }

        static bool TryCell(string[] args, out CellCoord cell)
        {
            cell = default;
            if (args == null || args.Length < 2) return false;
            if (!int.TryParse(args[0], out int x) || !int.TryParse(args[1], out int z)) return false;
            cell = new CellCoord(x, z);
            return true;
        }

        static string Usage(string name) => "usage: " + name + " <x> <z>";
    }
}
