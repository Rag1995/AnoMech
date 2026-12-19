using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using S = AnoMech.Scenarios.Ucob.P3HeavensfallTrio.UcobP3HeavensfallTrioScenario;

namespace AnoMech.Scenarios.Ucob.P3HeavensfallTrio;

// Lily Doll (新みんとっと, H3 party: MT ST H1 H2 H3, D1 melee, D2 caster, D3 ranged; here the second
// melee plays H3). Towers are numbered from Nael: ①-④ clockwise starting with one at her feet,
// H1 H3 D1 D2; ⑴-⑷ counterclockwise, H2 MT ST D3. Everyone waits in the middle for the dives, then
// spreads at the edge: H2 and H1 either side of Nael, D3 and D2 either side of the point across from
// her, MT and ST west and H3 and D1 east of the middle of the three who landed. After the twisters
// they step in, hold until the Megaflare puddles are placed, and wait 9y out on their tower's line
// for Heavensfall to throw them in. For Thermionic Burst each runs round the edge the way the slices
// turn, ahead of them, and cuts in to the root of the first slice on that side, so Hypernova falls
// at the edge rather than in the middle; then everyone stacks in the middle for Fireball.
public sealed class UcobP3HeavensfallTrioJpAi : IScenarioAi<UcobP3HeavensfallTrioState>
{
    public string Name => "JP · Lily Doll (新みんとっと)";
    public string? Group => "JP";

    public static readonly PartyRole[] Clockwise =
        [PartyRole.RegenHealer, PartyRole.MeleeDpsB, PartyRole.MeleeDpsA, PartyRole.CasterDps];
    public static readonly PartyRole[] Counterclockwise =
        [PartyRole.ShieldHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.PhysRangedDps];

    public const float SpreadRadius = 20f;
    public const float HoldRadius = 16f;
    public const float ThrowFrom = 9f;

    private UcobP3HeavensfallTrioState state = null!;

    public void Run(UcobP3HeavensfallTrioState stateParam, SimWorld world)
    {
        state = stateParam;
        var spread = SpreadAngles(state);
        var towers = TowerAngles(state);
        var burst = BurstPaths(state, towers);
        var ai = new AiManager(world);

        ai.Move(0.5f, () => ByRole(role => S.OnCompass(45f * Array.IndexOf(Enum.GetValues<PartyRole>(), role), 1f)));
        ai.Move(S.DiveCast + 0.16f, () => ByRole(role => S.OnCompass(spread[role], SpreadRadius)), jitter: 0f);
        ai.Move(S.TwisterSnapshot + 0.1f, () => ByRole(role => S.OnCompass(spread[role], HoldRadius)), jitter: 0f);
        ai.Move(S.PuddlesCast + 0.1f, () => ByRole(role => S.OnCompass(towers[role], ThrowFrom)), jitter: 0f);
        foreach (var (role, (leave, points)) in burst)
        {
            var at = leave;
            for (var i = 0; i < points.Count; i++)
            {
                var point = points[i];
                var who = role;
                ai.Move(at, () => ByRole(r => r == who ? point : null), jitter: 0f);
                if (i + 1 < points.Count) at += Vector3.Distance(point, points[i + 1]) / AiManager.RunSpeed;
            }
        }
        ai.Move(S.ThermionicCasts[^1] + 3.1f, () => ByRole(role => S.OnCompass(45f * Array.IndexOf(Enum.GetValues<PartyRole>(), role), 1f)), jitter: 0f);
    }

    // Where each waits at the edge while the dives go off.
    public static Dictionary<PartyRole, float> SpreadAngles(UcobP3HeavensfallTrioState state)
    {
        var nael = state.NaelDegrees;
        var (twin, bahamut) = UcobP3HeavensfallTrioState.Arrangements[state.Arrangement];
        var middle = nael + 45f * new[] { 0, twin, bahamut }.OrderBy(o => o).ElementAt(1);
        return new Dictionary<PartyRole, float>
        {
            [PartyRole.ShieldHealer] = nael - 10f,
            [PartyRole.RegenHealer] = nael + 10f,
            [PartyRole.PhysRangedDps] = nael + 190f,
            [PartyRole.CasterDps] = nael + 170f,
            [PartyRole.MainTank] = middle - 80f,
            [PartyRole.OffTank] = middle - 100f,
            [PartyRole.MeleeDpsB] = middle + 80f,
            [PartyRole.MeleeDpsA] = middle + 100f,
        };
    }

    // Each one's tower, by its compass angle.
    public static Dictionary<PartyRole, float> TowerAngles(UcobP3HeavensfallTrioState state)
    {
        var nael = state.NaelDegrees;
        var angles = state.Towers.Select(t => 22.5f * t).ToList();
        var clockwise = angles.OrderBy(a => ClockwiseFrom(nael, a)).ToList();
        var counterclockwise = clockwise.Skip(4).OrderBy(a => ClockwiseFrom(a, nael)).ToList();
        var spots = new Dictionary<PartyRole, float>();
        for (var i = 0; i < 4; i++)
        {
            spots[Clockwise[i]] = clockwise[i];
            spots[Counterclockwise[i]] = counterclockwise[i];
        }
        return spots;
    }

    // Degrees clockwise from `from` to `to`, a tower a hair counterclockwise of Nael counting as hers.
    private static float ClockwiseFrom(float from, float to)
    {
        var d = ((to - from) % 360f + 360f) % 360f;
        return d > 355f ? d - 360f : d;
    }

    public const float RimRadius = 19f;
    public const float RootRadius = 7.5f;
    // When everyone should reach the root, just ahead of the slices.
    private const float RootBy = 32.15f;
    private const float RimStepDegrees = 15f;

    // Each one's way round the edge for Thermionic Burst: the time it leaves its tower and the points
    // it passes, ending at the root of the first slice it runs toward. One that has to start more
    // than 145° short of it cuts in earlier.
    public static Dictionary<PartyRole, (float Leave, List<Vector3> Points)> BurstPaths(UcobP3HeavensfallTrioState state, Dictionary<PartyRole, float> towers)
    {
        var nael = state.NaelDegrees;
        var paths = new Dictionary<PartyRole, (float, List<Vector3>)>();
        foreach (var (role, tower) in towers)
        {
            // Degrees still to run, the way the slices turn, to the next end of Nael's line.
            var ahead = ((state.Turn * (nael - tower)) % 180f + 180f) % 180f;
            if (ahead < 1f) ahead = 180f;
            var end = tower + state.Turn * ahead;
            var turnAt = ahead >= 157.5f ? ahead - 145f : 0f;
            var points = new List<Vector3> { S.OnCompass(tower, RimRadius) };
            for (var left = ahead - RimStepDegrees; left > turnAt; left -= RimStepDegrees)
                points.Add(S.OnCompass(end - state.Turn * left, RimRadius));
            points.Add(S.OnCompass(end - state.Turn * turnAt, RimRadius));
            points.Add(S.OnCompass(end, RootRadius));
            var length = 1f + points.Zip(points.Skip(1), Vector3.Distance).Sum();
            paths[role] = (MathF.Max(S.TowersResolve + 0.1f, RootBy - length / AiManager.RunSpeed), points);
        }
        return paths;
    }

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
}
