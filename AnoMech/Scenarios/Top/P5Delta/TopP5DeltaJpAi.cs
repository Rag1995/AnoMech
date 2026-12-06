using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using static AnoMech.Scenarios.Top.TopConstants.Geometry;

namespace AnoMech.Scenarios.Top.P5Delta;

public sealed class TopP5DeltaJpAi : TopP5DeltaAi
{
    public override string Name => "JP · Lily Doll (Hamukatsu)";
    public override string? Group => "JP";

    private float SwivelSafeMul => state.SwivelCannonSide.Mul * state.EyeSpawn.Mul;

    protected override IAiMove HyperPulseBaitArms()
    {
        var arms = ArmUnitPlacements
                   .Select((placement, i) => (Vector2?)placement.MoveForward(0.5f)
                                                                .RotateAroundOrigin(
                                                                    0.15f * state.ArmRotations[i].Mul * state.EyeSpawn.Mul)
                                                                .Position2)
                   .ToArray();
        return AiMove.Create(
            arms[0],
            arms[1],
            new Vector2(0f, -5f),
            new Vector2(0f, 5f),
            arms[2],
            arms[3],
            arms[4],
            arms[5]
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(Swap01, Swap45)
        .ApplyPositions(AdjustEyePosition);
    }

    protected override IAiMove SwivelDodge()
    {
        return AiMove.Create(
            new(-14.6f, 12.2f),
            new(0f, 7f),
            new(1.7f, 19f),
            new(-3.2f, 15.5f),
            new(16f, 10.5f),
            new(-19f, 1f),
            new(10f, -1f),
            new(9f, 15.6f)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(HelloWorldSeats, Swap45, EyeSideInnerNearToFinalOmega, SafeOuterNearStays)
        .ApplyPositions(SwivelSafeSide, AdjustEyePosition);
    }

    protected override void ScheduleTetherBreak(AiManager ai)
    {
        ai.Move(49.5f, OuterNearJoinsPartner);
    }

    protected override void ScheduleEnding(AiManager ai)
    {
        ai.Move(57f, GatherAfterHelloWorld);
        ai.Move(57.2f, TankForward);
        ai.Move(61f, InnerNearBreakLast);
    }

    private IAiMove OuterNearJoinsPartner()
    {
        return AiMove.Create(
            null, null, null, null, null, null,
            new(9.2f, 15.2f),
            null
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(HelloWorldSeats, Swap45, EyeSideInnerNearToFinalOmega, SafeOuterNearStays)
        .ApplyPositions(SwivelSafeSide, AdjustEyePosition);
    }

    private IAiMove GatherAfterHelloWorld()
    {
        return AiMove.Create(
            new(-0.7f, 5.7f),
            new(-0.7f, 6.5f),
            new(-0.7f, 7.3f),
            new(0.7f, 5.7f),
            new(7f, 1.2f),
            new(-7f, 0.5f),
            new(0.7f, 6.5f),
            new(0.7f, 7.3f)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(HelloWorldSeats, Swap45, EyeSideInnerNearToFinalOmega, SafeOuterNearStays)
        .ApplyPositions(SwivelSafeSide, AdjustEyePosition);
    }

    private IAiMove InnerNearBreakLast()
    {
        return AiMove.Create(
            null, null, null, null,
            new(3.5f, 2.7f),
            new(-3.5f, 2.5f),
            null, null
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(HelloWorldSeats, Swap45, EyeSideInnerNearToFinalOmega, SafeOuterNearStays)
        .ApplyPositions(SwivelSafeSide, AdjustEyePosition);
    }

    private void HelloWorldSeats(IAiRoles s)
    {
        s.ByRole(state.TetherOrder[0], state.FarWorldRole);
        s.ByRole(state.FarWorldTetherIndex == 1 ? state.TetherOrder[0] : state.TetherOrder[1], state.NearWorldRole);
    }

    private void EyeSideInnerNearToFinalOmega(IAiRoles s)
    {
        if (state.EyeSpawn.Mul < 0)
            s.ByPosition(4, 5);
    }

    private void SafeOuterNearStays(IAiRoles s)
    {
        if (SwivelSafeMul < 0)
            s.ByPosition(6, 7);
    }
}
