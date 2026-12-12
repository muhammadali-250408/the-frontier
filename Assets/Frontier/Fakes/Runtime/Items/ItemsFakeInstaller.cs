using Frontier.Contracts;
using Frontier.Core;

namespace Frontier.Fakes
{
    /// <summary>
    /// Installs the inventory, equipment, crafting and spoilage fakes if the real ones are missing, and ages perishables
    /// in every registered inventory on each <see cref="HourPassed"/> and <see cref="TimeSkipped"/>, using the weather
    /// service's air temperature if there is one (20 °C otherwise).
    /// Uses the registered <see cref="IDefinitionCatalog"/>; without one it registers an empty shared one (with a warning).
    /// Debug commands: <c>items.give &lt;item id&gt; [count]</c>, <c>items.list</c>.
    /// </summary>
    public sealed class ItemsFakeInstaller : IFakeInstaller
    {
        /// <summary>After the weather and data fakes.</summary>
        public int Order => 100;

        public void Install(FakeContext ctx)
        {
            if (!ctx.Registry.TryGet(out IDefinitionCatalog catalog))
            {
                Log.Warn("Fakes", "ItemsFakeInstaller: no IDefinitionCatalog registered; registering an empty one.");
                catalog = ctx.Offer<IDefinitionCatalog>(() => new DefinitionCatalog());
            }

            bool hadInventory = ctx.Registry.IsRegistered<IInventoryService>();
            var inventories = ctx.Offer<IInventoryService>(() => new FakeInventoryService(catalog, ctx.Events));
            ctx.Offer<IEquipment>(() => new FakeEquipment(catalog, ctx.Events));
            ctx.Offer<ICraftingService>(() => new FakeCraftingService(catalog, ctx.Events));
            var model = ctx.Offer<ISpoilageModel>(() => new FakeSpoilageModel());

            if (hadInventory || !(inventories is FakeInventoryService fake)) return;

            var spoilage = model as FakeSpoilageModel ?? new FakeSpoilageModel();
            if (ctx.Events != null)
            {
                ctx.Track(ctx.Events.Subscribe<HourPassed>(e => Age(ctx, fake, catalog, spoilage, 1f)));
                ctx.Track(ctx.Events.Subscribe<TimeSkipped>(e => Age(ctx, fake, catalog, spoilage, (float)e.Elapsed.TotalHours)));
            }

            ctx.Command("items.give", "items.give <item id> [count]", args =>
            {
                if (args.Length < 1) return "usage: items.give <item id> [count]";
                int count = 1;
                if (args.Length > 1 && (!int.TryParse(args[1], out count) || count < 1)) return "count must be a positive number";
                fake.Player.TryAdd(new ItemStack(args[0], count), out var rest);
                return $"gave {count - rest.Count}x {args[0]}" + (rest.IsEmpty ? "" : $" ({rest.Count} did not fit or unknown id)");
            });
            ctx.Command("items.list", "items.list", args =>
            {
                var sb = new System.Text.StringBuilder();
                var p = fake.Player;
                for (int i = 0; i < p.SlotCount; i++)
                    if (!p.GetSlot(i).IsEmpty) sb.AppendLine($"{i}: {p.GetSlot(i)}");
                sb.Append($"total {p.TotalWeightKg:0.##} kg");
                return sb.ToString();
            });
        }

        private static void Age(FakeContext ctx, FakeInventoryService service, IDefinitionCatalog catalog,
            FakeSpoilageModel model, float hours)
        {
            if (hours <= 0f) return;
            float temperatureC = 20f, humidity = 0.5f;
            if (ctx.Registry.TryGet(out IWeatherService weather))
            {
                var w = weather.Current;
                temperatureC = w.AirTemperatureC;
                humidity = w.Humidity01;
            }
            var conditions = new SpoilageConditions(temperatureC, humidity);
            foreach (var inventory in new System.Collections.Generic.List<IInventory>(service.All))
                model.Apply(inventory, catalog, hours, conditions, ctx.Events);
        }
    }
}
