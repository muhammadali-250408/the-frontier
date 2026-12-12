namespace Frontier.Contracts
{
    /// <summary>
    /// Anything that can be hurt or destroyed: the player, animals, NPCs, a horse, a wagon wheel, a powder keg.
    /// Weapons, hazards and Survival call it; they never change health directly.
    /// <para>Main thread only. Calls are synchronous: the result says what happened. Implementations publish
    /// <see cref="DamageDealt"/> (and <see cref="PlayerDamaged"/> / <see cref="PlayerDied"/> for the player).</para>
    /// <para>Find it on a hit collider with <c>collider.GetComponentInParent&lt;IDamageable&gt;()</c>. A hitbox maps
    /// its collider to a <see cref="BodyRegion"/> and fills <see cref="DamageInfo.Region"/> before calling.</para>
    /// <para>Fake: <c>Frontier.Fakes.FakeHealth</c> records every hit and subtracts the raw amount.</para>
    /// </summary>
    public interface IDamageable
    {
        /// <summary>Stable id used as <see cref="DamageDealt.TargetId"/> ("player", an animal agent id).</summary>
        string DamageableId { get; }

        bool IsDead { get; }

        /// <summary>Applies one hit. Hits on a dead target are ignored and return <see cref="DamageResult.Ignored"/>.</summary>
        DamageResult TakeDamage(in DamageInfo damage);
    }

    /// <summary>
    /// Health of a living thing. Health points from 0 to <see cref="MaxHealth"/>; dead at 0.
    /// Wounds, bleeding and infection live in <see cref="IWoundService"/>, which deals its damage through
    /// <see cref="IDamageable.TakeDamage"/> with <see cref="DamageType.Bleeding"/> or <see cref="DamageType.Disease"/>.
    /// <para>Owned by the health module. Main thread only. The player's instance is registered in the service
    /// registry as <c>IHealth</c>; animals and NPCs expose their own on their components.</para>
    /// <para>Fake: <c>Frontier.Fakes.FakeHealth</c>.</para>
    /// </summary>
    public interface IHealth : IDamageable
    {
        /// <summary>Current health points, 0 to <see cref="MaxHealth"/>.</summary>
        float Health { get; }

        /// <summary>Maximum health points. Can drop for a while (long illness, starvation), never below 1.</summary>
        float MaxHealth { get; }

        /// <summary><see cref="Health"/> / <see cref="MaxHealth"/>, for the HUD and for animal behaviour.</summary>
        float Health01 { get; }

        /// <summary>Restores health (rest, food benefit, medicine). Ignored when dead. Returns the amount restored.</summary>
        float Heal(float amount, string sourceId);

        /// <summary>Kills outright (drowning, debug command, scripted). Does nothing if already dead.</summary>
        void Kill(DamageType cause, string sourceId);

        /// <summary>Brings a dead target back with <paramref name="health"/> points (load game, debug). Clears nothing else.</summary>
        void Revive(float health);
    }
}
