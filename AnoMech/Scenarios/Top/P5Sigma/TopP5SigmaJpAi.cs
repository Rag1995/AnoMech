using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P5Sigma;

public sealed class TopP5SigmaJpAi(bool selfMark = false) : TopP5SigmaAi
{
    // Self-marking: everyone with one Quickening Dynamis and no Hello World presses a macro that
    // puts the lowest free attack sign on themselves, so the numbers go in the order they press.
    private const float FirstPressLatest = 2f;
    private const float GapBetweenPressesShortest = 0.3f;
    private const float GapBetweenPressesLongest = 1f;
    private readonly List<(PartyRole Role, Sign Sign)> selfMarks = new();

    private const float Eighth = MathF.PI / 4f;
    private const float Sixteenth = MathF.PI / 8f;
    private const float TowerRingRadius = 17f;
    private const float KnockbackRadius = 1.6f;
    private const float PairTowerSpread = 0.9f;
    private const float FarTowerPush = 2.4f;
    private const float MaxStandRadius = 19.4f;

    private static readonly (float Degrees, int MinPlayers)[] MidTowers =
        [(112.5f, 2), (247.5f, 2), (22.5f, 1), (337.5f, 1), (157.5f, 1), (202.5f, 1)];

    private static readonly (float Degrees, int MinPlayers)[] FarTowers =
        [(0f, 2), (135f, 2), (225f, 2), (90f, 1), (270f, 1)];

    private static readonly Sign[] AttackSigns = [Sign.Attack1, Sign.Attack2, Sign.Attack3, Sign.Attack4, Sign.Attack5];

    public override string Name => selfMark ? "JP · Lily Doll (22.5°, self-marked 1-6)" : "JP · Lily Doll (22.5°)";
    public override string? Group => "JP";

    // Lily Doll's macro:
    //   [オメガM] ｜　②無　❶左　　①無
    //   　〇　〇　｜
    //   　×　×　｜　❷左　　　　　❷右
    //   　△　△　｜
    //   　□　□　｜　①　　❶右　　②
    //   ※Mに近い順で2人ﾏｰｶｰﾍﾟｱ：❶❷/無職ﾍﾟｱ：①②
    // Two files in front of Omega-M, ○ × △ □ from her outwards, each pair H1 MT ST D1 D2 D3 D4 H2
    // left to right. Counting rows from Omega-M, the first two pairs both marked are ❶❷ and the two
    // with an unmarked member ①②; then the spread above, with Omega-M north. Mid glitch stands just
    // inside the waymarks, far glitch on from there out to the wall.
    private static readonly PartyRole[] Priority =
    [
        PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA,
        PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer,
    ];

    // The Order pair each symbol is (LockonId.Playstation: × □ ○ △), rows ○ × △ □.
    private static readonly int[] RowPairs = [2, 0, 3, 1];

    protected override float WaveCannonMoveAt => 22.3f;
    protected override float WaveCannonRadius => 11f;
    protected override float FarWaveCannonRadius => 18.5f;

    private static int PriorityIndex(PartyRole role) => Array.IndexOf(Priority, role);

    // A pair left to right.
    private PartyRole[] Pair(int orderPair) => state.Order.List.Skip(orderPair * 2).Take(2).OrderBy(PriorityIndex).ToArray();

    private bool HasUnmarked(int orderPair) => state.FirstMissing / 2 == orderPair || state.SecondMissing / 2 == orderPair;

    private PartyRole Unmarked(int orderPair)
        => state.Order.List[state.FirstMissing / 2 == orderPair ? state.FirstMissing : state.SecondMissing];

    protected override IAiMove Lineup() => AiMove.Create(
            new(-2, -18), new(2, -18),
            new(-2, -15), new(2, -15),
            new(-2, -13), new(2, -13),
            new(-2, -11), new(2, -11))
        .Assignments(RowPairs.SelectMany(Pair).ToArray())
        .ApplyPositions(state.NewNorthA.Apply);

    protected override IReadOnlyList<PartyRole> WaveCannonAssignments()
    {
        var marked = RowPairs.Where(p => !HasUnmarked(p)).Select(Pair).ToArray();     // ❶ ❷
        var half = RowPairs.Where(HasUnmarked).ToArray();                              // ① ②
        var halfUnmarked = half.Select(Unmarked).ToArray();
        var halfMarked = half.Select(p => Pair(p).Single(r => r != Unmarked(p))).ToArray();
        return
        [
            marked[0][0],     // N   ❶左
            halfUnmarked[0],  // NE  ①無
            marked[1][1],     // E   ❷右
            halfMarked[1],    // SE  ②
            marked[0][1],     // S   ❶右
            halfMarked[0],    // SW  ①
            marked[1][0],     // W   ❷左
            halfUnmarked[1],  // NW  ②無
        ];
    }

    protected override IAiMove KnockbackPosition()
    {
        return AiMove.Create(
                         Enumerable.Range(0, 8)
                                   .Select(i => (Vector2?)AtAngle(i * Eighth + Sixteenth, KnockbackRadius))
                                   .ToArray()
                     )
                     .Assignments(WaveCannonAssignments())
                     .ApplyPositions(state.NewNorthA.Apply);
    }

    protected override IAiMove TowerPositions()
    {
        var towers = (state.GlitchType == GlitchType.Mid ? MidTowers : FarTowers)
                     .Select(t => (Angle: t.Degrees * MathF.PI / 180f + state.AdjustedNorthA.RadiansFromNorth,
                                   t.MinPlayers))
                     .ToArray();
        var players = Enumerable.Range(0, 8)
                                .Select(i => state.NewNorthA.RadiansFromNorth + i * Eighth + Sixteenth)
                                .ToArray();
        var chosen = players.Select(angle => ClosestTowerNotBehind(angle, towers)).ToArray();
        var spots = new Vector2?[8];
        for (var i = 0; i < 8; i++)
            spots[i] = TowerSpot(towers[chosen[i]], players[i], towers[chosen[(i + 4) % 8]].Angle);
        return AiMove.Create(spots).Assignments(WaveCannonAssignments());
    }

    protected override RoleList BuildMarkingsOrder(SimParty party)
    {
        if (selfMark) return SelfMarkedOrder(party);

        var rest = state.HelloWorldJumpOrder.List
                        .OrderBy(role => state.DynamisTargets.Contains(role) ? 0 : 1)
                        .ToList();
        return new RoleList(party,
        [
            state.HandBait[0], state.HandBait[1], rest[0], rest[1], rest[2], rest[3],
            state.HelloWorldTargets[0], state.HelloWorldTargets[1],
        ]);
    }

    // attack1 to attack4 in the order they marked themselves, then the other two without Hello World
    // (attack5, attack6 or unmarked), then near and far world.
    private RoleList SelfMarkedOrder(SimParty party)
    {
        selfMarks.Clear();
        var pressing = SelfMarkRng()
                       .Shuffle(state.DynamisTargets.List.Where(r => !state.HelloWorldTargets.Contains(r)));
        for (var i = 0; i < pressing.Count; i++)
            selfMarks.Add((pressing[i], AttackSigns.Concat(new[] { Sign.Attack6 }).ElementAt(i)));
        var numbered = pressing.Take(4).ToList();
        var rest = Enum.GetValues<PartyRole>()
                       .Where(r => !numbered.Contains(r) && !state.HelloWorldTargets.Contains(r))
                       .OrderBy(r => pressing.Contains(r) ? pressing.ToList().IndexOf(r) : 99)
                       .ToList();
        return new RoleList(party, [.. numbered, .. rest, state.HelloWorldTargets[0], state.HelloWorldTargets[1]]);
    }

    // Seeded from the state the host sends, not a world stream: a peer replays this Ai in its own
    // world and has to deal the same numbers.
    private Rng SelfMarkRng()
        => new(state.Order.List.Concat(state.DynamisTargets.List).Aggregate(17, (hash, role) => unchecked(hash * 31 + (int)role)));

    protected override void PlaceMarkers(AiManager ai)
    {
        if (!selfMark)
        {
            base.PlaceMarkers(ai);
            return;
        }
        world.Events.Add(MarkersAt, world.Party.ClearMarks);
        var reactions = SelfMarkRng().Fork("presses");
        var at = MarkersAt + reactions.NextSingle() * FirstPressLatest;
        foreach (var (role, sign) in selfMarks)
        {
            world.Events.Add(at, () =>
            {
                if (world.Party.Get(role) is not { } member || !member.IsAlive()) return;
                if (world.Party.IsBotDriven(member)) world.Party.Mark(sign, member);
                else world.Announce($"{role}: your turn, mark yourself {sign}.");
            });
            at += GapBetweenPressesShortest + reactions.NextSingle() * (GapBetweenPressesLongest - GapBetweenPressesShortest);
        }
    }

    protected override Dictionary<PartyRole, Sign> MarkerMapping()
    {
        var marks = new Dictionary<PartyRole, Sign>();
        var next = 0;
        for (var i = 0; i < 5; i++)
            if (state.DynamisTargets.Contains(markingsOrder[i]))
                marks[markingsOrder[i]] = AttackSigns[next++];
        return marks;
    }

    // Lily Doll's macro (※オメガF基準), Omega-F north:
    //   　　①　　　②　　　l①~④ｱﾀｯｸﾏｰｶｰ
    //   　　　　　　　　　　l無職or⑤
    //   ③　　　　★　　④　l★ハロワファー / ◆ハロワニア
    //   　　　　◆　　　　　l北組①②③★
    //   　　　⑤　無　　　　l南組④⑤無◆★、③④★は回転方向で左右反転あり
    // attack1 north-west and attack2 north-east bait the arm lasers; attack3 and attack4 at the
    // west and east edges and the far world between the middle and attack4 swap sides with the
    // spinner; the near world south of the middle, attack5 and the unmarked at the south edge.
    protected override IAiMove HelloWorldPositions()
    {
        return AiMove.Create(
            new(-13.5f, -14.2f),
            new(13.5f, -14.2f),
            new(-19.5f, 0f),
            new(19.5f, 0f),
            new(-3.5f, 19f),
            new(3.5f, 19f),
            new(0f, 10.5f),
            new(9.5f, 0f)
        )
        .Assignments(markingsOrder.List)
        .ApplyPositions(MirrorThirdFourthAndFarWorld, state.NewNorthB.Apply);
    }

    private void MirrorThirdFourthAndFarWorld(IAiPositions move)
    {
        if (state.SpinnerRotation.Mul > 0) return;
        move.MultiplyX(2, -1f);
        move.MultiplyX(3, -1f);
        move.MultiplyX(7, -1f);
    }

    private static int ClosestTowerNotBehind(float playerAngle, (float Angle, int MinPlayers)[] towers)
    {
        var best = -1;
        var bestSteps = int.MaxValue;
        for (var i = 0; i < towers.Length; i++)
        {
            var steps = (int)MathF.Round(MathF.Abs(SignedDelta(towers[i].Angle, playerAngle)) / Sixteenth);
            if (steps == 0) continue;
            var better = steps < bestSteps
                         || (steps == bestSteps && towers[i].MinPlayers > towers[best].MinPlayers);
            if (!better) continue;
            best = i;
            bestSteps = steps;
        }
        return best;
    }

    private Vector2 TowerSpot((float Angle, int MinPlayers) tower, float playerAngle, float partnerTowerAngle)
    {
        var centre = AtAngle(tower.Angle, TowerRingRadius);
        if (state.GlitchType == GlitchType.Mid)
        {
            if (tower.MinPlayers == 1) return centre;
            var side = SignedDelta(playerAngle, tower.Angle) > 0 ? 1f : -1f;
            var clockwiseTangent = new Vector2(MathF.Cos(tower.Angle), MathF.Sin(tower.Angle));
            return centre + clockwiseTangent * (PairTowerSpread * side);
        }

        var away = Vector2.Normalize(centre - AtAngle(partnerTowerAngle, TowerRingRadius));
        var spot = centre + away * FarTowerPush;
        return spot.Length() > MaxStandRadius ? Vector2.Normalize(spot) * MaxStandRadius : spot;
    }

    private static float SignedDelta(float a, float b)
    {
        var delta = (a - b) % (2f * MathF.PI);
        if (delta > MathF.PI) delta -= 2f * MathF.PI;
        if (delta <= -MathF.PI) delta += 2f * MathF.PI;
        return delta;
    }

    private static Vector2 AtAngle(float radiansFromNorth, float radius)
    {
        return new Vector2(MathF.Sin(radiansFromNorth) * radius, -MathF.Cos(radiansFromNorth) * radius);
    }
}
