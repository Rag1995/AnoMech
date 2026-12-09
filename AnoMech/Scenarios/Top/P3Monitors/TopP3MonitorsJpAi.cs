using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P3Monitors;

// Lily Doll's 検知式 monitors (TOP macro, P3). Omega faces north; with its monitor on its right
// (east), the three monitor holders take the west, in priority order: M1 north-west facing their
// screen west, M2 west facing it north, M3 west facing it south. The five others, also in
// priority order: N1 north, N2 and N3 east of the centre for Omega's own pair, N4 and N5 south.
// Omega's monitor on its left mirrors everything east-west. The macro's main line is TDH
// (MT ST D1 D2 D3 D4 H1 H2); it also gives HTDH, with H1 first.
public sealed class TopP3MonitorsJpAi(bool hFirst) : IScenarioAi<TopP3MonitorsState>
{
    public string Name => hFirst ? "JP · Lily Doll (HTDH)" : "JP · Lily Doll (TDH)";
    public string? Group => "JP";

    private static readonly PartyRole[] Tdh =
    [
        PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB,
        PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.RegenHealer, PartyRole.ShieldHealer,
    ];

    private static readonly PartyRole[] Htdh =
    [
        PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA,
        PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer,
    ];

    // Omega's monitor on its right; x = east, z = south. (Spot, the screen's outward direction.)
    private static readonly (Vector2 Spot, Vector2 Screen)[] MonitorSlots =
    [
        (new(-9f, -14f), new(-1f, 0f)),
        (new(-15f, -5f), new(0f, -1f)),
        (new(-15f, 5f), new(0f, 1f)),
    ];

    private static readonly Vector2[] NormalSlots = [new(-1f, -16f), new(3f, 0f), new(13f, 0f), new(-2f, 11f), new(-2f, 19f)];

    private const float MoveAt = TopP3MonitorsScenario.MonitorsHandedOut + 0.25f;

    public void Run(TopP3MonitorsState state, SimWorld world)
    {
        var ai = new AiManager(world);
        var priority = hFirst ? Htdh : Tdh;

        ai.Move(0.5f, () => AiMove.Create(priority.Select((_, i) => (Vector2?)new Vector2((i - 3.5f) * 1.2f, 4f)).ToArray())
            .Assignments(priority));

        var mirror = state.BossRight ? 1f : -1f;
        var holders = priority.Where(state.HasMonitor).ToArray();
        var others = priority.Where(r => !state.HasMonitor(r)).ToArray();

        for (var i = 0; i < holders.Length; i++)
        {
            var (spot, screen) = MonitorSlots[i];
            var role = holders[i];
            var facing = Facing(new Vector2(screen.X * mirror, screen.Y), state.MonitorRight[role]);
            var at = new Vector2(spot.X * mirror, spot.Y);
            ai.Move(MoveAt, () => AiMove.Single(role, at), jitter: 0.2f, facing: facing);
        }
        for (var i = 0; i < others.Length; i++)
        {
            var role = others[i];
            var at = new Vector2(NormalSlots[i].X * mirror, NormalSlots[i].Y);
            ai.Move(MoveAt, () => AiMove.Single(role, at), jitter: 0.2f);
        }
    }

    // Face so the screen points out of the holder's right (or left) side. Rotation r faces
    // (sin r, cos r), and its right-hand side is (-cos r, sin r).
    private static float Facing(Vector2 screen, bool right) =>
        MathF.Atan2(screen.X, screen.Y) + (right ? MathF.PI / 2f : -MathF.PI / 2f);
}
