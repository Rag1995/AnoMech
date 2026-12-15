using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P4AlmightyJudgment;

public sealed class TeaP4AlmightyJudgmentJpAi : IScenarioAi<TeaP4AlmightyJudgmentState>
{
    public string Name => "JP · Lily Doll";
    public string? Group => "JP";

    private const float Exact = 0f;
    private const float GridStep = 8f;

    private static readonly Vector2[] DodgeSquare = [new(0f, 0f), new(8f, 0f), new(0f, 8f), new(8f, 8f)];

    private TeaP4AlmightyJudgmentState state = null!;

    public void Run(TeaP4AlmightyJudgmentState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => AiMove.All(new Vector2(4f, 4f)), Exact);
        ai.Move(TeaP4AlmightyJudgmentScenario.Reveals[2] + 0.6f, () => AiMove.All(StruckLast()), Exact);
        ai.Move(TeaP4AlmightyJudgmentScenario.Strikes[0] + 0.2f, () => AiMove.All(StruckFirst()), Exact);
    }

    private Vector2 StruckLast() => Dodge().Last;

    private Vector2 StruckFirst() => Dodge().First;

    private (Vector2 Last, Vector2 First) Dodge() =>
        (from last in DodgeSquare.Where(s => state.Wave(2).Contains(s))
         from first in DodgeSquare.Where(s => state.Wave(0).Contains(s))
         where Vector2.Distance(last, first) == GridStep
         select (last, first)).First();
}
