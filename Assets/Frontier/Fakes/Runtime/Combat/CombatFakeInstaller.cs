using System;
using System.Globalization;
using System.Text;
using Frontier.Contracts;
using Frontier.Core;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// Installs the player's <see cref="IHealth"/> (<see cref="FakeHealth"/>, id "player") and
    /// <see cref="IWoundService"/> (<see cref="FakeWoundService"/>) when no real health module registered them, links
    /// the two (hits open wounds, bleeding hurts the body), and forwards their events to the bus as
    /// <see cref="PlayerDamaged"/>, <see cref="DamageDealt"/>, <see cref="PlayerDied"/>, <see cref="WoundOpened"/>,
    /// <see cref="WoundTreated"/>, <see cref="WoundInfected"/> and <see cref="WoundClosed"/>.
    /// <para>Commands: <c>health</c>, <c>damage &lt;amount&gt; [type] [region]</c>, <c>heal &lt;amount&gt;</c>,
    /// <c>kill</c>, <c>revive [health]</c>, <c>god [on|off]</c>, <c>wound &lt;type&gt; &lt;region&gt; [severity01]</c>,
    /// <c>wounds</c>, <c>treat &lt;woundId&gt; &lt;kind&gt;</c>, <c>wounds.advance &lt;gameHours&gt;</c>.</para>
    /// </summary>
    public sealed class CombatFakeInstaller : IFakeInstaller
    {
        public int Order => 0;

        public void Install(FakeContext ctx)
        {
            bool hadHealth = ctx.Registry.IsRegistered<IHealth>();
            bool hadWounds = ctx.Registry.IsRegistered<IWoundService>();
            var health = ctx.Offer<IHealth>(() => new FakeHealth());
            var wounds = ctx.Offer<IWoundService>(() => new FakeWoundService());

            var fakeHealth = hadHealth ? null : health as FakeHealth;
            var fakeWounds = hadWounds ? null : wounds as FakeWoundService;

            if (fakeHealth != null) fakeHealth.Wounds = wounds;
            if (fakeWounds != null) fakeWounds.Body = health;

            if (ctx.Events != null)
            {
                if (fakeHealth != null) ForwardHealth(ctx, fakeHealth);
                if (fakeWounds != null) ForwardWounds(ctx, fakeWounds);
            }

            if (fakeHealth != null) RegisterHealthCommands(ctx, fakeHealth);
            if (fakeWounds != null) RegisterWoundCommands(ctx, fakeWounds);
        }

        private static void ForwardHealth(FakeContext ctx, FakeHealth health)
        {
            Action<DamageInfo, DamageResult> damaged = (d, r) =>
            {
                bool overTime = d.Has(DamageFlags.OverTime);
                if (!overTime)
                    ctx.Events.Publish(new DamageDealt { TargetId = health.DamageableId, Damage = d, Result = r });
                if (!overTime || r.Applied >= 1f)
                {
                    ctx.Events.Publish(new PlayerDamaged
                    {
                        Damage = d, Applied = r.Applied, HealthAfter = r.Remaining, MaxHealth = health.MaxHealth,
                    });
                }
            };
            Action<DamageInfo> died = d => ctx.Events.Publish(new PlayerDied
            {
                Cause = d.Type, Region = d.Region, SourceId = d.SourceId, WeaponId = d.WeaponId, Position = d.Point,
            });
            health.Damaged += damaged;
            health.Died += died;
            ctx.Track(new Unhook(() =>
            {
                health.Damaged -= damaged;
                health.Died -= died;
            }));
        }

        private static void ForwardWounds(FakeContext ctx, FakeWoundService wounds)
        {
            Action<WoundState> opened = w => ctx.Events.Publish(new WoundOpened { Wound = w });
            Action<TreatmentRequest, TreatmentOutcome> treated = (r, o) => ctx.Events.Publish(new WoundTreated
            {
                WoundId = r.WoundId, Kind = r.Kind, Outcome = o, ItemId = r.ItemId,
            });
            Action<WoundState> infected = w => ctx.Events.Publish(new WoundInfected { WoundId = w.Id, Type = w.Type, Region = w.Region });
            Action<WoundState, bool> closed = (w, healed) => ctx.Events.Publish(new WoundClosed
            {
                WoundId = w.Id, Type = w.Type, Region = w.Region, Healed = healed,
            });
            wounds.Opened += opened;
            wounds.Treated += treated;
            wounds.Infected += infected;
            wounds.Closed += closed;
            ctx.Track(new Unhook(() =>
            {
                wounds.Opened -= opened;
                wounds.Treated -= treated;
                wounds.Infected -= infected;
                wounds.Closed -= closed;
            }));
        }

        private static void RegisterHealthCommands(FakeContext ctx, FakeHealth health)
        {
            ctx.Command("health", "health  (show player health)", _ => Describe(health));

            ctx.Command("damage", "damage <amount> [type, e.g. ballistic] [region, e.g. leftleg]", args =>
            {
                float amount = DebugCommandRegistry.ParseFloat(args, 0, "amount");
                var type = DamageType.Generic;
                if (args.Length > 1 && !TryParseEnum(args[1], out type))
                    throw new DebugCommandException("unknown damage type '" + args[1] + "'");
                var region = BodyRegion.None;
                if (args.Length > 2 && !BodyRegions.TryParse(args[2], out region))
                    throw new DebugCommandException("unknown body region '" + args[2] + "'");
                var info = region == BodyRegion.None
                    ? DamageInfo.Unlocated(amount, type, "debug")
                    : DamageInfo.Hit(amount, type, region, Vector3.zero, Vector3.forward, "debug", string.Empty, WeaponClass.None);
                var r = health.TakeDamage(info);
                return r.Ignored ? "ignored. " + Describe(health) : $"took {F(r.Applied)}. " + Describe(health)
                    + (r.WoundId != WoundState.NoWound ? $" wound {r.WoundId}" : string.Empty);
            });

            ctx.Command("heal", "heal <amount>", args =>
            {
                float healed = health.Heal(DebugCommandRegistry.ParseFloat(args, 0, "amount"), "debug");
                return $"healed {F(healed)}. " + Describe(health);
            });

            ctx.Command("kill", "kill  (kill the player)", _ =>
            {
                health.Kill(DamageType.Generic, "debug");
                return Describe(health);
            });

            ctx.Command("revive", "revive [health]", args =>
            {
                float to = args.Length > 0 ? DebugCommandRegistry.ParseFloat(args, 0, "health") : health.MaxHealth;
                health.Revive(to);
                return Describe(health);
            });

            ctx.Command("god", "god [on|off]  (toggle invulnerability)", args =>
            {
                health.Invulnerable = args.Length > 0
                    ? string.Equals(args[0], "on", StringComparison.OrdinalIgnoreCase)
                    : !health.Invulnerable;
                return "god " + (health.Invulnerable ? "on" : "off");
            });
        }

        private static void RegisterWoundCommands(FakeContext ctx, FakeWoundService wounds)
        {
            ctx.Command("wound", "wound <type, e.g. gunshot> <region, e.g. leftarm> [severity01]", args =>
            {
                string typeName = DebugCommandRegistry.Require(args, 0, "wound type");
                if (!TryParseEnum(typeName, out WoundType type) || type == WoundType.None)
                    throw new DebugCommandException("unknown wound type '" + typeName + "'");
                string regionName = DebugCommandRegistry.Require(args, 1, "body region");
                if (!BodyRegions.TryParse(regionName, out var region) || region == BodyRegion.None)
                    throw new DebugCommandException("unknown body region '" + regionName + "'");
                float severity = args.Length > 2 ? DebugCommandRegistry.ParseFloat(args, 2, "severity") : 0.5f;
                int id = wounds.Open(type, region, severity, "debug", type == WoundType.Gunshot);
                return $"wound {id}: {type} on {region}";
            });

            ctx.Command("wounds", "wounds  (list open wounds)", _ =>
            {
                var list = wounds.Wounds;
                var sb = new StringBuilder().Append(list.Count).Append(" wounds, bleeding ")
                    .Append(F(wounds.TotalBleedingPerHour)).Append(" HP/h");
                foreach (var w in list)
                {
                    sb.Append('\n').Append(w.Id).Append(' ').Append(w.Type).Append(' ').Append(w.Region)
                      .Append(" sev ").Append(F(w.Severity01)).Append(" bleed ").Append(F(w.BleedingPerHour))
                      .Append(" inf ").Append(F(w.Infection01)).Append(" heal ").Append(F(w.Healing01))
                      .Append(" [").Append(w.Flags).Append(']');
                }
                return sb.ToString();
            });

            ctx.Command("treat", "treat <woundId> <kind, e.g. bandage>", args =>
            {
                int id = DebugCommandRegistry.ParseInt(args, 0, "wound id");
                string kindName = DebugCommandRegistry.Require(args, 1, "treatment");
                if (!TryParseEnum(kindName, out TreatmentKind kind) || kind == TreatmentKind.None)
                    throw new DebugCommandException("unknown treatment '" + kindName + "'");
                return kind + ": " + wounds.Treat(new TreatmentRequest(id, kind, string.Empty, "debug"));
            });

            ctx.Command("wounds.advance", "wounds.advance <gameHours>  (bleed and heal the fake wounds)", args =>
            {
                float hours = DebugCommandRegistry.ParseFloat(args, 0, "game hours");
                wounds.Advance(hours);
                return $"advanced {F(hours)} h, {wounds.Wounds.Count} wounds left";
            });
        }

        /// <summary>Case-insensitive enum name parse that rejects numbers outside the enum.</summary>
        public static bool TryParseEnum<T>(string text, out T value) where T : struct
        {
            value = default;
            if (string.IsNullOrEmpty(text)) return false;
            return Enum.TryParse(text.Trim(), true, out value) && Enum.IsDefined(typeof(T), value);
        }

        private static string Describe(IHealth h)
        {
            return $"health {F(h.Health)}/{F(h.MaxHealth)}" + (h.IsDead ? " (dead)" : string.Empty);
        }

        private static string F(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);

        private sealed class Unhook : IDisposable
        {
            private Action _undo;
            public Unhook(Action undo) { _undo = undo; }
            public void Dispose() { _undo?.Invoke(); _undo = null; }
        }
    }
}
