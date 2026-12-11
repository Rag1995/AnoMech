using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea.P4FateAlpha;

// Lily Doll's TEA macro:
//   ■未来観測α ［ボス側安置］ 名誉罰 ／ ［対面側安置］左：集団罰＋他　右：加重罰
// The Defamation goes out toward the safe Alexander; the rest go to the far side, left and right as
// seen facing it. Through Ordained Motion everyone steps along their own line from the centre and
// back, which stays clear of the three Sacraments.
public sealed class TeaP4FateAlphaJpAi : IScenarioAi<TeaP4FateAlphaState>
{
    public string Name => "JP · Lily Doll";
    public string? Group => "JP";

    private const float Exact = 0f;
    // Out from the centre: the Defamation on the safe side, the party on the far side.
    private const float DefamationOut = 17.5f;
    private const float DefamationStep = 16.0f;
    private const float PartyOut = 17.5f;
    private const float PartyStep = 18.7f;
    // Either side of the far line.
    private const float Lateral = 3.5f;
    // A step starts this long before Ordained Motion lands, and turns back this long after.
    private const float StepLead = 0.12f;
    private const float StepBack = 0.4f;

    private TeaP4FateAlphaState state = null!;
    private AiManager ai = null!;

    public void Run(TeaP4FateAlphaState stateParam, SimWorld world)
    {
        state = stateParam;
        ai = new AiManager(world);

        ai.Move(0.3f, Gather);
        // Once the last Sacrament has shown which Alexander is safe.
        ai.Move(24.6f, () => Spots(stepped: false), Exact);
        if (state.FirstMotion) Step(TeaP4FateAlphaScenario.FirstOrdained);
        if (state.SecondMotion) Step(TeaP4FateAlphaScenario.SecondOrdained);
    }

    private void Step(float at)
    {
        ai.Move(at - StepLead, () => Spots(stepped: true), Exact);
        ai.Move(at + StepBack, () => Spots(stepped: false), Exact);
    }

    // South of Perfect Alexander through the projection.
    private static IAiMove Gather() => AiMove.Create(
            new Vector2(0f, 12f), new Vector2(1.5f, 12.5f), new Vector2(-1.5f, 12.5f), new Vector2(3f, 13f),
            new Vector2(-3f, 13f), new Vector2(0.8f, 14f), new Vector2(-0.8f, 14f), new Vector2(0f, 15f))
        .NaturalOrder();

    private IAiMove Spots(bool stepped)
    {
        var safe = state.SafeHeading;
        var defamation = Flat(Geometry.OnCompass(safe, stepped ? DefamationStep : DefamationOut));
        var far = Flat(Geometry.OnCompass(safe + 180f, stepped ? PartyStep : PartyOut));
        var left = far + Flat(Geometry.OnCompass(safe - 90f, Lateral));
        var right = far + Flat(Geometry.OnCompass(safe + 90f, Lateral));
        var roles = new List<PartyRole>();
        var spots = new List<Vector2?>();
        foreach (var role in PerRole.All)
        {
            roles.Add(role);
            spots.Add(state.DebuffOf(role) switch
            {
                FateAlphaDebuff.Defamation => defamation,
                FateAlphaDebuff.AggravatedAssault => right,
                _ => left,
            });
        }
        return AiMove.Create(spots.ToArray()).Assignments(roles);
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);
}
