using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P5Omega;

public sealed class TopP5OmegaJpAi : TopP5OmegaAi
{
    public override string Name => "JP · Lily Doll";
    public override string? Group => "JP";

    // First Hello World in the order its seats are listed: near and distant world, the two monitor
    // takers, then the four jumps (those with two Dynamis first).
    protected override RoleList solveHelloWorld1(SimParty party)
    {
        var jumpers = state.HelloWorld1JumpOrder.List
                           .OrderBy(role => state.DoubleDynamicTargets.Contains(role) ? 0 : 1)
                           .ToList();
        return new RoleList(party,
        [
            state.HelloWorldTargets[0], state.HelloWorldTargets[1], state.MonitorTargets[0], state.MonitorTargets[1],
            jumpers[0], jumpers[1], jumpers[2], jumpers[3],
        ]);
    }

    // Laid out with the monitors east (this is the west-monitor side, mirrored by the monitor):
    // bind1 and bind2 take the monitor at the east edge either side of the monitor; attack1 and attack2
    // at the north and south edges take the distant world, which waits just south of the middle,
    // and attack3 out at the north-west edge and attack4 further in on that line take the near
    // world, which waits at the west edge. Near world then runs holder, attack4, attack3; distant
    // world holder, attack1, attack2.
    protected override IAiMove HelloWorld1Pos()
    {
        return AiMove.Create(
            new(19f, 0f),            // near world
            new(0.8f, 8.2f),         // distant world
            new(-17.2f, -9.2f),      // bind1
            new(-17.2f, 9.2f),       // bind2
            new(0.5f, -19f),         // attack1
            new(0.5f, 19f),          // attack2
            new(13.8f, -13.8f),      // attack3
            new(8f, -8f)             // attack4
        )
        .Assignments(helloWorld1?.List)
        .ApplyPositions(move => move.MultiplyX(state.MonitorSide.Mul));
    }

    protected override Dictionary<PartyRole, Sign> HelloWorldMarkers(IReadOnlyList<PartyRole>? list, int round)
    {
        if (list == null) return [];
        return round == 1
            ? new Dictionary<PartyRole, Sign>
            {
                [list[2]] = Sign.Bind1,
                [list[3]] = Sign.Bind2,
                [list[4]] = Sign.Attack1,
                [list[5]] = Sign.Attack2,
                [list[6]] = Sign.Attack3,
                [list[7]] = Sign.Attack4,
            }
            : new Dictionary<PartyRole, Sign>
            {
                [list[2]] = Sign.Attack1,
                [list[3]] = Sign.Attack2,
                [list[4]] = Sign.Attack3,
                [list[7]] = Sign.Attack4,
            };
    }
}
