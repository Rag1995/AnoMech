using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P5Omega;

// B站莫古力 (the Bilibili moogle strat, CN PF), ported from YS6720/AnoMechTL's "打法 莫古力".
// Priority HTDH.
public sealed class TopP5OmegaMoogleAi : TopP5OmegaAi
{
    public override string Name => "B站莫古力";
    public override string? Group => "CN";

    private static readonly PartyRole[] Priority =
    [
        PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA,
        PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer,
    ];

    private static int PriorityIndex(PartyRole role) => Array.IndexOf(Priority, role);

    // The first Hello World's two debuffed, two monitors (the second round's debuffed first), four jumps.
    protected override RoleList solveHelloWorld1(SimParty party)
    {
        var free = Priority.Where(r => !state.HelloWorldTargets.List.Take(2).Contains(r)).ToArray();
        var monitors = free.Where(state.DoubleDynamicTargets.List.Contains)
            .OrderBy(r => state.HelloWorldTargets.List.Skip(2).Contains(r) ? 0 : 1)
            .Take(2).ToArray();
        var jumps = free.Where(r => !monitors.Contains(r))
            .OrderBy(r => state.DoubleDynamicTargets.List.Contains(r) ? 1 : 0).ToArray();
        return new(party, [state.HelloWorldTargets[0], state.HelloWorldTargets[1], .. monitors, .. jumps]);
    }

    // The second: the tethers and the jumps each in priority order.
    protected override IReadOnlyList<PartyRole>? HelloWorld2Order(IReadOnlyList<PartyRole>? roles) => roles is null
        ? null
        : [roles[0], roles[1], .. roles.Skip(2).Take(2).OrderBy(PriorityIndex), .. roles.Skip(4).OrderBy(PriorityIndex)];

    protected override Dictionary<PartyRole, Sign> HelloWorldMarkers(IReadOnlyList<PartyRole>? list, int round)
    {
        if (list == null) return [];
        var mapping = new Dictionary<PartyRole, Sign>();
        if (round == 2)
        {
            mapping[list[2]] = Sign.Ignore1;
            mapping[list[3]] = Sign.Ignore2;
            for (var i = 0; i < 4; i++) mapping[list[i + 4]] = (Sign)((int)Sign.Attack1 + i);
            return mapping;
        }
        var attack = 0;
        var ignore = 0;
        var bind = 0;
        Sign[] binds = [Sign.Bind1, Sign.Bind2, Sign.Bind3, Sign.Square];
        foreach (var role in Priority)
        {
            if (state.HelloWorldTargets.List.Take(2).Contains(role)) continue;
            mapping[role] = !state.DoubleDynamicTargets.List.Contains(role)
                ? (Sign)((int)Sign.Attack1 + attack++)
                : state.HelloWorldTargets.List.Skip(2).Contains(role)
                    ? (ignore++ == 0 ? Sign.Ignore1 : Sign.Ignore2)
                    : binds[bind++];
        }
        return mapping;
    }

    protected override IAiMove HelloWorld1Pos() => AiMove.Create(
        new(10, 0), new(.2f, 10), new(-10, 10), new(-10, -10),
        new(.2f, 19), new(19, 4), new(19, -4), new(.2f, -19))
        .Assignments(helloWorld1?.List).ApplyPositions(p => p.Multiply(state.MonitorSide.Mul));
}
