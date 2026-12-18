using System;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Ucob.UcobConstants;

namespace AnoMech.Scenarios.Ucob;

public static class UcobActions
{

    public static readonly EnemyAction AutoAttack = new(ActionId.AutoAttack)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 1.03f },
    };

    // -- Exaflare --

    public static readonly EnemyAction Exaflare = new(ActionId.Exaflare)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Unknown3D()],
    };

    public static readonly EnemyAction ExaflareFirst = new(ActionId.ExaflareFirst)
    {
        Cast = new() { AnimationLock = 1.6f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.52f },
    };

    public static readonly EnemyAction ExaflareRest = new(ActionId.ExaflareRest)
    {
        Cast = new() { AnimationLock = 1.5f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.22f },
    };

    // -- Heavensfall Trio --

    // Cast bars as retail sends them, a little shorter than the sheet's.
    private static EnemyAction Dive(uint actionId, string explanation) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f, CastSecondsOverride = 3.7f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.28f },
        DeathExplanation = explanation,
    };

    public static readonly EnemyAction MegaflareDive = Dive(ActionId.MegaflareDive, "in Bahamut Prime's Megaflare Dive");
    public static readonly EnemyAction TwistingDive = Dive(ActionId.TwistingDive, "in Twintania's Twisting Dive");

    // Whoever walks into a twister dies; everyone near it is thrown.
    public static readonly EnemyAction Twister = new(ActionId.Twister)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Area = new() { CastTypeOverride = Core.Native.Interfaces.CastType.Circle },
        Effects = [On(OnlyCastTarget, Instakill()), On(ExceptCastTarget, Damage(), Knockback(KnockbackId.Twister))],
        Timing = new() { ImpactDelay = 0.49f },
        DeathExplanation = "walked into a twister",
    };

    public static readonly EnemyAction MegaflareTower = new(ActionId.MegaflareTower)
    {
        Cast = new() { AnimationLock = 1.1f, CastSecondsOverride = 7.7f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.25f },
    };

    public static readonly EnemyAction MegaflareStrike = new(ActionId.MegaflareStrike)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "a Megaflare tower went unsoaked",
    };

    public static readonly EnemyAction MegaflarePuddle = new(ActionId.MegaflarePuddle)
    {
        Cast = new() { AnimationLock = 1.1f, CastSecondsOverride = 2.7f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.34f },
        DeathExplanation = "in a Megaflare puddle",
    };

    // 11y out from the middle.
    public static readonly EnemyAction Heavensfall = new(ActionId.Heavensfall)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(), Push(11f, 22f)],
        Timing = new() { ImpactDelay = 0.1f },
    };

    // A 22.5° slice from the middle, two at once on opposite sides.
    public static readonly EnemyAction ThermionicBurst = new(ActionId.ThermionicBurst)
    {
        Cast = new() { AnimationLock = 1.1f, CastSecondsOverride = 2.7f },
        Area = new() { Size = MathF.PI / 16f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.3f },
        DeathExplanation = "in a Thermionic Burst slice",
    };

    public static readonly EnemyAction Hypernova = new(ActionId.Hypernova)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.3f },
    };

    // Everyone shares it.
    public static readonly EnemyAction Fireball = new(ActionId.Fireball)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(split: Stack(8))],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "Fireball shared by fewer than eight",
    };
}
