using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using Actions = AnoMech.Scenarios.Top.TopActions;

namespace AnoMech.Scenarios.Top.P6AlphaOmega;

// TOP P6, Alpha Omega, from Cosmo Memory to Run: ****mi*, or from one of its later blocks: Cosmo
// Arrow and Cosmo Dive, two Unlimited Wave Cannons with their exaflares and puddles, two Wave Cannons
// with their proteans and Wild Charge, Cosmo Meteor and two Magic Numbers. Timeline after
// Knucklesssss/AnoMech-TW.
//
// Limit breaks: the gauge is refilled for each one. A seat a human holds must press its own: no tank
// LB3 up as Cosmo Memory or a Magic Number lands, Magic Number's debuff not taken off by a healer LB3
// within its 6s, or a Cosmo Comet or Meteor left standing, and the party wipes. A bot's limit break
// counts as done.
public sealed class TopP6AlphaOmegaFullScenario() : TopP6AlphaOmegaScenario(TopP6Start.Full) { }
public sealed class TopP6FromFirstUnlimitedScenario() : TopP6AlphaOmegaScenario(TopP6Start.FirstUnlimited) { }
public sealed class TopP6FromSecondUnlimitedScenario() : TopP6AlphaOmegaScenario(TopP6Start.SecondUnlimited) { }
public sealed class TopP6FromCosmoMeteorScenario() : TopP6AlphaOmegaScenario(TopP6Start.CosmoMeteor) { }

// One class per start: the catalog and the tests find a scenario by its type.
public abstract class TopP6AlphaOmegaScenario(TopP6Start start) : IScenario
{
    public string Name => start switch
    {
        TopP6Start.Full => "Alpha Omega",
        TopP6Start.FirstUnlimited => "From Unlimited Wave Cannon 1",
        TopP6Start.SecondUnlimited => "From Unlimited Wave Cannon 2",
        _ => "From Cosmo Meteor",
    };

    public IPhase Phase => TopZone.P6;

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP6AlphaOmegaJpAi()];

    // The Lily Doll macro's limit breaks: ST for Cosmo Memory, MT→H1 and ST→H2 for the Magic Numbers.
    public const PartyRole CosmoMemoryTank = PartyRole.OffTank;
    public static readonly (PartyRole Tank, PartyRole Healer)[] MagicNumberLimitBreaks =
        [(PartyRole.MainTank, PartyRole.RegenHealer), (PartyRole.OffTank, PartyRole.ShieldHealer)];
    public const PartyRole CometLimitBreak = PartyRole.CasterDps;
    public const PartyRole MeteorLimitBreak = PartyRole.PhysRangedDps;

    private static readonly ushort[] TankGuards = [StatusId.LastBastion, StatusId.LandWaker, StatusId.DarkForce, StatusId.GunmetalSoul];
    private static readonly Vector3[] CometSpots =
        [new(-6.5f, 0f, -11.26f), new(-13f, 0f, 0f), new(6.5f, 0f, -11.26f), new(-6.5f, 0f, 11.26f), new(13f, 0f, 0f), new(6.5f, 0f, 11.26f)];
    private static readonly Vector3[] MeteorSpots = [new(0f, 0f, -10f), new(0f, 0f, 10f)];

    private SimWorld world = null!;
    private TopP6AlphaOmegaState state = null!;
    private TopP6Timeline time = null!;
    private SimEnemy? alphaOmega;
    private readonly List<SimEnemy> comets = new();
    private readonly List<SimEnemy> meteors = new();

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new TopP6AlphaOmegaState(world.Rng, world.Party, start);
        time = state.Timeline;
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TopP6AlphaOmegaState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, Spawn);
        if (time.HasOpening) Opening();
        if (time.HasFirstUnlimited)
        {
            UnlimitedWaveCannon(time.FirstUnlimited, 0);
            WaveCannon(time.FirstCannon, 0);
            Autos(time.FirstCharge, TopP6Timeline.AfterChargeAutos);
            world.Events.Add(time.SecondArrow + 1.90f, () => alphaOmega?.Cast(Actions.CosmoArrow, new Vector3(-0.008f, -0.015f, -0.008f)));
            CosmoArrow(time.SecondArrow, state.SecondArrowInFirst);
            WaveCannon(time.SecondCannon, 1);
            Autos(time.SecondCharge, TopP6Timeline.AfterSecondChargeAutos);
        }
        if (time.HasSecondUnlimited)
        {
            UnlimitedWaveCannon(time.SecondUnlimited, 1);
            CosmoDive(time.SecondDive);
            Autos(time.SecondDive, TopP6Timeline.AfterSecondDiveAutos);
        }
        CosmoMeteor(time.CosmoMeteor);
        MagicNumber(time.FirstMagicNumber, time.FirstMagicNumberStatus, MagicNumberLimitBreaks[0]);
        MagicNumber(time.SecondMagicNumber, time.SecondMagicNumberStatus, MagicNumberLimitBreaks[1]);
        world.Events.Add(time.RunMi, () => alphaOmega?.Cast(Actions.RunMi));
        world.Events.Add(time.End, () => { });
    }

    // The gauge, for every client: full for each limit break the macro calls.
    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        var t = new TopP6Timeline(start);
        var refills = new List<float> { t.CosmoMeteor - 0.5f, t.CosmoMeteor + 12f, t.FirstMagicNumber - 0.5f, t.FirstMagicNumberStatus - 0.3f, t.SecondMagicNumber - 0.5f, t.SecondMagicNumberStatus - 0.3f };
        if (t.HasOpening) refills.Insert(0, 0.5f);
        foreach (var at in refills)
            instanceWorld.Events.Add(Math.Max(0.1f, at), () => instanceWorld.Party.LimitBreak.Set(3f));
    }

    private void Spawn()
    {
        alphaOmega = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.AlphaOmega, NameId: BNpcNameId.AlphaOmega, Level: 90,
            Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.AlphaOmega,
            Placement: new Placement(Vector3.Zero, -MathF.PI), Statuses: [new SpawnStatus(StatusId.CodeMi)]));
        var startAt = time.HasOpening ? new Vector3(0f, 0f, 4f) : Vector3.Zero;
        foreach (var player in world.Party.Players().ToList())
            if (player.IsAlive()) player.TeleportTo(new Placement(startAt, MathF.PI));
    }

    private void Opening()
    {
        world.Events.Add(time.CosmoMemory, () => alphaOmega?.Cast(Actions.CosmoMemory));
        world.Events.Add(time.CosmoMemory + 0.5f, () => world.Party.UseLimitBreak(CosmoMemoryTank));
        world.Events.Add(time.CosmoMemory + 5.65f, () => RequireTankGuard(CosmoMemoryTank, "Cosmo Memory: the tank LB3 wasn't up"));
        Autos(time.CosmoMemory, TopP6Timeline.OpeningAutos);
        world.Events.Add(time.CosmoMemory + 14.40f, () => alphaOmega?.Cast(Actions.CosmoArrow, new Vector3(-0.008f, -0.015f, -0.008f)));
        CosmoArrow(time.FirstArrow, state.FirstArrowInFirst);
        CosmoDive(time.FirstDive);
    }

    // ---- Autos -----------------------------------------------------------------------------------

    private void Autos(float from, (float Swing, float Hit)[] autos)
    {
        foreach (var (swing, hit) in autos)
        {
            SimCharacter? first = null, furthest = null;
            world.Events.Add(from + swing, () =>
            {
                var alive = world.Party.ActiveMembers().Where(m => m.IsAlive()).ToList();
                first = alive.OrderBy(m => (int)Role(m)).FirstOrDefault();
                furthest = alive.OrderByDescending(m => Flat(m.Position).LengthSquared()).FirstOrDefault();
                if (first is not null) alphaOmega?.Cast(Actions.AlphaOmegaAutoAttack, first);
            });
            world.Events.Add(from + hit - 0.5f, () =>
            {
                foreach (var target in new[] { first, furthest })
                    if (target is not null && target.IsAlive())
                        alphaOmega?.CastFromHelper(Actions.AlphaOmegaAutoAttackHit, target);
            });
        }
    }

    // ---- Cosmo Arrow -----------------------------------------------------------------------------

    private record Wave(float Line, float Dir);

    private static List<Wave> Init(bool[] early, float[] initial, List<Wave> current)
    {
        var isEarly = current.Count == 0;
        var l = Progress(current);
        for (var i = 0; i < initial.Length; i++)
        {
            if (early[i] != isEarly) continue;
            l.Add(new(initial[i] + 7.5f, 1));
            l.Add(new(initial[i] - 7.5f, -1));
        }
        l.RemoveAll(v => v.Line is > 20f or < -20f);
        return l;
    }

    private static List<Wave> Progress(List<Wave> current) =>
        current.Select(w => w with { Line = w.Line + 5 * w.Dir }).Where(w => w.Line is <= 20f and >= -20f).ToList();

    // As Exasquares/WC2: 10y strips along both axes, splitting into 5y ones that move out 5y every 2s.
    private void CosmoArrow(float at, bool inFirst)
    {
        bool[] early = [false, !inFirst, true];
        float[] initial = [inFirst ? -15 : 0, 15, inFirst ? 0 : -15];
        for (var i = 0; i < 12; i++)
        {
            var offset = initial[i / 4];
            var pos = i % 2 == 0 ? new Placement(new(-20f, 0, offset), MathF.PI / 2) : new Placement(new(offset, 0, -20), 0);
            var inhale = i % 4 > 1;
            world.Events.Add(at + (early[i / 4] ? 1.90f : 3.91f), () => alphaOmega?.CastFromHelper(inhale ? Actions.Inhale : Actions.CosmoArrowOmen, at: pos));

            var list = Init(early, initial, []);
            for (var k = 0; k < 7; k++)
            {
                var index = 11 - i;
                if (index < list.Count * 2)
                {
                    var line = list[index / 2].Line;
                    var pos2 = index % 2 == 0 ? new Placement(new(-20f, 0, line), MathF.PI / 2) : new Placement(new(line, 0, -20), 0);
                    world.Events.Add(at + 11.91f + k * 2f, () => alphaOmega?.CastFromHelper(Actions.CosmoArrowLine, at: pos2));
                }
                list = k == 0 ? Init(early, initial, list) : Progress(list);
            }
        }
    }

    // ---- Cosmo Dive ------------------------------------------------------------------------------

    // The two nearest take an 8y tankbuster each, the furthest a stack for six; picked as it lands.
    private void CosmoDive(float at)
    {
        world.Events.Add(at, () => alphaOmega?.Cast(Actions.CosmoDive));
        world.Events.Add(at + TopP6Timeline.CosmoDiveHit, () =>
        {
            var byDistance = world.Party.ActiveMembers().Where(m => m.IsAlive()).OrderBy(m => Flat(m.Position).LengthSquared()).ToList();
            if (byDistance.Count < 3) return;
            alphaOmega?.CastFromHelper(Actions.CosmoDiveTankbuster, byDistance[0]);
            alphaOmega?.CastFromHelper(Actions.CosmoDiveTankbuster, byDistance[1]);
            alphaOmega?.CastFromHelper(Actions.CosmoDiveStack, byDistance[^1]);
        });
    }

    // ---- Unlimited Wave Cannon -------------------------------------------------------------------

    private void UnlimitedWaveCannon(float at, int which)
    {
        var (startDegrees, clockwise) = state.Unlimited[which];
        world.Events.Add(at, () => alphaOmega?.Cast(Actions.UnlimitedWaveCannon));
        // Four lanes, each from the edge straight across: the first from `startDegrees`, each next
        // 45° on in the turning direction.
        for (var lane = 0; lane < 4; lane++)
        {
            var compass = float.DegreesToRadians(startDegrees + (clockwise ? 45f : -45f) * lane);
            var outward = new Vector3(MathF.Sin(compass), 0f, -MathF.Cos(compass));
            var facing = new Placement(Vector3.Zero, 0f).Face(-outward).Rotation;
            var laneAt = at + TopP6Timeline.ExaflareLaneOffsets[lane];
            world.Events.Add(laneAt, () => alphaOmega?.CastFromHelper(Actions.UnlimitedExaflare, at: new Placement(outward * 24f, facing)));
            for (var step = 1; step <= 6; step++)
            {
                var spot = outward * (24f - 8f * step);
                world.Events.Add(laneAt + TopP6Timeline.ExaflareFirstRelease + TopP6Timeline.ExaflareFirstStep + (step - 1) * TopP6Timeline.ExaflareStepGap,
                    () => alphaOmega?.CastFromHelper(Actions.UnlimitedExaflareStep, at: new Placement(spot, facing)));
            }
        }
        for (var puddle = 0; puddle < TopP6Timeline.Puddles; puddle++)
            world.Events.Add(at + TopP6Timeline.FirstPuddle + puddle * TopP6Timeline.PuddleInterval, () =>
            {
                foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive()).ToList())
                    alphaOmega?.CastFromHelper(Actions.UnlimitedPuddle, at: new Placement(member.Position, 0f));
            });
    }

    // ---- Wave Cannon -----------------------------------------------------------------------------

    private void WaveCannon(float at, int which)
    {
        var order = state.ProteanOrder[which];
        world.Events.Add(at, () => alphaOmega?.Cast(Actions.AlphaOmegaWaveCannon, new Vector3(-0.008f, -0.015f, -0.008f)));
        for (var i = 0; i < 4; i++)
        {
            var first = order[i];
            var second = order[i + 4];
            world.Events.Add(at + TopP6Timeline.FirstProtean, () => Protean(first));
            world.Events.Add(at + TopP6Timeline.SecondProtean, () => Protean(second));
        }
        world.Events.Add(at + TopP6Timeline.WildCharge, () =>
        {
            if (world.Party.Get(state.WildChargeTarget[which]) is { } target && target.IsAlive())
                alphaOmega?.Cast(Actions.WaveCannonWildCharge, target);
            else if (world.Party.ActiveMembers().FirstOrDefault(m => m.IsAlive()) is { } anyone)
                alphaOmega?.Cast(Actions.WaveCannonWildCharge, anyone);
        });
    }

    private void Protean(PartyRole role)
    {
        if (world.Party.Get(role) is { } target && target.IsAlive())
            alphaOmega?.CastFromHelper(Actions.WaveCannonProtean, target);
    }

    // ---- Cosmo Meteor ----------------------------------------------------------------------------

    private void CosmoMeteor(float at)
    {
        world.Events.Add(at, () => alphaOmega?.Cast(Actions.CosmoMeteor));
        world.Events.Add(at + TopP6Timeline.MeteorAddsAppear, SpawnAdds);
        world.Events.Add(at + TopP6Timeline.MeteorPuddles, () =>
        {
            foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive()).ToList())
                alphaOmega?.CastFromHelper(Actions.CosmoMeteorPuddle, at: new Placement(member.Position, 0f));
        });
        for (var wave = 0; wave < 4; wave++)
        {
            var order = state.MeteorSpreadOrder[wave / 2];
            var from = wave % 2 * 4;
            world.Events.Add(at + TopP6Timeline.MeteorSpreads[wave], () =>
            {
                for (var i = from; i < from + 4; i++)
                    if (world.Party.Get(order[i]) is { } target && target.IsAlive())
                        alphaOmega?.CastFromHelper(Actions.CosmoMeteorSpread, target);
            });
        }

        // The comets go to the caster's limit break, the meteors to the ranged one.
        // A human's may come late, a long cast and all: it counts until just before the meteors land.
        var deadline = at + TopP6Timeline.MeteorVisual - 0.2f;
        LimitBreakKills(CometLimitBreak, at, at + TopP6Timeline.CasterLimitBreak, at + 12f, deadline, comets);
        LimitBreakKills(MeteorLimitBreak, at + 12f, at + TopP6Timeline.RangedLimitBreak, at + TopP6Timeline.FlareMarkers, deadline, meteors);
        world.Events.Add(at + TopP6Timeline.MeteorVisual - 0.1f, () =>
        {
            if (comets.Count + meteors.Count > 0)
                world.Party.WipeAllPlayers(SimCharacterDeathExtensions.Environment, "Cosmo Meteor: a Cosmo Comet or Meteor is still up -- the caster and ranged limit breaks take them");
        });

        world.Events.Add(at + TopP6Timeline.FlareMarkers, () =>
        {
            foreach (var role in state.Flares)
                world.Party.Get(role)?.AttachLockonVfx(LockonId.CosmoMeteorFlare);
        });
        world.Events.Add(at + TopP6Timeline.FlaresGoOff, () =>
        {
            foreach (var role in state.Flares)
                if (world.Party.Get(role) is { } flare && flare.IsAlive())
                    alphaOmega?.CastFromHelper(Actions.CosmoMeteorFlare, flare);
            var stackTarget = PerRole.All.Where(r => !state.Flares.Contains(r)).Select(r => world.Party.Get(r)).FirstOrDefault(m => m is not null && m.IsAlive());
            if (stackTarget is not null) alphaOmega?.CastFromHelper(Actions.CosmoMeteorStack, stackTarget);
        });
        world.Events.Add(at + TopP6Timeline.MeteorVisual, () => alphaOmega?.Cast(Actions.CosmoMeteorVisual));
    }

    private void SpawnAdds()
    {
        foreach (var spot in CometSpots) Add(BNpcBaseId.CosmoComet, BNpcNameId.CosmoComet, spot, comets);
        foreach (var spot in MeteorSpots) Add(BNpcBaseId.CosmoMeteor, BNpcNameId.CosmoMeteor, spot, meteors);
    }

    private void Add(uint baseId, uint nameId, Vector3 spot, List<SimEnemy> into)
    {
        if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: baseId, NameId: nameId, Level: Level, Targetable: true,
                EnemyList: EnemyListMode.Always, Placement: new Placement(spot, 0f))) is { } add)
            into.Add(add);
    }

    // A bot's limit break lands on time. A human's is seen as the gauge emptying in the window, or,
    // until `deadline`, as that seat's own limit break resolving.
    private void LimitBreakKills(PartyRole role, float from, float botAt, float until, float deadline, List<SimEnemy> adds)
    {
        WatchOwnLimitBreak(from, deadline, role, () => Clear(adds));
        world.Events.Add(botAt, () =>
        {
            if (world.Party.Get(role) is not { } member || IsHuman(member)) return;
            world.Party.UseLimitBreak(role);
            Clear(adds);
        });
        WatchGauge(from, until, role, () => Clear(adds));
    }

    private static void Clear(List<SimEnemy> adds)
    {
        foreach (var add in adds) add.Despawn();
        adds.Clear();
    }

    // ---- Magic Number ----------------------------------------------------------------------------

    private void MagicNumber(float at, float statusAt, (PartyRole Tank, PartyRole Healer) lbs)
    {
        world.Events.Add(at, () => alphaOmega?.Cast(Actions.MagicNumber));
        world.Events.Add(at + 0.3f, () => world.Party.UseLimitBreak(lbs.Tank));
        world.Events.Add(at + 4.65f, () => RequireTankGuard(lbs.Tank, "Magic Number: the tank LB3 wasn't up"));

        var cleared = false;
        world.Events.Add(statusAt, () =>
        {
            cleared = false;
            foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive()))
                member.AddStatus(StatusId.MagicNumber, 6f);
        });
        void ClearMagicNumber()
        {
            if (cleared) return;
            cleared = true;
            foreach (var member in world.Party.ActiveMembers()) member.RemoveStatus(StatusId.MagicNumber);
        }
        world.Events.Add(statusAt + 1f, () =>
        {
            if (world.Party.Get(lbs.Healer) is not { } healer || IsHuman(healer)) return;
            world.Party.UseLimitBreak(lbs.Healer);
            ClearMagicNumber();
        });
        WatchGauge(statusAt, statusAt + 5.9f, lbs.Healer, ClearMagicNumber);
        world.Events.Add(statusAt + 5.95f, () =>
        {
            if (!cleared)
                world.Party.WipeAllPlayers(SimCharacterDeathExtensions.Environment, "Magic Number: no healer LB3 before the debuff ran out");
        });
    }

    // ---- Limit break checks ----------------------------------------------------------------------

    private bool IsHuman(SimCharacter member) => !world.Party.IsBotDriven(member);

    private void RequireTankGuard(PartyRole tank, string explanation)
    {
        if (world.Party.Get(tank) is not { } member || !IsHuman(member)) return;
        if (world.Party.ActiveMembers().Any(m => TankGuards.Any(m.HasStatus))) return;
        world.Party.WipeAllPlayers(SimCharacterDeathExtensions.Environment, explanation);
    }

    // Polls the gauge from `from` to `until`; once it empties while `role` is a human, `onUse`.
    private void WatchGauge(float from, float until, PartyRole role, Action onUse)
    {
        const float step = 0.1f;
        void Poll()
        {
            if (world.Events.Elapsed > until) return;
            if (world.Party.Get(role) is { } member && IsHuman(member) && world.Party.LimitBreak.FilledBars < 3)
            {
                onUse();
                return;
            }
            world.Events.Add(step, Poll);
        }
        world.Events.Add(from + 0.2f, Poll);
    }

    // Polls from `from` to `until` for a limit break that `role`, a human, brought to its end.
    private void WatchOwnLimitBreak(float from, float until, PartyRole role, Action onUse)
    {
        const float step = 0.1f;
        var seen = 0;
        void Poll()
        {
            if (world.Events.Elapsed > until) return;
            if (world.Party.LimitBreaksResolved != seen)
            {
                seen = world.Party.LimitBreaksResolved;
                if (world.Party.LastLimitBreakRole == role && world.Party.Get(role) is { } member && IsHuman(member))
                {
                    onUse();
                    return;
                }
            }
            world.Events.Add(step, Poll);
        }
        world.Events.Add(from, () => { seen = world.Party.LimitBreaksResolved; Poll(); });
    }

    private static PartyRole Role(SimCharacter member) => member is ISimPartyMember pm ? pm.Role : PartyRole.CasterDps;

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);
}
