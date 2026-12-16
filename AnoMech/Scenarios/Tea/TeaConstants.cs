using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;

namespace AnoMech.Scenarios.Tea;

// IDs and tunables shared by the phases of The Epic of Alexander (Ultimate).
public static class TeaConstants
{
    public const byte Level = 80;
    public const ushort ItemLevel = 475;

    public static IReadOnlyList<Waymark> PfTrinesWaymarks =>
    [
        new(WaymarkSlot.A,     new Vector3(     0f, 0f, -13.75f)),
        new(WaymarkSlot.B,     new Vector3( 13.75f, 0f,  -8.25f)),
        new(WaymarkSlot.C,     new Vector3(     0f, 0f,  13.75f)),
        new(WaymarkSlot.D,     new Vector3(-13.75f, 0f,      0f)),
        new(WaymarkSlot.One,   new Vector3(     8f, 0f,      0f)),
        new(WaymarkSlot.Two,   new Vector3( 13.75f, 0f,      0f)),
        new(WaymarkSlot.Three, new Vector3(     0f, 0f,      8f)),
        new(WaymarkSlot.Four,  new Vector3(     8f, 0f,      8f)),
    ];

    public static class BNpcBaseId
    {
        public const uint BruteJustice = 11340;
        public const uint SteamChakram = 11341;
        public const uint CruiseChaser = 11342;
        public const uint AlexanderPrime = 11347;
        public const uint PerfectAlexander = 11349;
        // A party member's future self, tethered to them through Fate Calibration α.
        public const uint FateProjection = 11350;
        public const uint Plasmasphere = 11344;
        public const uint Shanoa = 11345;
        public const uint TrueHeart = 11346;
        public const uint JudgmentCrystal = 11348;
        // The zone's meshless helper; an invisible spot for a forced march to walk to.
        public const uint Helper = 9020;
    }

    public static class BNpcNameId
    {
        public const uint BruteJustice = 9216;
        public const uint SteamChakram = 9217;
        public const uint CruiseChaser = 9218;
        public const uint AlexanderPrime = 9220;
        public const uint PerfectAlexander = 9042;
    }

    public static class BNpcLayoutId
    {
        public const uint BruteJustice = 0x7C2580;
        public const uint SteamChakram = 0x7C2581;
        public const uint CruiseChaser = 0x7C2582;
        public const uint AlexanderPrime = 0x7C2586;
    }

    public static class EObjId
    {
        // The content director every real voidzone is bound to.
        public const uint DirectorEventId = 0x80037586;

        // The wormholes' three sizes, radius 8, 6 and 3: each soak swaps in the next.
        public const uint Wormhole1 = 0x1EA1DF;
        public const uint Wormhole2 = 0x1EA1E0;
        public const uint Wormhole3 = 0x1EA1E1;
        public const uint WormholesEntityId = 0x4000EC28u;

        // The green puddle a plasmasphere leaves where it blows up.
        public const uint PlasmaspherePuddle = 0x1EA1C9;
    }

    // BNpcState rows a plasmasphere steps down through as it drifts: 0.85, 0.7, 0.55 and 0.4 of its
    // full size. UNVERIFIED that these are the plasmasphere's and how often it steps.
    public static class BNpcStateId
    {
        public static readonly uint[] PlasmasphereShrinks = [152, 153, 154, 155];
    }

    public static class ActionId
    {
        // Limit Cut
        public const uint HawkBlaster = 18480;
        public const uint AlphaSword = 18484;
        public const uint SuperBlasstyCharge = 19279;
        public const uint JKick = 18516;

        // Wormhole's robots
        public const uint LinkUp = 18495;
        public const uint EyeOfTheChakram = 18517;
        public const uint MissileCommand = 18509;
        public const uint Enumeration = 18512;
        public const uint SuperJump = 18505;
        public const uint SuperJumpHit = 18506;
        public const uint ApocalypticRay = 18507;
        public const uint ApocalypticRayHit = 18508;

        // P3
        public const uint WormholeFormation = 18542;
        public const uint LimitCutP3 = 19215;
        public const uint VoidOfRepentance = 18534;
        public const uint SuperBlasstyChargeP3 = 18883;
        public const uint SacramentWormhole = 18519;
        public const uint Repentance1 = 18537;
        public const uint Repentance2 = 18536;
        public const uint Repentance3 = 18535;
        public const uint Confession = 18538;
        public const uint IncineratingHeat = 19025;
        public const uint TemporalStasis = 18522;
        public const uint AlphaSwordP3 = 18539;
        public const uint FlarethrowerP3 = 18540;
        public const uint InceptionFormation = 18543;
        public const uint JudgmentCrystal = 18523;
        public const uint JudgmentCrystalDrop = 18524;
        public const uint Aetheroplasm = 18546;
        public const uint UndyingAffection = 19020;
        // The True Heart's, at the edge it flies off to, once it has awakened.
        public const uint TrueHeartSuccess = 19024;
        public const uint Tetrashatter = 19080;
        public const uint Inception = 18526;
        public const uint SacramentInception = 18527;

        // P4 Fate Calibration α, after BossMod Reborn's TEA module.
        public const uint FateProjectionAlpha = 18555;
        public const uint FateCalibrationAlpha = 18556;
        // Played out on the projections while Fate Calibration α casts.
        public const uint FateOrdained1 = 18584;
        public const uint FateMotion1 = 19213;
        public const uint FateStillness1 = 19214;
        public const uint FateDefamation = 18596;
        public const uint FateAggravatedAssault = 18597;
        public const uint FateSharedSentence = 18598;
        public const uint FateOrdained2 = 18858;
        public const uint FateMotion2 = 18585;
        public const uint FateStillness2 = 18586;
        public const uint FateSacrament = 18591;
        // And on the party once it ends.
        public const uint ResolveOrdainedMotion = 18859;
        public const uint ResolveOrdainedStillness = 18860;
        public const uint SacramentAlpha = 18569;
        public const uint PlaintOfObloquy = 18528;
        public const uint PlaintOfSeverity = 18529;
        public const uint PlaintOfSolidarity = 18530;
        public const uint OrdainedMotionFail = 18560;
        public const uint OrdainedStillnessFail = 18561;
        public const uint OrdainedMotionSuccess = 19039;
        public const uint OrdainedStillnessSuccess = 19040;

        // P4 Fate Calibration β, after BossMod Reborn's TEA module.
        public const uint FateProjectionBeta = 19219;
        public const uint FateCalibrationBeta = 19220;
        // Played out on the projections while Fate Calibration β casts.
        public const uint FateKillDarkTethered = 18587;
        public const uint FateKillLightTethered = 18588;
        public const uint FateJump = 18589;
        public const uint FateRadiantSacrament = 18590;
        public const uint FateOpticalSightSpread = 18592;
        public const uint FateOpticalSightStack = 18593;
        public const uint FateKillBeaconSpread = 18594;
        public const uint FateKillBeaconStack = 18595;
        // And on the party once it ends.
        public const uint JJump = 18565;
        public const uint RadiantSacrament = 18566;
        public const uint OpticalSightSpread = 18861;
        public const uint OpticalSightStack = 18862;
        public const uint IndividualReprobation = 18572;
        public const uint CollectiveReprobation = 18573;
        // Kills a player who broke a forced march's or a tether's distance.
        public const uint DivineRetribution = 18563;
        public const uint DivineRetributionTether = 18562;

        // P4 The Final Word
        public const uint FinalWord = 18557;
        public const uint OrdainedMotion = 18558;
        public const uint OrdainedStillness = 18559;
        public const uint OpticalSightSpreadCast = 18570;
        public const uint OpticalSightStackCast = 18571;

        // P4 Almighty Judgment
        public const uint AlmightyJudgment = 18574;
        // The circles shown, then struck in the order they showed.
        public const uint AlmightyJudgmentReveal = 18575;
        public const uint AlmightyJudgmentStrike = 18576;
        public const uint IrresistibleGrace = 18580;
    }

    public static class StatusId
    {
        public const ushort MagicVulnerabilityUp = 1138;
        public const ushort PhysicalVulnerabilityUp = 695;
        public const ushort EnigmaCodex = 2146;
        // Time stopped: no moving, no acting.
        public const ushort TemporalDisplacement = 1119;
        // Dies to any hit.
        public const ushort AggravatedAssault = 1121;
        public const ushort SharedSentence = 1122;
        // On the True Heart once it has struck all four crystals.
        public const ushort EnigmaCodexHeart = 2147;
        public const ushort VulnerabilityUp = 444;
        // On a projection: StatusParam LightParam or DarkParam.
        public const ushort FateCalibrationBeta = 2195;
        public const ushort LightParam = 0x84;
        public const ushort DarkParam = 0x85;
        // The forced marches: toward the light beacon, away from the dark one.
        public const ushort ContactProhibitionOrdained = 3055;
        public const ushort ContactRegulationOrdained = 3056;
        public const ushort EscapeProhibitionOrdained = 3057;
        public const ushort EscapeDetectionOrdained = 3058;
        public const ushort HouseArrest = 1123;
        public const ushort RestrainingOrder = 1124;
        // The Final Word's, until they turn into the forced marches.
        public const ushort FinalWordContactProhibition = 2152;
        public const ushort FinalWordContactRegulation = 2153;
        public const ushort FinalWordEscapeProhibition = 2154;
        public const ushort FinalWordEscapeDetection = 2155;
    }

    // Limit Cut numbers 1..8.
    public static readonly uint[] LimitCutLockons = [79, 80, 81, 82, 83, 84, 85, 86];

    public static class LockonId
    {
        public const uint Enumeration = 65;
        public const uint IncineratingHeat = 93;
        public const uint OpticalSightSpread = 139;
        public const uint OpticalSightStack = 62;
        public const uint JudgmentCrystal = 96;
    }

    public static class TetherId
    {
        public const ushort FateProjection = 98;
        // Stay within 5y; stay 30y or more apart.
        public const ushort HouseArrest = 28;
        public const ushort RestrainingOrder = 29;
        public const ushort Plasmasphere = 12;
    }

    public static class KnockbackId
    {
        public const uint AlphaSword = 2;
        public const uint SuperBlasstyCharge = 3;
    }

    // InstanceContentTextData rows.
    public static class BattleTalkId
    {
        public const uint DesignationBlassty = 24000;
        public const uint BruteJusticeArrives = 24001;
    }

    public static class Weather
    {
        public const byte FairSkies = 2;
        // Also named Fair Skies; the weather from J Kick on.
        public const byte FairSkiesP2 = 105;
        public const byte BeyondTime = 71;
        // Also named Fair Skies; the P4 sky.
        public const byte FairSkiesP4 = 108;
        // While the projections live out the future.
        public const byte FateProjection = 132;
    }

    public static class Bgm
    {
        public const ushort P1 = 706;
        public const ushort P2 = 723;
        public const ushort P3 = 725;
        public const ushort P4 = 726;
    }

    // MapEffect slots 1..7 as every restart sets them.
    public static readonly ushort[] ArenaStates = [1, 4, 1, 4, 4, 4, 4];

    // The arena's SharedGroups, each bound to its own EObj, all in timeline state 4.
    public const uint ArenaEObjId = 2007457;
    public static readonly (uint Layout, uint Gimmick)[] ArenaLayouts =
    [
        (0x7C86C6, 0x7C5C3E), (0x7C86C8, 0x7C5C3F), (0x7C86C9, 0x7C5C40), (0x7C86CA, 0x7C5C41),
        (0x7C86CB, 0x7C5C42), (0x7C86CC, 0x7C5C43), (0x7C86CD, 0x7C5C44), (0x7C86CE, 0x7C5C45),
    ];

    public static class Geometry
    {
        // Crossing it kills; the wall a knockback stops at stands past it, about 23.5y out.
        public const float ArenaRadius = 20f;

        // Hawk Blaster pairs land this far out.
        public const float BlasterRadius = 14f;

        // Scenario-local position at `radius` along compass heading `degrees` (0 = north, clockwise).
        public static Vector3 OnCompass(float degrees, float radius)
        {
            var heading = float.DegreesToRadians(degrees);
            return new Vector3(radius * MathF.Sin(heading), 0f, -radius * MathF.Cos(heading));
        }
    }
}
