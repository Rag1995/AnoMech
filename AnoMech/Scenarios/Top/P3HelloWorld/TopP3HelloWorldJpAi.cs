using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Scenarios.Top.P3HelloWorld;

public sealed class TopP3HelloWorldJpAi : IScenarioAi<TopP3HelloWorldState>
{
    public string Name => "JP · Lily Doll";
    public string? Group => "JP";

    private enum Job { Defamation, Stack, NearTether, FarTether }

    private const float WaymarkRing = 13.63f;
    private const float StackLean = 4.5f;
    private const float SpreadStandOff = 3f;
    // Each rot keeps to its own lane round Omega: red hugs his 12.5y hitbox, blue goes wide, so the two
    // never meet when one has to pass the other's towers.
    private const float RedRouteRadius = 13.5f;
    private const float BlueRouteRadius = 18f;
    // The local-tether pair waits inside the hitbox, clear of the red lane.
    private const float NearTetherWait = 8f;
    private const float TetherRouteRadius = 8f;
    private const float BreakSpacing = 1f;
    private const float InsideBoss = 2.5f;
    private const float GatherAt = 9.4f;

    // /p 基本散開: MT north, D3 D4 on the north intercardinals, H1 H2 west and east, D1 D2 on the
    // south intercardinals, ST south; on the waymark ring.
    private static readonly Dictionary<PartyRole, float> BasicSpreadHeadings = new()
    {
        [PartyRole.MainTank] = 0f, [PartyRole.CasterDps] = 45f, [PartyRole.ShieldHealer] = 90f, [PartyRole.MeleeDpsB] = 135f,
        [PartyRole.OffTank] = 180f, [PartyRole.MeleeDpsA] = 225f, [PartyRole.RegenHealer] = 270f, [PartyRole.PhysRangedDps] = 315f,
    };

    private TopP3HelloWorldState state = null!;
    private SimWorld world = null!;
    private readonly bool[] towersResolved = new bool[8];
    private readonly int?[] towerAssignments = new int?[16];
    private readonly int?[] passAssignments = new int?[16];
    private readonly Vector2?[] departureTargets = new Vector2?[32];
    private readonly bool[] departuresComplete = new bool[32];
    private readonly float?[] farBrokenAt = new float?[4];
    private readonly float?[] nearBrokenAt = new float?[4];

    private static float Resolve(int round) => TopP3HelloWorldScenario.RoundResolves[round] - 0.18f;

    private static Job JobOf(int round, int pair) =>
        pair == TopP3HelloWorldState.StackPair(round) ? Job.Stack
        : pair == TopP3HelloWorldState.DefamationPair(round) ? Job.Defamation
        : pair == TopP3HelloWorldState.RemotePair(round) ? Job.FarTether
        : Job.NearTether;

    public void Run(TopP3HelloWorldState s, SimWorld w)
    {
        state = s;
        world = w;
        Array.Clear(towersResolved);
        Array.Clear(towerAssignments);
        Array.Clear(passAssignments);
        Array.Clear(departureTargets);
        Array.Clear(departuresComplete);
        Array.Clear(farBrokenAt);
        Array.Clear(nearBrokenAt);
        var ai = new AiManager(world);

        ai.Move(0.5f, BasicSpread, jitter: 0f);
        // The rot pairs hold their spread spots until Latent Defect shows the towers; the tethers
        // gather inside Omega's hitbox.
        ai.Move(GatherAt, TethersInside, jitter: 0f);
        for (var r = 0; r < TopP3HelloWorldState.Rounds; r++)
        {
            var round = r;
            var appear = TopP3HelloWorldScenario.TowersAppear[round];
            var until = round < TopP3HelloWorldState.Rounds - 1 ? TopP3HelloWorldScenario.TowersAppear[round + 1] : Resolve(round) + 12f;
            for (var at = appear; at < Resolve(round) - 3f; at += 0.2f)
            {
                var holdCentreRot = round > 0 && at < appear + 4.5f;
                ai.Move(at, () => ApproachTowers(round, holdCentreRot), jitter: 0f);
            }
            for (var at = Resolve(round) - 3f; at < until; at += 0.5f)
            {
                var now = at;
                ai.Move(at, () => ReachForThePass(round, now), jitter: 0f);
            }
        }
    }

    private Vector2[] DefamationTowers(int round) => TopP3HelloWorldScenario.DefamationTowers[round];
    private Vector2[] StackTowers(int round) => TopP3HelloWorldScenario.StackTowers[round];

    private static IAiMove BasicSpread()
    {
        var roles = new List<PartyRole>();
        var coords = new List<Vector2?>();
        foreach (var (role, heading) in BasicSpreadHeadings)
        {
            var radians = float.DegreesToRadians(heading);
            roles.Add(role);
            coords.Add(new Vector2(MathF.Sin(radians), -MathF.Cos(radians)) * WaymarkRing);
        }
        return AiMove.Create(coords.ToArray()).Assignments(roles);
    }

    private static bool IsRotPair(int pair) => JobOf(0, pair) is Job.Stack or Job.Defamation;

    private IAiMove TethersInside() => GatherOnTheBoss(rotPairs: false);

    // Each pair toward its first towers, the pair split by who is nearer which.
    private IAiMove GatherOnTheBoss(bool rotPairs) => ForEachMember((pair, member) =>
    {
        if (IsRotPair(pair) != rotPairs) return null;
        var radius = InsideBoss;
        var first = Normalize(TowerPosition(0, pair, 0)) * radius;
        var second = Normalize(TowerPosition(0, pair, 1)) * radius;
        var assignment = NearestPairAssignment(pair, first, second);
        return (member == 0 ? assignment : 1 - assignment) == 0 ? first : second;
    });

    private IAiMove TakeTowers(int round) => ForEachMember((pair, member) => TowerPosition(round, pair, TowerMember(round, pair, member)));

    private IAiMove ApproachTowers(int round, bool holdCentreRot) => RouteToTowers(round, TakeTowers(round), holdCentreRot);

    private bool HasRedRot(PartyRole role) => world.Party.Get(role)?.HasStatus(StatusId.CriticalUnderflowBug) == true;

    private bool HasRot(PartyRole role) =>
        world.Party.Get(role) is { } p && (p.HasStatus(StatusId.CriticalUnderflowBug) || p.HasStatus(StatusId.CriticalPerformanceBug));

    private IAiMove RouteToTowers(int round, IAiMove destinations, bool holdCentreRot = false) => ForEachMember((pair, member) =>
    {
        var role = state.At(pair, member);
        var target = destinations[(int)role] ?? CurrentPosition(role);
        var current = CurrentPosition(role);
        var hasRot = HasRot(role);
        if (holdCentreRot && hasRot && current.Length() < 7f) return current;
        var index = round * 8 + pair * 2 + member;
        if (hasRot && !departuresComplete[index] && (departureTargets[index] != null || current.Length() < 7f))
        {
            var towers = JobOf(round, pair) == Job.Defamation ? DefamationTowers(round) : StackTowers(round);
            departureTargets[index] ??= Normalize(towers[TowerMember(round, pair, member)]) * (HasRedRot(role) ? RedRouteRadius : BlueRouteRadius);
            if (Vector2.Distance(current, departureTargets[index]!.Value) > 0.3f) return departureTargets[index]!.Value;
            departuresComplete[index] = true;
        }
        if (current.Length() < 1f || Vector2.Distance(current, target) < 0.3f) return target;
        var angle = MathF.Atan2(current.X * target.Y - current.Y * target.X, Vector2.Dot(current, target));
        if (MathF.Abs(angle) < 0.2f) return target;
        var radius = !hasRot ? TetherRouteRadius : HasRedRot(role) ? RedRouteRadius : BlueRouteRadius;
        if (MathF.Abs(current.Length() - radius) > 0.3f) return Normalize(current) * radius;
        return Rotate(Normalize(current), Math.Clamp(angle, -0.2f, 0.2f)) * radius;
    });

    private Vector2 TowerPosition(int round, int pair, int member) => JobOf(round, pair) switch
    {
        Job.Defamation => SpreadStand(DefamationTowers(round), member),
        Job.Stack => StackStand(StackTowers(round), member),
        _ => WaitingSpot(round, pair, member),
    };

    private int TowerMember(int round, int pair, int member)
    {
        var index = round * 4 + pair;
        towerAssignments[index] ??= NearestPairAssignment(pair, TowerPosition(round, pair, 0), TowerPosition(round, pair, 1));
        return member == 0 ? towerAssignments[index]!.Value : 1 - towerAssignments[index]!.Value;
    }

    private int NearestPairAssignment(int pair, Vector2 firstTarget, Vector2 secondTarget)
    {
        var first = CurrentPosition(state.At(pair, 0));
        var second = CurrentPosition(state.At(pair, 1));
        return Vector2.Distance(first, firstTarget) + Vector2.Distance(second, secondTarget) <=
               Vector2.Distance(first, secondTarget) + Vector2.Distance(second, firstTarget) ? 0 : 1;
    }

    private static Vector2 StackStand(Vector2[] stack, int member)
    {
        var tower = stack[member];
        return tower + Normalize(Between(stack) - tower) * StackLean;
    }

    private static Vector2 SpreadStand(Vector2[] defamation, int member)
    {
        var tower = defamation[member];
        return Normalize(tower) * (tower.Length() + SpreadStandOff);
    }

    private static Vector2 BesideTheStackTowers(Vector2[] stack, int member) =>
        Normalize(Between(stack)) * 14.8f + Perpendicular(stack) * (member == 0 ? -3.6f : 3.6f);

    private void NoteBreaks(int round, float now)
    {
        if (now < TopP3HelloWorldScenario.TethersGoLive[round] + 0.2f) return;
        var far = JobPair(round, Job.FarTether);
        var near = JobPair(round, Job.NearTether);
        if (farBrokenAt[round] == null && !PairHasAny(far, StatusId.HWRemoteTether)) farBrokenAt[round] = now;
        if (nearBrokenAt[round] == null && !PairHasAny(near, StatusId.HWLocalTether)) nearBrokenAt[round] = now;
    }

    private IAiMove ReachForThePass(int round, float now)
    {
        NoteBreaks(round, now);
        var defamation = DefamationTowers(round);
        var stack = StackTowers(round);
        var defamationDone = TowersResolved(round, Job.Defamation);
        var stackDone = TowersResolved(round, Job.Stack);
        var nearHasRot = PairHasStatus(round, Job.NearTether, StatusId.CriticalPerformanceBug);
        var farHasRot = PairHasStatus(round, Job.FarTether, StatusId.CriticalUnderflowBug);
        var last = round == TopP3HelloWorldState.Rounds - 1;
        var nearMayClose = farBrokenAt[round] is { } farAt && now >= farAt + BreakSpacing;
        var farMaySplit = nearBrokenAt[round] is { } nearAt && now >= nearAt + BreakSpacing;
        var move = ForEachMember((pair, actualMember) =>
        {
            var member = TowerMember(round, pair, actualMember);
            return JobOf(round, pair) switch
            {
                Job.Defamation => defamationDone ? Normalize(defamation[member]) * WaymarkRing : SpreadStand(defamation, member),
                Job.Stack => StackStand(stack, member),
                Job.NearTether when last => stackDone ? Between(stack) * 0.3f : BesideTheStackTowers(stack, member),
                Job.FarTether when last => stackDone && farMaySplit ? Perpendicular(stack) * (member == 0 ? -10f : 10f)
                                                                     : WaitingSpot(round, pair, member),
                Job.NearTether when nearHasRot && nearMayClose => Normalize(Between(defamation)) * WaymarkRing,
                Job.NearTether when nearHasRot => CurrentPosition(state.At(pair, actualMember)),
                Job.NearTether => defamationDone ? PassTarget(round, pair, actualMember, Job.Defamation) : WaitingSpot(round, pair, member),
                Job.FarTether when farHasRot && !PairHasStatus(round, Job.FarTether, StatusId.HWRemoteTether) => Between(stack) * 0.3f,
                _ => stackDone ? PassTarget(round, pair, actualMember, Job.Stack) : WaitingSpot(round, pair, member),
            };
        });
        return !defamationDone && !stackDone ? RouteToTowers(round, move) : move;
    }

    private bool TowersResolved(int round, Job job)
    {
        var latch = round * 2 + (job == Job.Defamation ? 0 : 1);
        var towerStatus = job == Job.Defamation ? StatusId.LatentPerformanceDefect : StatusId.CascadingLatentDefect;
        towersResolved[latch] |= PairHasStatus(round, job, towerStatus);
        return towersResolved[latch];
    }

    private int JobPair(int round, Job job)
    {
        for (var pair = 0; pair < TopP3HelloWorldState.Pairs; pair++)
            if (JobOf(round, pair) == job) return pair;
        return 0;
    }

    private bool PairHasStatus(int round, Job job, ushort status)
    {
        var pair = JobPair(round, job);
        return world.Party.Get(state.At(pair, 0))?.HasStatus(status) == true &&
               world.Party.Get(state.At(pair, 1))?.HasStatus(status) == true;
    }

    private bool PairHasAny(int pair, ushort status) =>
        world.Party.Get(state.At(pair, 0))?.HasStatus(status) == true ||
        world.Party.Get(state.At(pair, 1))?.HasStatus(status) == true;

    private Vector2 PassTarget(int round, int pair, int member, Job holders)
    {
        var target = HolderPositions(round, holders);
        if (target.Length < 2) return CurrentPosition(state.At(pair, member));
        var index = round * 4 + pair;
        passAssignments[index] ??= NearestPairAssignment(pair, target[0], target[1]);
        var forFirst = passAssignments[index]!.Value;
        return target[member == 0 ? forFirst : 1 - forFirst];
    }

    private Vector2[] HolderPositions(int round, Job job)
    {
        var pair = JobPair(round, job);
        return [CurrentPosition(state.At(pair, 0)), CurrentPosition(state.At(pair, 1))];
    }

    private Vector2 CurrentPosition(PartyRole role) =>
        world.Party.Get(role) is { } member ? new Vector2(member.Position.X, member.Position.Z) : Vector2.Zero;

    private Vector2 WaitingSpot(int round, int pair, int member)
    {
        var defamation = DefamationTowers(round);
        var stack = StackTowers(round);
        if (round == TopP3HelloWorldState.Rounds - 1) return BesideTheStackTowers(stack, member);
        return JobOf(round, pair) == Job.NearTether
            ? Rotate(Normalize(defamation[0] + defamation[1]), (member == 0 ? -1f : 1f) * MathF.PI / 2f) * NearTetherWait
            : Between(stack) * 0.7f + Perpendicular(stack) * (member == 0 ? -1.8f : 1.8f);
    }

    private IAiMove ForEachMember(Func<int, int, Vector2?> position)
    {
        var coords = new Vector2?[8];
        var roles = new PartyRole[8];
        for (var pair = 0; pair < TopP3HelloWorldState.Pairs; pair++)
        for (var member = 0; member < 2; member++)
        {
            coords[pair * 2 + member] = position(pair, member);
            roles[pair * 2 + member] = state.At(pair, member);
        }
        return AiMove.Create(coords).Assignments(roles);
    }

    private static Vector2 Between(Vector2[] pair) => Normalize(pair[0] + pair[1]) * 14f;

    private static Vector2 Rotate(Vector2 v, float radians)
    {
        var cos = MathF.Cos(radians);
        var sin = MathF.Sin(radians);
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }

    private static Vector2 Perpendicular(Vector2[] pair)
    {
        var mid = Normalize(pair[0] + pair[1]);
        return new Vector2(-mid.Y, mid.X);
    }

    private static Vector2 Normalize(Vector2 v)
    {
        var length = v.Length();
        return length < 0.001f ? new Vector2(0f, -1f) : v / length;
    }
}
