using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P4FateBeta;

public sealed class TeaP4FateBetaJpAi : IScenarioAi<TeaP4FateBetaState>
{
    public string Name => "JP · Lily Doll";
    public string? Group => "JP";

    private const float Exact = 0f;

    private static readonly Vector2 WestOfWaymarkOne = new(-8.9f, -16.0f);
    private static readonly Vector2 EastOfWaymarkTwo = new(15.0f, 0.1f);
    private static readonly Vector2 WaymarkTwoUpperLeft = new(11.7f, -2.0f);
    private static readonly Vector2 WaymarkTwoLeft = new(11.2f, 0.1f);
    private static readonly Vector2 WaymarkTwoLowerLeft = new(11.7f, 2.2f);

    private static readonly Vector2 NorthEdge = new(0f, -18.5f);
    private static readonly Vector2 EastEdge = new(18.8f, 0f);
    private static readonly Vector2 WestEdge = new(-18.8f, 0f);
    private static readonly Vector2 SouthEdge = new(0f, 18.5f);

    private static readonly Vector2 WaymarkA = new(0f, -5.9f);
    private static readonly Vector2 WaymarkC = new(0f, 5.95f);

    private const float SpreadCentre = 9.25f;
    private const float SpreadStep = 7.5f;
    private const float SacramentInside = 0.9f;

    private TeaP4FateBetaState state = null!;

    public void Run(TeaP4FateBetaState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, GatherSouth);
        ai.Move(36.5f, () => ByDebuff(LilyDollSpot), Exact);
        ai.Move(TeaP4FateBetaScenario.ForcedMarch + TeaP4FateBetaScenario.ForcedMarchSeconds + 0.1f, () => ByDebuff(EdgeSpot), Exact);
        ai.Move(TeaP4FateBetaScenario.Jumps + 1.1f, () => state.Stack ? ByDebuff(StackSpot) : SpreadAroundSacrament(), Exact,
            arrivalTime: TeaP4FateBetaScenario.Reprobation - 0.2f);
        ai.Move(TeaP4FateBetaScenario.Reprobation + 0.7f, () => AiMove.All(SacramentLanding() * SacramentInside), Exact,
            arrivalTime: TeaP4FateBetaScenario.Sacrament - 0.3f);
    }

    private static IAiMove GatherSouth() => AiMove.Create(
            new Vector2(0f, 12f), new Vector2(1.5f, 12.5f), new Vector2(-1.5f, 12.5f), new Vector2(3f, 13f),
            new Vector2(-3f, 13f), new Vector2(0.8f, 14f), new Vector2(-0.8f, 14f), new Vector2(0f, 15f))
        .NaturalOrder();

    private static Vector2 LilyDollSpot(FateBetaDebuff debuff) => debuff switch
    {
        FateBetaDebuff.LightBeacon => WestOfWaymarkOne,
        FateBetaDebuff.DarkBeacon => EastOfWaymarkTwo,
        FateBetaDebuff.DarkUntethered => WaymarkTwoLeft,
        FateBetaDebuff.DarkFarTether => WaymarkTwoLowerLeft,
        _ => WaymarkTwoUpperLeft,
    };

    private static Vector2 EdgeSpot(FateBetaDebuff debuff) => debuff switch
    {
        FateBetaDebuff.DarkBeacon => EastEdge,
        FateBetaDebuff.DarkUntethered => WestEdge,
        FateBetaDebuff.DarkFarTether => SouthEdge,
        _ => NorthEdge,
    };

    private static Vector2 StackSpot(FateBetaDebuff debuff) => TeaP4FateBetaState.IsLight(debuff) ? WaymarkA : WaymarkC;

    private const int WesternmostAlexander = 0;
    private const int EasternmostAlexander = 3;

    private Vector2 SacramentLanding() => state.SacramentClone switch
    {
        WesternmostAlexander => EastEdge,
        EasternmostAlexander => WestEdge,
        _ => SouthEdge,
    };

    private IAiMove SpreadAroundSacrament()
    {
        var outward = Vector2.Normalize(SacramentLanding());
        var across = new Vector2(-outward.Y, outward.X);
        var centre = outward * SpreadCentre;
        (float Out, float Across)[] grid =
            [(-1f, -1f), (-1f, 0f), (-1f, 1f), (0f, -1f), (0f, 1f), (1f, -1f), (1f, 0f), (1f, 1f)];
        return AiMove.Create(grid.Select(g => (Vector2?)(centre + (outward * g.Out + across * g.Across) * SpreadStep)).ToArray())
            .NaturalOrder();
    }

    private IAiMove ByDebuff(System.Func<FateBetaDebuff, Vector2> spot)
    {
        var roles = new List<PartyRole>();
        var spots = new List<Vector2?>();
        foreach (var role in PerRole.All)
        {
            roles.Add(role);
            spots.Add(spot(state.DebuffOf(role)));
        }
        return AiMove.Create(spots.ToArray()).Assignments(roles);
    }
}
