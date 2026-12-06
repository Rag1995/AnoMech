using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P5Sigma;

public sealed class TopP5SigmaJpAi : TopP5SigmaAi
{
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

    public override string Name => "JP · Lily Doll (22.5°)";
    public override string? Group => "JP";

    protected override IReadOnlyList<PartyRole> WaveCannonAssignments()
    {
        return
        [
            state.FullPair(0).left,
            state.HalfPair(0).baiting,
            state.FullPair(1).right,
            state.HalfPair(1).marked,
            state.FullPair(0).right,
            state.HalfPair(0).marked,
            state.FullPair(1).left,
            state.HalfPair(1).baiting,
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
        var rest = state.HelloWorldJumpOrder.List
                        .OrderBy(role => state.DynamisTargets.Contains(role) ? 0 : 1)
                        .ToList();
        return new RoleList(party,
        [
            state.HandBait[0], state.HandBait[1], rest[0], rest[1], rest[2], rest[3],
            state.HelloWorldTargets[0], state.HelloWorldTargets[1],
        ]);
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

    protected override IReadOnlyList<PartyRole> OmegaFOrder()
    {
        return
        [
            markingsOrder[0], markingsOrder[1], markingsOrder[2], markingsOrder[7],
            markingsOrder[3], markingsOrder[4], markingsOrder[5], markingsOrder[6],
        ];
    }

    protected override IAiMove RearLasersPrePosition()
    {
        return AiMove.Create(
            new(6.5f, -17),
            new(6.5f, -17),
            new(6.5f, -17),
            new(6.5f, -17),
            new(-6.5f, 17),
            new(-6.5f, 17),
            new(-6.5f, 17),
            new(-6.5f, 17)
        )
        .Assignments(OmegaFOrder())
        .ApplyPositions(SpinnerRotation, state.NewNorthB.Apply);
    }

    protected override IAiMove AdjustForLegs()
    {
        return state.OmegaFAttack == OmegaAttack.Staff
            ? AiMove.Create().NaturalOrder()
            : AiMove.Create(
                new(2f, -18f),
                new(2f, -18f),
                new(2f, -18f),
                new(2f, -18f),
                new(-2f, 18f),
                new(-2f, 18f),
                new(-2f, 18f),
                new(-2f, 18f)
            )
            .Assignments(OmegaFOrder())
            .ApplyPositions(SpinnerRotation, state.NewNorthB.Apply);
    }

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
