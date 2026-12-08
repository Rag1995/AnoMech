using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P3ColossalBlow;

public sealed class TopP3ColossalBlowJpAi : IScenarioAi<TopP3ColossalBlowState>
{
    public string Name => "JP · Lily Doll";
    public string? Group => "JP";

    private static readonly PartyRole[] Priority =
    [
        PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA,
        PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer,
    ];

    private const float EdgeRadius = 18.8f;
    private const float BehindTheOuterRingRadius = 15f;
    private const float SniperRadius = 16.5f;

    private static readonly float[] SpreadEdgeAngles = [280f, 200f, 160f, 80f];
    private static readonly float[] SpreadSniperAngles = [255f, 225f, 135f, 105f];
    private static readonly float[] PairEdgeAngles = [320f, 40f];
    private static readonly float[] PairSniperAngles = [345f, 15f];

    private TopP3ColossalBlowState state = null!;

    public void Run(TopP3ColossalBlowState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0.5f, () => ByRole(GatherSouthOfTheCentre));
        ai.Move(9.6f, () => ByRole(role => Spot(role, EdgeRadius, sniper: false)), jitter: 0.1f);
        ai.Move(18.6f, () => ByRole(role => Spot(role, BehindTheOuterRingRadius, sniper: false)), jitter: 0.1f);
        ai.Move(20.65f, () => ByRole(role => Spot(role, EdgeRadius, sniper: false)), jitter: 0.1f);
        ai.Move(26.7f, () => ByRole(role => Spot(role, SniperRadius, sniper: true)), jitter: 0.1f);
    }

    private static Vector3? GatherSouthOfTheCentre(PartyRole role) =>
        new Vector3((Array.IndexOf(Priority, role) - 3.5f) * 1.2f, 0f, 4f);

    private int NumberAmong(PartyRole role, SniperFodder fodder) =>
        Priority.Where(r => state.Fodder.TryGetValue(r, out var f) && f == fodder).ToList().IndexOf(role);

    private float Angle(PartyRole role, bool sniper)
    {
        if (!state.Fodder.TryGetValue(role, out var fodder)) return sniper ? PairSniperAngles[0] : PairEdgeAngles[0];
        var number = Math.Max(0, NumberAmong(role, fodder));
        return fodder == SniperFodder.Spread
            ? (sniper ? SpreadSniperAngles : SpreadEdgeAngles)[Math.Min(number, 3)]
            : (sniper ? PairSniperAngles : PairEdgeAngles)[Math.Min(number, 1)];
    }

    private Vector3 Spot(PartyRole role, float radius, bool sniper)
    {
        var angle = Angle(role, sniper) * MathF.PI / 180f;
        return state.Oriented(new Vector3(radius * MathF.Sin(angle), 0f, -radius * MathF.Cos(angle)));
    }

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
}
