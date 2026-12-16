using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Dsr.P2SanctityOfTheWard1;
using S = AnoMech.Scenarios.Dsr.P2SanctityOfTheWard2.DsrP2SanctityOfTheWard2Scenario;

namespace AnoMech.Scenarios.Dsr.P2SanctityOfTheWard2;

// Lily Doll (コメットハムカツ): pairs spread A north MT/D3, B east H2/D2, C south ST/D4, D west H1/D1.
// The Prey's role group carries the comets from A and C: a Prey on B or D swaps with the A or C
// player of their group, B with C and D with A unless that one is the other Prey. Storms are taken
// as pairs on the cardinals. First towers: a quadrant with one outer tower gives it to its comet
// player and sends the other to the first free inner tower clockwise; with two, the comet player
// takes the one across from the other Prey's (A and C only), else the cardinal one, else the
// clockwise one, and the other player the rest. The Preys then walk clockwise round the edge
// dropping their comets and finish in the late tower across from where they started, under Arm's
// Length; everyone else waits in the middle to be thrown into theirs: the comet group's other two
// to their own cardinal, the rest to the intercardinal clockwise of their spread spot.
public sealed class DsrP2SanctityOfTheWard2JpAi : IScenarioAi<DsrP2SanctityOfTheWard2State>
{
    public string Name => "JP · Lily Doll";
    public string? Group => "JP";

    // Index = quadrant (A N, B E, C S, D W): the tank or healer, then the DPS.
    private static readonly (PartyRole Support, PartyRole Dps)[] Spread =
    [
        (PartyRole.MainTank, PartyRole.PhysRangedDps),
        (PartyRole.ShieldHealer, PartyRole.MeleeDpsB),
        (PartyRole.OffTank, PartyRole.CasterDps),
        (PartyRole.RegenHealer, PartyRole.MeleeDpsA),
    ];

    public const float StormRadius = 10f;
    public const float WalkRadius = 18.5f;
    public const float MaxStepDegrees = 20f;
    public const float MinStepDegrees = 15.5f;
    // How far short of the other Prey's starting tower a Prey's last comet stays.
    private const float ClearOfOtherPreyDegrees = 17f;
    public const float ThrowStart = 1.5f;

    private DsrP2SanctityOfTheWard2State state = null!;
    private SimWorld world = null!;
    private Plan plan = null!;

    public sealed record Plan(
        IReadOnlyDictionary<PartyRole, int> Quadrant,
        IReadOnlyDictionary<PartyRole, Vector3> EarlyTower,
        IReadOnlyDictionary<PartyRole, int> LateTower,
        IReadOnlyDictionary<PartyRole, float[]> CometWalk);

    public void Run(DsrP2SanctityOfTheWard2State stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        plan = MakePlan(state);
        var ai = new AiManager(world);

        ai.Move(0.5f, () => ByRole(role => DsrP2SanctityOfTheWard1Scenario.OnCompass(90f * BaseQuadrant(role), 5f)));
        ai.Move(6.8f, () => ByRole(role => DsrP2SanctityOfTheWard1Scenario.OnCompass(90f * plan.Quadrant[role], StormRadius)), arrivalTime: 12.5f);
        ai.Move(S.StormHits + 0.3f, () => ByRole(role => plan.EarlyTower[role]), arrivalTime: S.EarlyTowersResolve - 0.4f, jitter: 0f);
        ai.Move(S.EarlyTowersResolve + 0.5f, () => ByRole(role => IsPrey(role) ? null : DsrP2SanctityOfTheWard1Scenario.OnCompass(45f * plan.LateTower[role], ThrowStart)), jitter: 0f);
        for (var step = 1; step < S.CometSpawns.Length; step++)
        {
            var at = step;
            ai.Move(S.CometSpawns[step - 1] - S.CometSnapshotLead + 0.05f,
                () => ByRole(role => IsPrey(role) ? DsrP2SanctityOfTheWard1Scenario.OnCompass(plan.CometWalk[role][at], WalkRadius) : null), jitter: 0f);
        }
        ai.Move(S.CometSpawns[^1] - S.CometSnapshotLead + 0.05f,
            () => ByRole(role => IsPrey(role) ? S.LateTower(plan.LateTower[role]) : null), arrivalTime: S.LateTowersResolve - 0.3f, jitter: 0f);
        ai.Kbi(S.FaithUnmovingCast + 0.1f, state.Prey.ToList());
    }

    private bool IsPrey(PartyRole role) => state.Prey.Contains(role);

    private static int BaseQuadrant(PartyRole role) =>
        Array.FindIndex(Spread, pair => pair.Support == role || pair.Dps == role);

    public static Plan MakePlan(DsrP2SanctityOfTheWard2State state)
    {
        var comet = Spread.Select(p => state.PreyOnSupports ? p.Support : p.Dps).ToArray();
        var free = Spread.Select(p => state.PreyOnSupports ? p.Dps : p.Support).ToArray();
        foreach (var q in new[] { 1, 3 })
        {
            if (!state.Prey.Contains(comet[q])) continue;
            var swap = q == 1 ? 2 : 0;
            if (state.Prey.Contains(comet[swap])) swap = 2 - swap;
            (comet[q], comet[swap]) = (comet[swap], comet[q]);
        }

        var quadrant = new Dictionary<PartyRole, int>();
        for (var q = 0; q < 4; q++)
        {
            quadrant[comet[q]] = q;
            quadrant[free[q]] = q;
        }

        var outer = Enumerable.Range(0, 4)
            .Select(q => state.OuterTowers.Where(s => DsrP2SanctityOfTheWard2State.QuadrantOfOuter(s) == q).OrderBy(Preference).ToList())
            .ToArray();
        var pick = outer.Select(spots => spots[0]).ToArray();
        var across = outer[0].SelectMany(a => outer[2].Where(c => c == (a + 6) % 12).Select(c => (a, c))).OrderBy(p => Preference(p.a)).ToList();
        if (across.Count > 0) (pick[0], pick[2]) = across[0];

        var early = new Dictionary<PartyRole, Vector3>();
        var needInner = new List<int>();
        for (var q = 0; q < 4; q++)
        {
            early[comet[q]] = S.OuterTower(pick[q]);
            var rest = outer[q].Where(s => s != pick[q]).ToList();
            if (rest.Count > 0) early[free[q]] = S.OuterTower(rest[0]);
            else needInner.Add(q);
        }
        var openInner = state.InnerTowers.ToHashSet();
        for (var distance = 0; distance < 4; distance++)
            foreach (var q in needInner.Where(q => !early.ContainsKey(free[q])))
                if (openInner.Remove((q + distance) % 4))
                    early[free[q]] = S.InnerTower((q + distance) % 4);

        var late = new Dictionary<PartyRole, int>();
        for (var q = 0; q < 4; q++)
        {
            late[comet[q]] = state.Prey.Contains(comet[q]) ? (2 * q + 4) % 8 : 2 * q;
            late[free[q]] = 2 * q + 1;
        }

        var start = new[] { 0, 2 }.ToDictionary(q => comet[q], q => 30f * pick[q]);
        var walk = new Dictionary<PartyRole, float[]>();
        foreach (var (role, other) in new[] { (comet[0], comet[2]), (comet[2], comet[0]) })
        {
            var gap = ((start[other] - start[role]) % 360f + 360f) % 360f;
            var step = Math.Clamp((gap - ClearOfOtherPreyDegrees) / 6f, MinStepDegrees, MaxStepDegrees);
            walk[role] = Enumerable.Range(0, 7).Select(k => start[role] + step * k).ToArray();
        }
        return new Plan(quadrant, early, late, walk);
    }

    // The cardinal spot, then the clockwise one, then the counterclockwise one.
    private static int Preference(int spot) => DsrP2SanctityOfTheWard2State.SlotOfOuter(spot) switch
    {
        1 => 0,
        2 => 1,
        _ => 2,
    };

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
}
