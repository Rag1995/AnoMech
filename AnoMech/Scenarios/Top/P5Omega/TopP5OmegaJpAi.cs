using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P5Omega;

// Lily Doll's macro:
//   【オメガ】ボス検知＆虫オメガ北基準
//   　　  ①   　②  　　　lマーカー付与
//   　　　　　　　　　　l1回目：II+ﾃﾞｭﾅﾐｽ2>ﾃﾞｭﾅﾐｽ2>ﾃﾞｭﾅﾐｽ1
//   ③　　　　　★　④　l2回目：ﾃﾞｭﾅﾐｽ3＞ﾃﾞｭﾅﾐｽ2
//   　　　　　　　　　　l★ハロワファー
//   　　　　◆　　　　　l◆ハロワニア
//   　　　無　無　　　　l
// One layout for both Hello Worlds, north being the monitor's side the first time and the beetle
// Omega the second. attack1-4 go by priority: the first time second-in-line with two Dynamis, then
// two Dynamis, then one; the second time three Dynamis, then two; ties in party order. ① and ②
// take the monitor (or the tethers), ③ and ④ the distant world, the two unmarked the near world.
public sealed class TopP5OmegaJpAi : TopP5OmegaAi
{
    public override string Name => "JP · Lily Doll";
    public override string? Group => "JP";

    // Near world, distant world, attack1-4, the two unmarked, laid out with the monitor north. Those
    // on the east-west line stand a little south of it, off the monitor's side.
    private static readonly Vector2[] FirstLayout =
    [
        new(0f, 10.5f), new(10f, 0.7f),
        new(-6f, -17.5f), new(6f, -17.5f), new(-19.5f, 0.7f), new(19.5f, 0.7f),
        new(-3.5f, 19f), new(3.5f, 19f),
    ];

    protected override RoleList solveHelloWorld1(SimParty party)
    {
        bool second(PartyRole r) => state.HelloWorldTargets[2] == r || state.HelloWorldTargets[3] == r;
        bool two(PartyRole r) => state.DoubleDynamicTargets.Contains(r);
        var marked = Enum.GetValues<PartyRole>()
                         .Where(r => r != state.HelloWorldTargets[0] && r != state.HelloWorldTargets[1])
                         .OrderBy(r => second(r) && two(r) ? 0 : two(r) ? 1 : 2)
                         .ToList();
        return new RoleList(party, [state.HelloWorldTargets[0], state.HelloWorldTargets[1], .. marked]);
    }

    protected override IAiMove HelloWorld1Pos()
    {
        // Monitor west (Mul 1): north turns to west; monitor east: north turns to east.
        var mul = state.MonitorSide.Mul;
        var spots = FirstLayout.Select(p => (Vector2?)(mul > 0 ? new Vector2(p.Y, -p.X) : new Vector2(-p.Y, p.X))).ToArray();
        return AiMove.Create(spots).Assignments(helloWorld1?.List);
    }

    // The second Hello World's free four with three or two Dynamis first, so attack3 (west) and
    // attack4 (east) get them. Stacks are worked out from the state, not read live, so a peer's
    // replay deals the same.
    protected override IReadOnlyList<PartyRole>? HelloWorld2Order(IReadOnlyList<PartyRole>? roles)
    {
        if (roles == null) return null;
        var free = roles.Skip(4).OrderByDescending(DynamisAfterFirstHelloWorld).ToList();
        return [roles[0], roles[1], roles[2], roles[3], free[0], free[2], free[3], free[1]];
    }

    // One for everyone, one more for the double Dynamis targets, one for each first Hello World hit:
    // both holders, the distant world's ③ ④ and the near world's two unmarked.
    private int DynamisAfterFirstHelloWorld(PartyRole role)
    {
        var list = helloWorld1?.List;
        var hit = list != null && (list[0] == role || list[1] == role || list[4] == role || list[5] == role || list[6] == role || list[7] == role);
        return 1 + (state.DoubleDynamicTargets.Contains(role) ? 1 : 0) + (hit ? 1 : 0);
    }

    protected override Dictionary<PartyRole, Sign> HelloWorldMarkers(IReadOnlyList<PartyRole>? list, int round)
    {
        if (list == null) return [];
        return round == 1
            ? new Dictionary<PartyRole, Sign>
            {
                [list[2]] = Sign.Attack1,
                [list[3]] = Sign.Attack2,
                [list[4]] = Sign.Attack3,
                [list[5]] = Sign.Attack4,
            }
            : new Dictionary<PartyRole, Sign>
            {
                [list[2]] = Sign.Attack1,
                [list[3]] = Sign.Attack2,
                [list[4]] = Sign.Attack3,
                [list[7]] = Sign.Attack4,
            };
    }

    // The bind variant: bind1-2 on the monitor (or the tethers), attack1-2 on the distant world's
    // two jumps the first time (the two picked for three or two Dynamis the second), attack3-4 on the
    // near world's two. Priority as above; the same spots as the attack-only marks.
    protected override Dictionary<PartyRole, Sign> HelloWorldBindMarkers(IReadOnlyList<PartyRole>? list, int round)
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
                [list[2]] = Sign.Bind1,
                [list[3]] = Sign.Bind2,
                [list[4]] = Sign.Attack1,
                [list[7]] = Sign.Attack2,
                [list[5]] = Sign.Attack3,
                [list[6]] = Sign.Attack4,
            };
    }
}
