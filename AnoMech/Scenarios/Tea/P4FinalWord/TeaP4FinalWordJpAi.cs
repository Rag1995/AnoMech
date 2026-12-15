using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P4FinalWord;

public sealed class TeaP4FinalWordJpAi : IScenarioAi<TeaP4FinalWordState>
{
    public string Name => "JP · Lily Doll";
    public string? Group => "JP";

    private const float Exact = 0f;
    private const float StepLead = 0.12f;
    private const float StepBack = 0.4f;
    private static readonly Vector2 Step = new(0f, -1.5f);

    private static readonly Vector2 WaymarkFour = new(-13.7f, 0f);
    private static readonly Vector2 WaymarkTwo = new(13.7f, 0.13f);
    private static readonly Vector2 WaymarkTwoLeft = new(11.2f, 0.1f);
    private static readonly Vector2 MarchedToWaymarkFour = new(-8.8f, 0.1f);

    private const int SupportCount = 4;
    private static readonly Vector2 SupportStack = new(0f, -6f);
    private static readonly Vector2 DpsStack = new(0f, 6f);

    private static readonly Vector2?[] SpreadByRole =
    [
        new Vector2(-4f, -10f), new Vector2(4f, -10f),
        new Vector2(-9f, -2f), new Vector2(9f, -2f),
        new Vector2(-5f, 9f), new Vector2(5f, 9f),
        new Vector2(-14f, 8f), new Vector2(14f, 8f),
    ];

    private TeaP4FinalWordState state = null!;
    private AiManager ai = null!;

    public void Run(TeaP4FinalWordState stateParam, SimWorld world)
    {
        state = stateParam;
        ai = new AiManager(world);

        ai.Move(0.3f, () => AiMove.All(new Vector2(8f, 0f)));
        ai.Move(5.0f, () => ByDebuff(BeforeMarch), Exact);
        if (state.FirstMotion) StepThrough(TeaP4FinalWordScenario.FirstOrdained, BeforeMarch);
        else StepThrough(TeaP4FinalWordScenario.SecondOrdained, AfterMarch);
        for (var k = 0; k < TeaP4FinalWordScenario.OpticalSights.Length; k++)
        {
            var stack = (k == 0) == state.StackFirst;
            var from = k == 0 ? TeaP4FinalWordScenario.SecondOrdained + 0.5f : TeaP4FinalWordScenario.Reprobations[0] + 0.7f;
            ai.Move(from, () => stack ? StackByGroup() : AiMove.Create(SpreadByRole).NaturalOrder(), Exact,
                arrivalTime: TeaP4FinalWordScenario.Reprobations[k] - 0.3f);
        }
    }

    private void StepThrough(float at, System.Func<FinalWordDebuff, Vector2> spot)
    {
        ai.Move(at - StepLead, () => ByDebuff(d => spot(d) + Step), Exact);
        ai.Move(at + StepBack, () => ByDebuff(spot), Exact);
    }

    private static Vector2 BeforeMarch(FinalWordDebuff debuff) => debuff switch
    {
        FinalWordDebuff.LightBeacon => WaymarkFour,
        FinalWordDebuff.DarkBeacon => WaymarkTwo,
        _ => WaymarkTwoLeft,
    };

    private static Vector2 AfterMarch(FinalWordDebuff debuff) => debuff switch
    {
        FinalWordDebuff.LightBeacon => WaymarkFour,
        FinalWordDebuff.DarkBeacon => WaymarkTwo,
        _ => MarchedToWaymarkFour,
    };

    private static IAiMove StackByGroup()
    {
        var spots = new Vector2?[8];
        foreach (var role in PerRole.All) spots[(int)role] = (int)role < SupportCount ? SupportStack : DpsStack;
        return AiMove.Create(spots).NaturalOrder();
    }

    private IAiMove ByDebuff(System.Func<FinalWordDebuff, Vector2> spot)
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
