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

    private sealed record Layout(float[] SpreadEdge, float[] SpreadSniper, float[] PairEdge, float[] PairSniper);

    private static readonly Layout NorthFirstLayout = new([280f, 200f, 160f, 80f], [255f, 225f, 135f, 105f], [320f, 40f], [345f, 15f]);
    private static readonly Layout SouthFirstLayout = new([260f, 220f, 140f, 100f], [285f, 195f, 165f, 75f], [340f, 20f], [315f, 45f]);

    private TopP3ColossalBlowState state = null!;

    public void Run(TopP3ColossalBlowState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0.5f, () => ByRole(GatherSouthOfTheCentre));
        ai.Move(12.2f, () => ByRole(role => Spot(role, EdgeRadius, sniper: false)), jitter: 0.1f);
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
        var layout = state.NorthFirst ? NorthFirstLayout : SouthFirstLayout;
        if (!state.Fodder.TryGetValue(role, out var fodder)) return sniper ? layout.PairSniper[0] : layout.PairEdge[0];
        var number = Math.Max(0, NumberAmong(role, fodder));
        return fodder == SniperFodder.Spread
            ? (sniper ? layout.SpreadSniper : layout.SpreadEdge)[Math.Min(number, 3)]
            : (sniper ? layout.PairSniper : layout.PairEdge)[Math.Min(number, 1)];
    }

    private Vector3 Spot(PartyRole role, float radius, bool sniper)
    {
        var angle = Angle(role, sniper) * MathF.PI / 180f;
        return new Vector3(radius * MathF.Sin(angle), 0f, -radius * MathF.Cos(angle));
    }

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
}
