using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P3Monitors;

// 検知式波動砲・十字式 (MM+W cross). Everyone stands in a cross with Omega facing north: H1 and MT on
// the north arm, ST and H2 on the east, D3 and D1 on the west, D2 and D4 on the south, the first of
// each pair farther out. Each group (tanks and healers on north and east, DPS on west and south)
// sorts its own monitors so the three end up two on the east-west line and one on the north-south
// line, swapping only in pairs, MT/ST, H1/H2, D1/D2, D3/D4:
//   one monitor in the group: it goes to the group's east-west arm;
//   two: one on each line; both on one line, the inner pair (MT/ST or D1/D2) swaps;
//   three: whoever has none goes to the north-south line, swapping with their partner if needed.
// Omega hits its side's arm. The north-south monitor steps away from Omega's side, the others on
// that line half as far, and points its screen that way, onto the far arm. The two on the east-west
// line point theirs north and south: the tanks' and healers' south and the DPS's north, or, when
// both are one group's, the outer one so and the inner one the other way.
public sealed class TopP3MonitorsCrossAi : IScenarioAi<TopP3MonitorsState>
{
    public string Name => "JP · Cross (十字式)";
    public string? Group => "JP";

    public const float Inner = 8f;
    public const float Outer = 16.5f;
    // How far the north-south line steps off Omega's side, and its monitor a little farther.
    private const float LineStep = 1.5f;
    private const float MonitorStep = 3f;
    // East-west monitors step a yalm towards where their screen points, clear of the line.
    private const float ScreenStep = 1f;

    private enum Group { TanksHealers, Dps }

    private sealed record Seat(Group Group, bool NorthSouth, bool Inner);

    private static readonly Dictionary<PartyRole, Seat> Start = new()
    {
        [PartyRole.RegenHealer] = new(Group.TanksHealers, true, false),
        [PartyRole.MainTank] = new(Group.TanksHealers, true, true),
        [PartyRole.OffTank] = new(Group.TanksHealers, false, true),
        [PartyRole.ShieldHealer] = new(Group.TanksHealers, false, false),
        [PartyRole.PhysRangedDps] = new(Group.Dps, false, false),
        [PartyRole.MeleeDpsA] = new(Group.Dps, false, true),
        [PartyRole.MeleeDpsB] = new(Group.Dps, true, true),
        [PartyRole.CasterDps] = new(Group.Dps, true, false),
    };

    private static readonly PartyRole[][] Groups =
    [
        [PartyRole.MainTank, PartyRole.OffTank, PartyRole.RegenHealer, PartyRole.ShieldHealer],
        [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps],
    ];

    private static readonly Dictionary<PartyRole, PartyRole> Partner = new()
    {
        [PartyRole.MainTank] = PartyRole.OffTank, [PartyRole.OffTank] = PartyRole.MainTank,
        [PartyRole.RegenHealer] = PartyRole.ShieldHealer, [PartyRole.ShieldHealer] = PartyRole.RegenHealer,
        [PartyRole.MeleeDpsA] = PartyRole.MeleeDpsB, [PartyRole.MeleeDpsB] = PartyRole.MeleeDpsA,
        [PartyRole.PhysRangedDps] = PartyRole.CasterDps, [PartyRole.CasterDps] = PartyRole.PhysRangedDps,
    };

    // Same hold as the other JP strat, so a player practising reads their own screen first.
    private const float MoveAt = TopP3MonitorsScenario.MonitorsHandedOut + 3.5f;

    public void Run(TopP3MonitorsState state, SimWorld world)
    {
        var ai = new AiManager(world);
        foreach (var (role, seat) in Start)
        {
            var at = Spot(seat);
            ai.Move(0.5f, () => AiMove.Single(role, at), jitter: 0f);
        }

        var seats = Sort(state);
        var awayX = state.BossRight ? -1f : 1f;
        var eastWest = seats.Where(s => state.HasMonitor(s.Key) && !s.Value.NorthSouth).Select(s => s.Key).ToList();
        var northSouth = seats.Single(s => state.HasMonitor(s.Key) && s.Value.NorthSouth).Key;
        var sameGroup = eastWest.Select(r => seats[r].Group).Distinct().Count() == 1;

        foreach (var (role, seat) in seats)
        {
            var at = Spot(seat);
            float? facing = null;
            if (seat.NorthSouth)
            {
                at.X = awayX * (role == northSouth ? MonitorStep : LineStep);
                if (role == northSouth) facing = Facing(new Vector2(awayX, 0f), state.MonitorRight[role]);
            }
            else if (eastWest.Contains(role))
            {
                var south = seat.Group == Group.TanksHealers;
                if (sameGroup && seat.Inner) south = !south;
                at.Y += south ? ScreenStep : -ScreenStep;
                facing = Facing(new Vector2(0f, south ? 1f : -1f), state.MonitorRight[role]);
            }
            var who = role;
            var spot = at;
            ai.Move(MoveAt, () => AiMove.Single(who, spot), jitter: 0f, facing: facing);
        }
    }

    // Each group's swaps, from the cross.
    private static Dictionary<PartyRole, Seat> Sort(TopP3MonitorsState state)
    {
        var seats = new Dictionary<PartyRole, Seat>(Start);
        void Swap(PartyRole role) => (seats[role], seats[Partner[role]]) = (seats[Partner[role]], seats[role]);
        foreach (var members in Groups)
        {
            var monitors = members.Where(state.HasMonitor).ToList();
            switch (monitors.Count)
            {
                case 1:
                    if (seats[monitors[0]].NorthSouth) Swap(monitors[0]);
                    break;
                case 2:
                    if (seats[monitors[0]].NorthSouth == seats[monitors[1]].NorthSouth)
                        Swap(members.First(r => seats[r].Inner));
                    break;
                case 3:
                    var none = members.Single(r => !state.HasMonitor(r));
                    if (!seats[none].NorthSouth) Swap(none);
                    break;
            }
        }
        return seats;
    }

    // x = east, z = south: tanks and healers north and east, DPS west and south.
    private static Vector2 Spot(Seat seat)
    {
        var d = seat.Inner ? Inner : Outer;
        return seat.Group == Group.TanksHealers
            ? seat.NorthSouth ? new Vector2(0f, -d) : new Vector2(d, 0f)
            : seat.NorthSouth ? new Vector2(0f, d) : new Vector2(-d, 0f);
    }

    // Face so the screen points out of the holder's right (or left) side. Rotation r faces
    // (sin r, cos r), and its right-hand side is (-cos r, sin r).
    private static float Facing(Vector2 screen, bool right) =>
        MathF.Atan2(screen.X, screen.Y) + (right ? MathF.PI / 2f : -MathF.PI / 2f);
}
