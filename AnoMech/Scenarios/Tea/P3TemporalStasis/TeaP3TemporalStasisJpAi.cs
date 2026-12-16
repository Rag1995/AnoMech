using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P3TemporalStasis;

public sealed class TeaP3TemporalStasisJpAi : IScenarioAi<TeaP3TemporalStasisState>
{
    public string Name => "JP · Lily Doll";
    public string? Group => "JP";

    private const float Exact = 0f;
    private const float RobotX = TeaP3TemporalStasisState.RobotOffset;
    private const float BesideRobot = 2.2f;
    private const float NumberWaymark = 13.7f;
    private const float OuterEdge = 18.5f;
    private const float LightningEdge = 19.0f;
    private const float LightningApart = 1.6f;

    private TeaP3TemporalStasisState state = null!;

    public void Run(TeaP3TemporalStasisState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => AiMove.All(new Vector2(0f, 6f)));
        ai.Move(1.2f, Positions, Exact, arrivalTime: TeaP3TemporalStasisScenario.TimeStops - 0.8f);
    }

    private IAiMove Positions()
    {
        var justiceSide = state.BruteJusticeWest ? -1f : 1f;
        var spots = new Vector2?[8];
        var lightning = 0;
        foreach (var role in PerRole.All)
        {
            var support = TeaP3TemporalStasisState.IsSupport(role);
            var high = support ? -BesideRobot : BesideRobot;
            spots[(int)role] = state.DebuffOf(role) switch
            {
                StasisDebuff.None => new Vector2(-RobotX, high),
                StasisDebuff.HouseArrest => new Vector2(RobotX, high),
                StasisDebuff.RestrainingOrder => BlueSpot(support ? -1f : 1f, justiceSide),
                _ => new Vector2(justiceSide * LightningEdge, (lightning++ == 0 ? -1f : 1f) * LightningApart),
            };
        }
        return AiMove.Create(spots).NaturalOrder();
    }

    private static Vector2 BlueSpot(float side, float justiceSide) =>
        new(side * (side == justiceSide ? OuterEdge : NumberWaymark), 0f);
}
