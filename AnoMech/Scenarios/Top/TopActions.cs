using System;
using System.Linq;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Targets;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Scenarios.Top;

public static class TopActions
{
    private static readonly VulnSpec MagicVulns = VulnSpec.None
        .VulnerableTo(StatusId.MagicVulnerabilityUp)
        .VulnerableTo(StatusId.VulnerabilityUp)
        .VulnerableTo(StatusId.MagicVulnerabilityUpMini, minStacks: 2);


    private static readonly RuinSpec ComeRuin = new((2, StatusId.TwiceComeRuin), (3, StatusId.TriceComeRuin));

    private static IEnemyActionEffect ApplyMagicVuln(float duration) => ApplyStatus(StatusId.MagicVulnerabilityUp, duration, amplitude: 1500);

    // -- Sword/shield/leg/staff body forms --
    public static readonly EnemyAction EfficientBladework = new(ActionId.EfficientBladework)
    {
        Cast = new() { OmenDelay = Duration.OmegaAttackOmenDelay, AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 0.9f },
        Effects = [Damage(Lethal)],
    };

    public static readonly EnemyAction BeyondStrength = new(ActionId.BeyondStrength)
    {
        Cast = new() { OmenDelay = Duration.OmegaAttackOmenDelay, AnimationLock = 3.1f },
        Area = new() { Size = Geometry.BeyondStrengthSafeRadius },
        Effects = [Damage(Lethal)],
    };

    public static readonly EnemyAction OptimizedBlizzardIII = new(ActionId.OptimizedBlizzardIII)
    {
        Cast = new() { OmenDelay = Duration.OmegaAttackOmenDelay, AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 1.14f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    // Visual only: the two helpers' SuperliminalSteelL/R deal the damage.
    public static readonly EnemyAction SuperliminalSteel = new(ActionId.SuperliminalSteel)
    {
        Cast = new() { AnimationLock = 3.1f },
    };

    public static readonly EnemyAction SuperliminalSteelL = SuperliminalSteelSide(ActionId.SuperliminalSteelOmenL);
    public static readonly EnemyAction SuperliminalSteelR = SuperliminalSteelSide(ActionId.SuperliminalSteelOmenR);

    private static EnemyAction SuperliminalSteelSide(uint actionId) => new(actionId)
    {
        Cast = new() { OmenDelay = Duration.OmegaAttackOmenDelay, AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.48f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction BeyondDefense = new(ActionId.BeyondDefenseAOE)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 0.76f },
        Effects =
        [
            On(ExceptCastTarget, Damage(Lethal)),
            On(OnlyCastTarget, Damage()),
            On(OnlyCastTarget, ApplyRuin(ComeRuin, 2, 6.96f)),
        ],
    };

    public static readonly EnemyAction PilePitch = new(ActionId.PilePitch)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 0.8f },
        Effects = [Damage(MagicVulns, split: Stack(3)), ApplyRuin(ComeRuin, 2, 6.96f)],
    };

    // -- Omega-M / Omega-F form swaps --
    public static readonly EnemyAction SubjectSimulationF = FormSwap(ActionId.SubjectSimulationF, 2.1f, 1.07f, 0x06, (StatusId.Superfluid, Transformation.Superfluid));
    public static readonly EnemyAction SubjectSimulationM = FormSwap(ActionId.SubjectSimulationM, 2.1f, 1.63f, 0x05, (StatusId.Superfluid, Transformation.Superfluid));
    public static readonly EnemyAction SubjectSimulationFDynamis = FormSwap(ActionId.SubjectSimulationFDynamis, 2.1f, 1.09f, 0x06, (StatusId.Superfluid, Transformation.Superfluid));
    public static readonly EnemyAction SubjectSimulationFWarpDown = FormSwap(ActionId.SubjectSimulationFWarpDown, 4.1f, 0.54f, 0x0B);
    public static readonly EnemyAction Unknown7b17 = FormSwap(ActionId.Unknown7b17, 4.1f, 0.65f, 0x0B);
    public static readonly EnemyAction Unknown7b1d = FormSwap(ActionId.Unknown7b1d, 4.1f, 3.30f, 0x06, (StatusId.OmegaM_D7E, Transformation.OmegaM));
    public static readonly EnemyAction SubjectSimulationFWarpUp = FormSwap(ActionId.SubjectSimulationFWarpUp, 4.1f, 3.65f, 0x05, (StatusId.OmegaF, Transformation.OmegaF));
    public static readonly EnemyAction Unknown7f30 = FormSwap(ActionId.Unknown7f30, 4.1f, 3.69f, 0x05, (StatusId.OmegaF, Transformation.OmegaFDynamis));
    public static readonly EnemyAction Unknown7b1f = FormSwap(ActionId.Unknown7b1f, 2.1f, 0.79f, 0x0B);
    public static readonly EnemyAction Unknown7b20 = FormSwap(ActionId.Unknown7b20, 2.1f, 0.61f, 0x0B);

    private static EnemyAction FormSwap(uint actionId, float animationLock, float impactDelay, byte modelState, (ushort Status, ushort Transformation)? form = null) => new(actionId)
    {
        Cast = new() { AnimationLock = animationLock },
        Timing = new() { ImpactDelay = impactDelay },
        Effects = form is { } f
            ? [ApplyStatus(f.Status, 0f, statusParam: f.Transformation), SetCasterModelState(modelState)]
            : [SetCasterModelState(modelState)],
    };

    public static readonly EnemyAction Discharger = new(ActionId.Discharger)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 0.77f },
        Effects = [Knockback(KnockbackId.Discharger, knockbackDelay: 0.73f)],
    };

    public static readonly EnemyAction OptimizedFireIII = new(ActionId.OptimizedFireIII)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.62f },
        Effects = [Damage(MagicVulns), ApplyMagicVuln(1.96f)],
    };

    // -- Wave Cannon / Oversampled / Diffuse --
    public static readonly EnemyAction OversampledWaveCannon = new(ActionId.OversampledWaveCannonAoe)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.64f },
        Effects =
        [
            Damage(MagicVulns),
            ApplyMagicVuln(4.96f),
            ApplyRuin(ComeRuin, 2, 6.96f),
        ],
    };

    public static readonly EnemyAction WaveCannon = new(ActionId.WaveCannonAoe)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.66f },
        Effects = [Damage(MagicVulns), ApplyMagicVuln(1.96f)],
    };

    public static readonly EnemyAction DiffuseWaveCannon = new(ActionId.OmegaDiffuseWaveCannonAOE)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = MathF.PI / 3f },
        Timing = new() { ImpactDelay = 0.48f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    // -- Omega-specific --
    public static readonly EnemyAction RunMiOmegaVersion = new(ActionId.RunMiOmegaVersion)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 1.16f },
        Effects = [Damage(MagicVulns)],
    };

    public static readonly EnemyAction Blaster = new(ActionId.BlasterAoe)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.64f },
        Effects =
        [
            Damage(MagicVulns),
            // amplitude UNVERIFIED: retail's byte read as signed.
            ApplyStatus(StatusId.HPPenalty, 3f, atImpact: true, amplitude: -99),
            ApplyRuin(ComeRuin, 2, 10.96f),
            ApplyMagicVuln(4.96f),
        ],
    };

    // -- Towers --
    public static readonly EnemyAction StorageViolationSolo = StorageViolation(ActionId.StorageViolationSolo, 0.63f);
    public static readonly EnemyAction StorageViolationPair = StorageViolation(ActionId.StorageViolationPair, 0.66f);

    private static EnemyAction StorageViolation(uint actionId, float impactDelay) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = impactDelay },
        Effects =
        [
            Damage(MagicVulns),
            ApplyRuin(ComeRuin, 2, 10.96f),
            RemoveStatus(StatusId.Looper, inActionEffect: false),
        ],
    };

    public static readonly EnemyAction StorageViolationObliteration = new(ActionId.StorageViolationObliteration)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.67f },
        Effects = [Damage(MagicVulns, Lethal)],
        DeathExplanation = "tower unfilled",
    };

    // -- Hyper Pulse --
    public static readonly EnemyAction HyperPulseSigma = new(ActionId.HyperPulseSigma)
    {
        Cast = new() { AnimationLock = 2.1f },
        Timing = new() { ImpactDelay = 0.48f },
        Effects = [Damage(MagicVulns), ApplyMagicVuln(4.96f)],
    };

    public static readonly EnemyAction HyperPulseCharging = new(ActionId.HyperPulseDeltaCharging)
    {
        Timing = new() { ImpactDelay = 0.79f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction HyperPulseShoot = new(ActionId.HyperPulseDeltaShoot)
    {
        Timing = new() { ImpactDelay = 0.49f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    // -- Delta-specific --
    public static readonly EnemyAction RunMiDeltaVersion = new(ActionId.RunMiDeltaVersion)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 1.15f },
        Effects = [Damage(MagicVulns)],
    };

    public static readonly EnemyAction DeltaExplosion = new(ActionId.DeltaExplosion)
    {
        Cast = new() { AnimationLock = 2.1f },
        Timing = new() { ImpactDelay = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction DeltaUnmitigatedExplosion = new(ActionId.DeltaUnmitigatedExplosion)
    {
        Timing = new() { ImpactDelay = 1.1f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction SwivelCannonLeft = SwivelCannon(ActionId.SwivelCannonL, MathF.PI / 2);
    public static readonly EnemyAction SwivelCannonRight = SwivelCannon(ActionId.SwivelCannonR, -MathF.PI / 2);

    private static EnemyAction SwivelCannon(uint actionId, float rotation) => new(actionId)
    {
        Cast = new() { OmenDelay = 8.0f, Rotation = rotation, AnimationLock = 3.1f },
        Area = new() { Size = Geometry.SwivelCannonHalfAngle },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction HwTetherBreak = new(ActionId.HwTetherBreak)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.63f },
        Effects =
        [
            Damage(MagicVulns),
            // amplitude UNVERIFIED: 244 or 500, both send the same byte.
            ApplyStatus(StatusId.MagicVulnerabilityUpMini, Duration.HwTetherBreakStack, amplitude: 244),
            ApplyRuin(ComeRuin, 3, Duration.HwTetherBreakStack),
        ],
    };

    public static readonly EnemyAction HwTetherFail = new(ActionId.HwTetherFail)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.63f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    // -- Sigma-specific --
    public static readonly EnemyAction RunMiSigmaVersion = new(ActionId.RunMiSigmaVersion)
    {
        Cast = new() { AnimationLock = 3.1f },
        Timing = new() { ImpactDelay = 1.03f },
        Effects = [Damage(MagicVulns)],
    };

    public static readonly EnemyAction RearLasersCharging = new(ActionId.RearLasersCharging)
    {
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction RearLasersShoot = new(ActionId.RearLasersShoot)
    {
        Effects = [Damage(MagicVulns, Lethal)],
    };

    // -- Hello World --
    public static readonly EnemyAction HelloWorldFail = new(ActionId.HelloWorldFail)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.63f },
        Effects = [Damage(MagicVulns, Lethal)],
        DeathExplanation = "Failed Hello World mechanic",
    };

    public static readonly EnemyAction HelloNearWorld = HelloWorldSoak(ActionId.HelloNearWorld, 0.63f);
    public static readonly EnemyAction HelloNearWorldJump = HelloWorldSoak(ActionId.HelloNearWorldJump, 0.61f);
    public static readonly EnemyAction HelloDistantWorld = HelloWorldSoak(ActionId.HelloDistantWorld, 0.63f);
    public static readonly EnemyAction HelloDistantWorldJump = HelloWorldSoak(ActionId.HelloDistantWorldJump, 0.61f);

    private static EnemyAction HelloWorldSoak(uint actionId, float impactDelay) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = impactDelay },
        Effects =
        [
            Damage(MagicVulns, split: Exactly(1)),
            ApplyStatus(StatusId.QuickeningDynamis, 0f),
            ApplyMagicVuln(4.96f),
        ],
    };

    // -- Optical Unit --
    public static readonly EnemyAction OpticalLaser = new(ActionId.OpticalLaser)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.48f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    // -- P3 opener --
    public static readonly EnemyAction WaveRepeater = new(ActionId.WaveRepeater)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        DeathExplanation = "caught by Wave Repeater; follow behind the rings",
    };

    public static readonly EnemyAction[] WaveRepeaterRings =
    [
        .. ActionId.WaveRepeaterRings.Select((id, i) => new EnemyAction(id)
        {
            Cast = new() { AnimationLock = 1.1f },
            Area = new() { Size = 6f * (i + 1) },
            Effects = [Damage(Lethal)],
            DeathExplanation = "caught by a Wave Repeater ring; follow behind the rings",
        }),
    ];

    public static readonly EnemyAction ColossalBlow = new(ActionId.ColossalBlow)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        DeathExplanation = "under an arm unit's Colossal Blow",
    };

    public static readonly EnemyAction SniperCannon = new(ActionId.SniperCannon)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Timing = new() { ImpactDelay = 0.63f },
        Effects = [Damage(MagicVulns), ApplyMagicVuln(1.96f)],
        DeathExplanation = "Sniper Cannon spreads overlapped",
    };

    // A two-player stack.
    public static readonly EnemyAction HighPoweredSniperCannon = new(ActionId.HighPoweredSniperCannon)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Timing = new() { ImpactDelay = 0.63f },
        Effects = [Damage(MagicVulns, split: Stack(2)), ApplyMagicVuln(1.96f)],
        DeathExplanation = "High-powered Sniper Cannon taken alone or overlapped",
    };

    // -- P3 Hello, World: what is shown; TopP3HelloWorldMechanics judges it --
    public static readonly EnemyAction HelloWorldP3 = Shown(ActionId.HelloWorldP3);
    public static readonly EnemyAction LatentDefect = Shown(ActionId.LatentDefect);
    public static readonly EnemyAction CascadingLatentDefect = Shown(ActionId.CascadingLatentDefect);
    public static readonly EnemyAction LatentPerformanceDefect = Shown(ActionId.LatentPerformanceDefect);
    public static readonly EnemyAction CriticalUnderflowBug = Shown(ActionId.CriticalUnderflowBug);
    public static readonly EnemyAction CriticalPerformanceBug = Shown(ActionId.CriticalPerformanceBug);
    public static readonly EnemyAction CriticalSynchronizationBugHit = Shown(ActionId.CriticalSynchronizationBug);
    public static readonly EnemyAction CriticalOverflowBugHit = Shown(ActionId.CriticalOverflowBug);
    public static readonly EnemyAction CriticalError = Shown(ActionId.CriticalError);

    private static EnemyAction Shown(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
    };

    // -- P2 Party Synergy --
    public static readonly EnemyAction Spotlight = new(ActionId.Spotlight)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.6f },
        Effects = [Damage(MagicVulns, split: Stack(4)), ApplyMagicVuln(1.96f)],
    };

    // -- P3 monitors and P4 Blue Screen: what is shown; the scenarios judge the lines and rings --
    public static readonly EnemyAction P3OversampledWaveCannonRight = Shown(ActionId.P3OversampledWaveCannonRight);
    public static readonly EnemyAction P3OversampledWaveCannonLeft = Shown(ActionId.P3OversampledWaveCannonLeft);
    public static readonly EnemyAction P4StackMarker = Shown(ActionId.P4StackMarker);
    public static readonly EnemyAction P4WaveCannonSpread = Shown(ActionId.P4WaveCannonSpread);
    public static readonly EnemyAction P4WaveCannonStack = Shown(ActionId.P4WaveCannonStack);
    public static readonly EnemyAction P4WaveCannonEcho = Shown(ActionId.WaveCannon_7B80);
    public static readonly EnemyAction P4WaveCannonStart = Shown(ActionId.P4WaveCannonStart);
    public static readonly EnemyAction P4WaveCannonVisual1 = Shown(ActionId.P4WaveCannonVisual1);
    public static readonly EnemyAction P4WaveCannonVisual2 = Shown(ActionId.P4WaveCannonVisual2);
    public static readonly EnemyAction P4WaveCannonVisual3 = Shown(ActionId.P4WaveCannonVisual3);
    public static readonly EnemyAction P4WaveCannonVisual4 = Shown(ActionId.P4WaveCannonVisual4);
    public static readonly EnemyAction BlueScreen = Shown(ActionId.BlueScreen);
    public static readonly EnemyAction BlueScreenSuccess = Shown(ActionId.BlueScreenSuccess);

    // -- P6 Wave Cannon 2 --
    public static readonly EnemyAction CosmoArrow = new(ActionId.CosmoArrow)
    {
        Cast = new() { AnimationLock = 8.1f },
    };

    public static readonly EnemyAction Inhale = new(ActionId.Inhale)
    {
        Cast = new() { AnimationLock = 2.1f },
    };

    public static readonly EnemyAction CosmoArrowOmen = new(ActionId.CosmoArrowOmen)
    {
        Cast = new() { OmenDelay = 2.0f, AnimationLock = 2.1f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction CosmoArrowLine = new(ActionId.CosmoArrowDamage)
    {
        Cast = new() { AnimationLock = 2.1f },
        Timing = new() { ImpactDelay = 0.63f },
        Effects = [Damage(MagicVulns, Lethal)],
    };

    public static readonly EnemyAction AlphaOmegaWaveCannon = new(ActionId.WaveCannon_7BA9)
    {
        Cast = new() { AnimationLock = 0.2f },
    };

    public static readonly EnemyAction WaveCannonProtean = new(ActionId.WaveCannonProtean)
    {
        Cast = new() { AnimationLock = 1.1f },
        Timing = new() { ImpactDelay = 0.64f },
        Effects = [Damage(MagicVulns), ApplyMagicVuln(1.96f)],
    };

    // -- P6 Alpha Omega --
    public static readonly EnemyAction CosmoMemory = new(ActionId.CosmoMemory)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(MagicVulns)],
    };

    public static readonly EnemyAction AlphaOmegaAutoAttack = Shown(ActionId.AlphaOmegaAutoAttack);

    // The two autos: on first enmity and on whoever is furthest.
    public static readonly EnemyAction AlphaOmegaAutoAttackHit = new(ActionId.Unknown7ddf)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Timing = new() { ImpactDelay = 0.5f },
        Effects = [Damage(MagicVulns), ApplyMagicVuln(2f)],
    };

    public static readonly EnemyAction CosmoDive = new(ActionId.CosmoDive)
    {
        Cast = new() { AnimationLock = 2.1f },
    };

    // The two nearest.
    public static readonly EnemyAction CosmoDiveTankbuster = new(ActionId.CosmoDive_7BA7)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Timing = new() { ImpactDelay = 0.5f },
        Effects = [Damage(MagicVulns, TankBuster), ApplyMagicVuln(2f)],
    };

    // The furthest, for six.
    public static readonly EnemyAction CosmoDiveStack = new(ActionId.CosmoDive_7BA8)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Timing = new() { ImpactDelay = 0.5f },
        Effects = [Damage(MagicVulns, split: Stack(6))],
    };

    public static readonly EnemyAction UnlimitedWaveCannon = new(ActionId.UnlimitedWaveCannon)
    {
        Cast = new() { AnimationLock = 2.1f },
    };

    // The exaflares: an 8y circle at the edge, then one 8y on every second, across the arena.
    public static readonly EnemyAction UnlimitedExaflare = new(ActionId.WaveCannon_7BAD)
    {
        Cast = new() { AnimationLock = 1.1f, OmenDelay = 4f, FaceTarget = false },
        Timing = new() { ImpactDelay = 0.3f },
        Effects = [Damage(Lethal)],
    };

    public static readonly EnemyAction UnlimitedExaflareStep = new(ActionId.WaveCannon_7BAE)
    {
        Cast = new() { AnimationLock = 0.6f, FaceTarget = false },
        Timing = new() { ImpactDelay = 0.3f },
        Effects = [Damage(Lethal)],
    };

    // 6y under everyone, six times, 2s apart.
    public static readonly EnemyAction UnlimitedPuddle = new(ActionId.WaveCannon_7BAF)
    {
        Cast = new() { AnimationLock = 0.6f, FaceTarget = false },
        Timing = new() { ImpactDelay = 0.3f },
        Effects = [Damage(Lethal)],
    };

    public static readonly EnemyAction CosmoMeteor = new(ActionId.CosmoMeteor)
    {
        Cast = new() { AnimationLock = 2.1f },
    };

    public static readonly EnemyAction CosmoMeteorVisual = Shown(ActionId.CosmoMeteorVisual);

    public static readonly EnemyAction CosmoMeteorPuddle = new(ActionId.CosmoMeteorPuddle)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Timing = new() { ImpactDelay = 0.3f },
        Effects = [Damage(Lethal)],
    };

    public static readonly EnemyAction CosmoMeteorSpread = new(ActionId.CosmoMeteorSpread)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Timing = new() { ImpactDelay = 0.5f },
        Effects = [Damage(MagicVulns), ApplyMagicVuln(2f)],
    };

    public static readonly EnemyAction CosmoMeteorStack = new(ActionId.CosmoMeteorStack)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Timing = new() { ImpactDelay = 0.5f },
        Effects = [Damage(MagicVulns, split: Stack(5))],
    };

    // UNVERIFIED: falloff damage, not judged.
    public static readonly EnemyAction CosmoMeteorFlare = new(ActionId.CosmoMeteorFlare)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Timing = new() { ImpactDelay = 0.5f },
        Effects = [Damage(Harmless)],
    };

    public static readonly EnemyAction MagicNumber = new(ActionId.MagicNumber)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(MagicVulns)],
    };

    public static readonly EnemyAction RunMi = new(ActionId.RunMi)
    {
        Cast = new() { AnimationLock = 2.1f },
    };

    public static readonly EnemyAction WaveCannonWildCharge = new(ActionId.WaveCannonWildCharge)
    {
        Cast = new() { AnimationLock = 4.1f },
        Timing = new() { ImpactDelay = 0.78f },
        Effects = [Damage(MagicVulns, split: WildCharge(front: 2, min: 8, frontHit: TankBuster))],
    };
}
