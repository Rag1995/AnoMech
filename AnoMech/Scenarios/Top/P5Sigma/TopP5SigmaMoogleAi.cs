using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P5Sigma;

// B站莫古力 (the Bilibili moogle strat, CN PF), ported from YS6720/AnoMechTL's "打法 莫古力" and the
// knockback and towers it inherits from Knucklesssss/AnoMech-TW's tuuufless: everyone a step
// clockwise of their waymark for the knockback, then the tower that gap reaches. Priority HTDH.
public sealed class TopP5SigmaMoogleAi : TopP5SigmaAi
{
    public override string Name => "B站莫古力";
    public override string? Group => "CN";
    protected override float WaveCannonMoveAt => 22.3f;

    private static readonly PartyRole[] Priority =
    [
        PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA,
        PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer,
    ];

    private static int PriorityIndex(PartyRole role) => Array.IndexOf(Priority, role);

    private PartyRole[] Pair(int index) => state.Order.List.Skip(index * 2).Take(2).OrderBy(PriorityIndex).ToArray();

    // In front of Omega-M, two rows of the four symbols, west to east ● X ▲ ■ (pairs 2, 0, 3, 1).
    private static readonly int[] LineupColumns = [2, 0, 3, 1];

    protected override IAiMove Lineup() => AiMove.Create(
        new(-6, -15), new(-6, -13), new(-2, -15), new(-2, -13),
        new(2, -15), new(2, -13), new(6, -15), new(6, -13))
        .Assignments(LineupColumns.SelectMany(Pair).ToArray())
        .ApplyPositions(state.NewNorthA.Apply);

    protected override IReadOnlyList<PartyRole> WaveCannonAssignments()
    {
        var full = Enumerable.Range(0, 4).Where(i => i != state.FirstMissing / 2 && i != state.SecondMissing / 2).ToArray();
        var a = Pair(full[0]);
        var b = Pair(full[1]);
        var missing = new[] { state.FirstMissing, state.SecondMissing }
            .OrderBy(index => Array.IndexOf(LineupColumns, index / 2)).ToArray();
        var west = missing[0];
        var east = missing[1];
        return [a[0], state.Order[east], b[1], state.Order[west ^ 1],
            a[1], state.Order[east ^ 1], b[0], state.Order[west]];
    }

    protected override RoleList BuildMarkingsOrder(SimParty party)
    {
        var candidates = Priority.Where(r => !state.HelloWorldTargets.List.Contains(r)).ToArray();
        var attacks = candidates.Where(state.DynamisTargets.List.Contains).ToArray();
        var idle = candidates.Where(r => !attacks.Take(4).Contains(r))
            .OrderBy(r => state.DynamisTargets.List.Contains(r) ? 0 : 1).ToArray();
        return new(party, [attacks[1], attacks[0], attacks[2], idle[1], idle[0], attacks[3],
            state.HelloWorldTargets[0], state.HelloWorldTargets[1]]);
    }

    protected override Dictionary<PartyRole, Sign> MarkerMapping()
    {
        var signs = new Dictionary<PartyRole, Sign>
        {
            [markingsOrder[1]] = Sign.Attack1, [markingsOrder[0]] = Sign.Attack2,
            [markingsOrder[2]] = Sign.Attack3, [markingsOrder[5]] = Sign.Attack4,
        };
        var attack = 0;
        var ignore = 0;
        foreach (var role in markingsOrder.List.Skip(3).Take(2).OrderBy(PriorityIndex))
            signs[role] = state.DynamisTargets.List.Contains(role)
                ? (attack++ == 0 ? Sign.Attack5 : Sign.Attack6)
                : (ignore++ == 0 ? Sign.Ignore1 : Sign.Ignore2);
        return signs;
    }

    protected override IAiMove HelloWorldPositions() => AiMove.Create(
        new(13.5f, -14.2f), new(19.5f, 0), new(-13.5f, -14.2f),
        new(-4, 19), new(4, 19), new(-19.5f, 0), new(0, 10), new(-10, 0))
        .Assignments(markingsOrder.List).ApplyPositions(p => p.MultiplyX(-state.SpinnerRotation.Mul), state.NewNorthB.Apply);

    // ---- Knockback and towers ---------------------------------------------------------------------

    protected override IAiMove KnockbackPrePosition() => BetweenTheTwoWaymarks(4f);

    protected override IAiMove KnockbackPosition() => BetweenTheTwoWaymarks(1.7f);

    protected override IAiMove TowerPositions()
    {
        var towers = state.GlitchType == GlitchType.Mid ? MidGlitchTowerForEachGap : FarGlitchTowerForEachGap;
        return AiMove.Create(towers.Select((t, i) => (Vector2?)(state.GlitchType == GlitchType.Far ? FarTowerWallPosition(i) : t)).ToArray())
            .Assignments(WaveCannonAssignments())
            .ApplySwaps(ToTowerRelativeClockSpot)
            .ApplyPositions(state.AdjustedNorthA.Apply);
    }

    private IAiMove BetweenTheTwoWaymarks(float radius) =>
        AiMove.Create(Enumerable.Range(0, 8).Select(i => (Vector2?)Gap(i, radius)).ToArray())
            .Assignments(WaveCannonAssignments())
            .ApplySwaps(ToTowerRelativeClockSpot)
            .ApplyPositions(state.AdjustedNorthA.Apply);

    private static Vector2 FarTowerWallPosition(int index)
    {
        var tower = FarGlitchTowerForEachGap[index];
        var partnerTower = FarGlitchTowerForEachGap[(index + 4) % 8];
        var outward = Vector2.Normalize(tower - partnerTower);
        var projection = Vector2.Dot(tower, outward);
        var radius = TopConstants.Geometry.ArenaRadius - 0.5f;
        var distance = MathF.Sqrt(projection * projection + radius * radius - tower.LengthSquared()) - projection;
        return tower + outward * distance;
    }

    private void ToTowerRelativeClockSpot(IAiRoles s) => s.Offset(state.AdjustedNorthA.Index() - state.NewNorthA.Index());

    // Gap i is between waymark i and waymark i+1: one eighth clockwise of your own waymark.
    private static Vector2 Gap(int index, float radius) => Ray(MathF.PI / 4f * index + MathF.PI / 8f, radius);

    private static Vector2 Waymark(int index, float radius) => Ray(MathF.PI / 4f * index, radius);

    private static Vector2 Ray(float clockwiseFromNorth, float radius) =>
        new(MathF.Sin(clockwiseFromNorth) * radius, -MathF.Cos(clockwiseFromNorth) * radius);

    private const float TowerRadius = 17f;

    // Mid glitch puts its six towers on the gaps: each gap reaches left or right, two-player tower first.
    private static readonly Vector2[] MidGlitchTowerForEachGap =
    [
        Gap(7, TowerRadius), Gap(2, TowerRadius), Gap(3, TowerRadius), Gap(2, TowerRadius),
        Gap(5, TowerRadius), Gap(4, TowerRadius), Gap(5, TowerRadius), Gap(0, TowerRadius),
    ];

    // Far glitch puts its five towers on the waymarks: each gap takes the one either side.
    private static readonly Vector2[] FarGlitchTowerForEachGap =
    [
        Waymark(0, TowerRadius), Waymark(2, TowerRadius), Waymark(3, TowerRadius), Waymark(3, TowerRadius),
        Waymark(5, TowerRadius), Waymark(5, TowerRadius), Waymark(6, TowerRadius), Waymark(0, TowerRadius),
    ];
}
