using System;
using System.Globalization;
using System.Text;
using Frontier.Contracts;
using Frontier.Core;

namespace Frontier.Fakes
{
    /// <summary>
    /// Installs the survival fakes for any survival service that has no real implementation yet:
    /// <see cref="ISurvivalStats"/>, <see cref="IConditionService"/>, <see cref="IHeatSourceRegistry"/> and
    /// <see cref="IThermalProtectionProvider"/>. Fake events are forwarded to the event bus, and the fakes get
    /// debug commands: <c>stats.show</c>, <c>stats.set &lt;stat&gt; &lt;value&gt;</c>, <c>condition.add &lt;id&gt; [severity01]</c>,
    /// <c>condition.end &lt;id&gt;</c>.
    /// </summary>
    public sealed class SurvivalFakeInstaller : IFakeInstaller
    {
        public int Order => 0;

        public void Install(FakeContext ctx)
        {
            bool hadStats = ctx.Registry.IsRegistered<ISurvivalStats>();
            var stats = ctx.Offer<ISurvivalStats>(() => new FakeSurvivalStats());
            if (!hadStats && stats is FakeSurvivalStats fakeStats)
            {
                if (ctx.Events != null)
                {
                    Action<StatThresholdCrossed> forward = e => ctx.Events.Publish(e);
                    fakeStats.ThresholdCrossed += forward;
                    ctx.Track(new Unhook(() => fakeStats.ThresholdCrossed -= forward));
                }
                RegisterStatCommands(ctx, fakeStats);
            }

            bool hadConditions = ctx.Registry.IsRegistered<IConditionService>();
            var conditions = ctx.Offer<IConditionService>(() => new FakeConditionService());
            if (!hadConditions && conditions is FakeConditionService fakeConditions)
            {
                if (ctx.Events != null)
                {
                    Action<ConditionContracted> contracted = e => ctx.Events.Publish(e);
                    Action<ConditionSeverityChanged> changed = e => ctx.Events.Publish(e);
                    Action<ConditionEnded> ended = e => ctx.Events.Publish(e);
                    fakeConditions.Contracted += contracted;
                    fakeConditions.SeverityChanged += changed;
                    fakeConditions.Ended += ended;
                    ctx.Track(new Unhook(() =>
                    {
                        fakeConditions.Contracted -= contracted;
                        fakeConditions.SeverityChanged -= changed;
                        fakeConditions.Ended -= ended;
                    }));
                }
                RegisterConditionCommands(ctx, fakeConditions);
            }

            ctx.Offer<IHeatSourceRegistry>(() => new FakeHeatSourceRegistry());
            ctx.Offer<IThermalProtectionProvider>(() => new FakeThermalProtectionProvider());
        }

        private static void RegisterStatCommands(FakeContext ctx, FakeSurvivalStats stats)
        {
            ctx.Command("stats.show", "stats.show  (list survival stats)", args =>
            {
                var sb = new StringBuilder();
                foreach (var s in SurvivalStatLimits.All)
                {
                    sb.Append(s).Append(' ')
                      .Append(stats.Get(s).ToString("0.###", CultureInfo.InvariantCulture))
                      .Append(" (").Append(stats.GetSeverity(s)).Append(")\n");
                }
                return sb.ToString().TrimEnd();
            });

            ctx.Command("stats.set", "stats.set <hunger|thirst|fatigue|wetness|temp> <value>", args =>
            {
                if (args == null || args.Length < 2) throw new DebugCommandException("missing arguments");
                if (!TryParseStat(args[0], out var stat)) throw new DebugCommandException("unknown stat '" + args[0] + "'");
                if (!float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                    throw new DebugCommandException("not a number: '" + args[1] + "'");
                stats.Set(stat, value);
                return stat + " = " + stats.Get(stat).ToString("0.###", CultureInfo.InvariantCulture) + " (" + stats.GetSeverity(stat) + ")";
            });
        }

        private static void RegisterConditionCommands(FakeContext ctx, FakeConditionService conditions)
        {
            ctx.Command("condition.add", "condition.add <id> [severity01]  (e.g. condition.add cholera 0.5)", args =>
            {
                if (args == null || args.Length < 1) throw new DebugCommandException("missing condition id");
                string id = NormaliseConditionId(args[0]);
                float severity = 0f;
                if (args.Length > 1 && !float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out severity))
                    throw new DebugCommandException("not a number: '" + args[1] + "'");
                bool added = conditions.Contract(id, "debug", severity);
                return (added ? "added " : "already had ") + id;
            });

            ctx.Command("condition.end", "condition.end <id>", args =>
            {
                if (args == null || args.Length < 1) throw new DebugCommandException("missing condition id");
                string id = NormaliseConditionId(args[0]);
                return conditions.End(id, ConditionEndReason.Cleared) ? "ended " + id : "no " + id;
            });
        }

        /// <summary>Accepts enum names (<c>Thirst01</c>) and short names (<c>thirst</c>, <c>temp</c>), case-insensitive.</summary>
        public static bool TryParseStat(string text, out StatId stat)
        {
            stat = default;
            if (string.IsNullOrEmpty(text)) return false;
            switch (text.Trim().ToLowerInvariant())
            {
                case "hunger": stat = StatId.Hunger01; return true;
                case "thirst": stat = StatId.Thirst01; return true;
                case "fatigue": stat = StatId.Fatigue01; return true;
                case "wetness": stat = StatId.Wetness01; return true;
                case "temp":
                case "temperature":
                case "bodytemp": stat = StatId.BodyTemperatureC; return true;
            }
            return Enum.TryParse(text.Trim(), true, out stat) && Enum.IsDefined(typeof(StatId), stat);
        }

        private static string NormaliseConditionId(string text)
        {
            string id = text.Trim().ToLowerInvariant();
            return id.StartsWith(ConditionIds.Prefix, StringComparison.Ordinal) ? id : ConditionIds.Prefix + id;
        }

        private sealed class Unhook : IDisposable
        {
            private Action _undo;
            public Unhook(Action undo) { _undo = undo; }
            public void Dispose() { _undo?.Invoke(); _undo = null; }
        }
    }
}
