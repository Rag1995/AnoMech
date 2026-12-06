using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P5Omega;

public sealed class TopP5OmegaJpAi : TopP5OmegaAi
{
    public override string Name => "JP · Lily Doll";
    public override string? Group => "JP";

    protected override RoleList solveHelloWorld1(SimParty party)
    {
        var jumpers = state.HelloWorld1JumpOrder.List
                           .OrderBy(role => state.DoubleDynamicTargets.Contains(role) ? 0 : 1)
                           .ToList();
        return new RoleList(party,
        [
            state.HelloWorldTargets[0], state.HelloWorldTargets[1], state.MonitorTargets[0], state.MonitorTargets[1],
            jumpers[1], jumpers[2], jumpers[3], jumpers[0],
        ]);
    }

    protected override Dictionary<PartyRole, Sign> HelloWorldMarkers(IReadOnlyList<PartyRole>? list, int round)
    {
        if (list == null) return [];
        return round == 1
            ? new Dictionary<PartyRole, Sign>
            {
                [list[3]] = Sign.Attack1,
                [list[2]] = Sign.Attack2,
                [list[7]] = Sign.Attack3,
                [list[4]] = Sign.Attack4,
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
