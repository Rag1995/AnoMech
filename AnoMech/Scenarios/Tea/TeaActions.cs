using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea;

public static class TeaActions
{
    private static readonly VulnSpec MagicallyVulnerable = VulnerableTo(StatusId.MagicVulnerabilityUp).VulnerableTo(StatusId.VulnerabilityUp);
    private static readonly VulnSpec PhysicallyVulnerable = VulnerableTo(StatusId.PhysicalVulnerabilityUp).VulnerableTo(StatusId.VulnerabilityUp);

    // -- Limit Cut --
    public static readonly EnemyAction HawkBlaster = new(ActionId.HawkBlaster)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.63f },
    };

    public static readonly EnemyAction AlphaSword = new(ActionId.AlphaSword)
    {
        Cast = new() { AnimationLock = 1.5f },
        Area = new() { Size = MathF.PI / 4f },
        Effects =
        [
            Damage(PhysicallyVulnerable), 
            ApplyStatus(StatusId.MagicVulnerabilityUp, 10f, amplitude: 88),
            ApplyStatus(StatusId.PhysicalVulnerabilityUp, 17f, amplitude: 88),
            Knockback(KnockbackId.AlphaSword, ignoresKbi: false),
        ],
        Timing = new() { ImpactDelay = 0.31f },
    };

    public static readonly EnemyAction SuperBlasstyCharge = new(ActionId.SuperBlasstyCharge)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects =
        [
            Damage(PhysicallyVulnerable),
            ApplyStatus(StatusId.MagicVulnerabilityUp, 10f, amplitude: 88),
            ApplyStatus(StatusId.PhysicalVulnerabilityUp, 17f, amplitude: 88),
            On(NotFacingCaster, Knockback(KnockbackId.SuperBlasstyCharge, ignoresKbi: false)),
        ],
        Timing = new() { ImpactDelay = 0.53f },
    };

    public static readonly EnemyAction JKick = new(ActionId.JKick)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 1.16f },
    };

    public static readonly EnemyAction EyeOfTheChakram = new(ActionId.EyeOfTheChakram)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 1.15f },
    };

    // A player standing in both stacks: retail kills everyone in both stacks. Simplified here to kill
    // only that player.
    public static readonly EnemyAction Enumeration = new(ActionId.Enumeration)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { AdjustTargets = Targets.Enumeration(3) },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.62f },
        DeathExplanation = "an Enumeration takes exactly 3, and nobody in both",
    };

    public static readonly EnemyAction SuperJumpHit = new(ActionId.SuperJumpHit)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [On(OnlyCastTarget, Damage()), On(ExceptCastTarget, Damage(Lethal))],
        Timing = new() { ImpactDelay = 0.98f },
    };

    // UNVERIFIED: 90 degrees wide.
    public static readonly EnemyAction ApocalypticRayHit = new(ActionId.ApocalypticRayHit)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 4f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.18f },
    };

    // -- Boss-body casts --
    public static readonly EnemyAction WormholeFormation = BodyCast(ActionId.WormholeFormation, 3.1f);
    public static readonly EnemyAction LinkUp = BodyCast(ActionId.LinkUp, 2.1f);
    public static readonly EnemyAction VoidOfRepentance = BodyCast(ActionId.VoidOfRepentance, 2.1f);
    public static readonly EnemyAction SuperJump = BodyCast(ActionId.SuperJump, 0.2f);
    public static readonly EnemyAction ApocalypticRay = BodyCast(ActionId.ApocalypticRay, 7.1f);
    public static readonly EnemyAction MissileCommand = BodyCast(ActionId.MissileCommand, 3.1f);

    private static EnemyAction BodyCast(uint actionId, float animationLock) => new(actionId)
    {
        Cast = new() { AnimationLock = animationLock },
        Effects = [Unknown3D()],
    };

    public static readonly EnemyAction LimitCutP3 = new(ActionId.LimitCutP3)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 0.97f },
        Effects = [SetCasterAnimationState(1, 1)],
    };

    public static readonly EnemyAction SacramentWormhole = new(ActionId.SacramentWormhole)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
    };

    // It knocks back; UNVERIFIED that it does so only when the target isn't facing Cruise Chaser.
    public static readonly EnemyAction SuperBlasstyChargeP3 = SuperBlasstyCharge with
    {
        ActionId = ActionId.SuperBlasstyChargeP3,
        Cast = new() { AnimationLock = 1.7f },
    };

    public static readonly EnemyAction Confession = new(ActionId.Confession)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "a wormhole nobody soaked",
    };

    public static readonly EnemyAction Repentance1 = Repentance(ActionId.Repentance1);
    public static readonly EnemyAction Repentance2 = Repentance(ActionId.Repentance2);
    public static readonly EnemyAction Repentance3 = Repentance(ActionId.Repentance3);

    private static EnemyAction Repentance(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects =
        [
            Damage(MagicallyVulnerable),
            ApplyStatus(StatusId.MagicVulnerabilityUp, 10f, amplitude: 88),
            ApplyStatus(StatusId.VulnerabilityUp, 3f, amplitude: 88),
        ],
        Timing = new() { ImpactDelay = 0.15f },
    };
    
    public static readonly EnemyAction IncineratingHeat = new(ActionId.IncineratingHeat)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [Damage(split: Distribution.Stack(8))],
        Timing = new() { ImpactDelay = 1.10f },
    };

    // -- P4 Fate Calibration α --
    // UNVERIFIED: the impact delays.
    public static readonly EnemyAction SacramentAlpha = new(ActionId.SacramentAlpha)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "a Sacrament from an Alexander that wasn't the safe one",
    };

    // 30y around the holder; anyone else in it dies.
    public static readonly EnemyAction PlaintOfObloquy = new(ActionId.PlaintOfObloquy)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [On(OnlyCastTarget, Damage()), On(ExceptCastTarget, Damage(Lethal))],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "inside the Defamation's 30y",
    };

    public static readonly EnemyAction PlaintOfSeverity = new(ActionId.PlaintOfSeverity)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(), ApplyStatus(StatusId.MagicVulnerabilityUp, 3f, amplitude: 88)],
        Timing = new() { ImpactDelay = 0.3f },
    };

    // UNVERIFIED: an Aggravated Assault in it dies to the vulnerability Plaint of Severity left.
    public static readonly EnemyAction PlaintOfSolidarity = new(ActionId.PlaintOfSolidarity)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(MagicallyVulnerable, split: Distribution.Stack(3))],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "the Shared Sentence takes three and no Aggravated Assault",
    };

    public static readonly EnemyAction OrdainedMotionFail = new(ActionId.OrdainedMotionFail)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.3f },
        DeathExplanation = "standing still through Ordained Motion",
    };

    public static readonly EnemyAction OrdainedStillnessFail = new(ActionId.OrdainedStillnessFail)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.3f },
        DeathExplanation = "moving or acting through Ordained Stillness",
    };

    // -- P4 Fate Calibration β --
    // UNVERIFIED: the impact delays.
    public static readonly EnemyAction JJump = new(ActionId.JJump)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [On(OnlyCastTarget, Damage()), On(ExceptCastTarget, Damage(Lethal))],
        Timing = new() { ImpactDelay = 0.98f },
        DeathExplanation = "10y around a J Jump's farthest player",
    };

    public static readonly EnemyAction RadiantSacrament = new(ActionId.RadiantSacrament)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Area = new() { Size = 8f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "outside 8y of the Alexander that cast Radiant Sacrament",
    };

    public static readonly EnemyAction IndividualReprobation = new(ActionId.IndividualReprobation)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [On(OnlyCastTarget, Damage()), On(ExceptCastTarget, Damage(Lethal))],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "inside someone else's Individual Reprobation",
    };

    public static readonly EnemyAction CollectiveReprobation = new(ActionId.CollectiveReprobation)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(split: Distribution.Stack(4))],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "a Collective Reprobation takes four",
    };

    public static readonly EnemyAction DivineRetribution = new(ActionId.DivineRetribution)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.3f },
        DeathExplanation = "a forced march too far from the dark beacon, or onto the light one",
    };

    public static readonly EnemyAction DivineRetributionTether = new(ActionId.DivineRetributionTether)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.3f },
        DeathExplanation = "a House Arrest more than 5y apart, or a Restraining Order less than 30y",
    };

    // -- P4 Almighty Judgment --
    // UNVERIFIED: the impact delays.
    public static readonly EnemyAction AlmightyJudgmentStrike = new(ActionId.AlmightyJudgmentStrike)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "an Almighty Judgment circle, struck where it showed",
    };

    // UNVERIFIED: that anything short of the whole party dies to it.
    public static readonly EnemyAction IrresistibleGrace = new(ActionId.IrresistibleGrace)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(split: Distribution.Stack(8))],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "Irresistible Grace takes the whole party",
    };

    // -- P3 Temporal Stasis --
    // UNVERIFIED: both cones 90 degrees wide, and the impact delays.
    public static readonly EnemyAction AlphaSwordP3 = new(ActionId.AlphaSwordP3)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 4f },
        Effects =
        [
            On(HavingStatus(StatusId.AggravatedAssault), Damage(Lethal)),
            On(NotHavingStatus(StatusId.AggravatedAssault),
                Damage(PhysicallyVulnerable),
                ApplyStatus(StatusId.MagicVulnerabilityUp, 10f, amplitude: 88),
                ApplyStatus(StatusId.PhysicalVulnerabilityUp, 17f, amplitude: 88)),
        ],
        Timing = new() { ImpactDelay = 0.31f },
        DeathExplanation = "an Alpha Sword on Aggravated Assault, or on top of another hit",
    };

    public static readonly EnemyAction FlarethrowerP3 = new(ActionId.FlarethrowerP3)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 4f },
        Effects =
        [
            On(HavingStatus(StatusId.AggravatedAssault), Damage(Lethal)),
            On(NotHavingStatus(StatusId.AggravatedAssault),
                Damage(MagicallyVulnerable),
                ApplyStatus(StatusId.MagicVulnerabilityUp, 10f, amplitude: 88),
                ApplyStatus(StatusId.PhysicalVulnerabilityUp, 17f, amplitude: 88)),
        ],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "a Flarethrower on Aggravated Assault, or on top of another hit",
    };

    // -- P3 Inception Formation --
    // UNVERIFIED: the impact delays.
    public static readonly EnemyAction JudgmentCrystalDrop = new(ActionId.JudgmentCrystalDrop)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [On(OnlyCastTarget, Damage()), On(ExceptCastTarget, Damage(Lethal))],
        Timing = new() { ImpactDelay = 0.5f },
        DeathExplanation = "inside someone else's Judgment Crystal",
    };

    // Two orbs' blasts on one player kill.
    public static readonly EnemyAction Aetheroplasm = new(ActionId.Aetheroplasm)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(MagicallyVulnerable), ApplyStatus(StatusId.MagicVulnerabilityUp, 2f, amplitude: 88)],
        Timing = new() { ImpactDelay = 0.4f },
        DeathExplanation = "caught in two Aetheroplasms",
    };

    // UNVERIFIED: lethal within 10y of the crystal, falling off past it.
    public static readonly EnemyAction Tetrashatter = new(ActionId.Tetrashatter)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(split: Distribution.Falloff(10f))],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "too close to a shattering Judgment Crystal",
    };

    public static readonly EnemyAction SacramentInception = new(ActionId.SacramentInception)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f },
        DeathExplanation = "in Alexander Prime's Sacrament",
    };
}
