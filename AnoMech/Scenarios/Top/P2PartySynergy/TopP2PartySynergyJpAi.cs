using System;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P2PartySynergy;

public class TopP2PartySynergyJpAi : IScenarioAi<TopP2PartySynergyState>
{
    public string Name => "JP · Lily Doll";
    public string Group => "JP";

    private TopP2PartySynergyState state = null!;

    public void Run(TopP2PartySynergyState s, SimWorld world)
    {
        state = s;
        var ai = new AiManager(world);
        ai.Move(1f, TwoColumns, jitter: 0.7f);
        ai.Move(11f, AttackDodge, arrivalTime: 14.8f);
        ai.Move(16f, SpreadPositions, arrivalTime: 21.5f);
        ai.Move(23f, KnockbackPositions, arrivalTime: 28.4f);
        ai.Move(30f, StackPositions, arrivalTime: 33f);
    }

    private static readonly PartyRole[] LeftColumn =
        [PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps];

    private static readonly PartyRole[] RightColumn =
        [PartyRole.ShieldHealer, PartyRole.OffTank, PartyRole.MeleeDpsB, PartyRole.CasterDps];

    private static readonly int[] SymbolToRowNorthToSouth = [1, 3, 0, 2];

    private IAiMove TwoColumns()
    {
        return AiMove.Create(
            new(-4, -3.6f),
            new(4, -3.6f),
            new(-4, -1.2f),
            new(4, -1.2f),
            new(-4, 1.2f),
            new(4, 1.2f),
            new(-4, 3.6f),
            new(4, 3.6f)
        ).Assignments(
        [
            LeftColumn[0], RightColumn[0],
            LeftColumn[1], RightColumn[1],
            LeftColumn[2], RightColumn[2],
            LeftColumn[3], RightColumn[3],
        ]);
    }

    private IAiMove AttackDodge()
    {
        return AiMove.All(new(0, -1f))
                     .ApplyPositions(
                         AttackSafeCardinal,
                         AttackSafeSpot
                     );
    }

    private IAiMove SpreadPositions()
    {
        return AiMove.Create(
                         new(-11, -16),
                         new(11, -16),
                         new(-11, -5.5f),
                         new(11, -5.5f),
                         new(-11, 5.5f),
                         new(11, 5.5f),
                         new(-11, 16),
                         new(11, 16)
                     )
                     .Assignments(state.Order.List)
                     .ApplySwaps(SplitPairsByColumn, SortRowsCircleCrossTriangleSquare, ReverseRightRowsOnFarGlitch)
                     .ApplyPositions(GlitchGeometry, state.NewNorthA.Apply);
    }

    private IAiMove KnockbackPositions()
    {
        return AiMove.Create(
                         new(-2, 0),
                         new(2, 0),
                         new(-2, 0),
                         new(2, 0),
                         new(-2, 0),
                         new(2, 0),
                         new(-2, 0),
                         new(2, 0)
                     )
                     .Assignments(state.Order.List)
                     .ApplySwaps(SplitPairsByColumn, SortRowsCircleCrossTriangleSquare, ReverseRightRowsOnFarGlitch,
                         SwapPairFarthestFromEyeOnSameSideStacks)
                     .ApplyPositions(AdjustKbForGlitch, state.NewNorthB.Apply);
    }

    private IAiMove StackPositions()
    {
        return AiMove.Create(
                         new(-15, 0),
                         new(15, 0),
                         new(-15, 0),
                         new(15, 0),
                         new(-15, 0),
                         new(15, 0),
                         new(-15, 0),
                         new(15, 0)
                     )
                     .Assignments(state.Order.List)
                     .ApplySwaps(SplitPairsByColumn, SortRowsCircleCrossTriangleSquare, ReverseRightRowsOnFarGlitch,
                         SwapPairFarthestFromEyeOnSameSideStacks)
                     .ApplyPositions(AdjustKbForGlitch, state.NewNorthB.Apply);
    }

    private void AttackSafeCardinal(IAiPositions move)
    {
        state.AttackDir.Rotate(1).Apply(move);
    }

    private void AttackSafeSpot(IAiPositions move)
    {
        float mul;
        if (state.AttackF == OmegaAttack.Legs)
            mul = state.AttackM == OmegaAttack.Sword ? 2.5f : -2.5f;
        else
            mul = state.AttackM == OmegaAttack.Sword ? -17f : -10f;
        move.Multiply(mul);
    }

    private static void SplitPairsByColumn(IAiRoles s)
    {
        for (var pair = 0; pair < 4; pair++)
        {
            var west = s.RoleAt(2 * pair);
            var east = s.RoleAt(2 * pair + 1);
            if (ShouldGoWest(east, west))
                s.ByPosition(2 * pair, 2 * pair + 1);
        }
    }

    private static bool ShouldGoWest(PartyRole candidate, PartyRole other)
    {
        var candidateLeft = IsLeftColumn(candidate);
        if (candidateLeft != IsLeftColumn(other))
            return candidateLeft;
        var candidateIsUpper = ColumnRow(candidate) < ColumnRow(other);
        return candidateLeft ? candidateIsUpper : !candidateIsUpper;
    }

    private static void SortRowsCircleCrossTriangleSquare(IAiRoles s)
    {
        var order = new int[8];
        for (var symbol = 0; symbol < 4; symbol++)
        {
            order[2 * symbol] = 2 * SymbolToRowNorthToSouth[symbol];
            order[2 * symbol + 1] = 2 * SymbolToRowNorthToSouth[symbol] + 1;
        }
        s.Reorder(order);
    }

    private void ReverseRightRowsOnFarGlitch(IAiRoles s)
    {
        if (state.Glitch == GlitchType.Far)
        {
            s.ByPosition(1, 7);
            s.ByPosition(3, 5);
        }
    }

    private void GlitchGeometry(IAiPositions move)
    {
        if (state.Glitch == GlitchType.Far)
        {
            var mul = 18f / 11;
            move.MultiplyX(2, mul);
            move.MultiplyX(3, mul);
            move.MultiplyX(4, mul);
            move.MultiplyX(5, mul);
        }
    }

    private void SwapPairFarthestFromEyeOnSameSideStacks(IAiRoles s)
    {
        var pos0 = s.PositionOf(state.Stacks[0]);
        var pos1 = s.PositionOf(state.Stacks[1]);
        if ((pos0 + pos1) % 2 != 0) return;
        var farthestFromEye = Math.Max(pos0, pos1);
        s.ByPosition(farthestFromEye, TetherPartner(farthestFromEye));
    }

    private int TetherPartner(int position)
    {
        return state.Glitch == GlitchType.Far ? 7 - position : position ^ 1;
    }

    private void AdjustKbForGlitch(IAiPositions move)
    {
        if (state.Glitch == GlitchType.Mid)
            for (var i = 0; i < 4; i++)
                move.Rotate(i * 2 + 1, MathF.PI / 2);
        else
            move.Multiply(19f / 15);
    }

    private static bool IsLeftColumn(PartyRole role) => Array.IndexOf(LeftColumn, role) >= 0;

    private static int ColumnRow(PartyRole role) =>
        IsLeftColumn(role) ? Array.IndexOf(LeftColumn, role) : Array.IndexOf(RightColumn, role);
}
