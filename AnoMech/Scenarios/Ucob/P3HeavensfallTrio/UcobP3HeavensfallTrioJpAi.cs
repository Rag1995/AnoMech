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
// spreads at the edge in the same two groups, the clockwise group on the clockwise side, clear of
// the lines through the middle from Twintania and Bahamut. After the twisters they step in, hold
// until the Megaflare puddles are placed, and wait 9y out on their tower's line for Heavensfall to
// throw them in. For Thermionic Burst each side waits 45° off Nael's line and steps into it as soon
// as the first pair has gone, then everyone stacks in the middle for Fireball.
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
    private static readonly float[] NaelOnSideOffsets = [60f, 80f, 100f, 120f];
    private static readonly float[] NaelInMiddleOffsets = [10f, 80f, 100f, 170f];

    private UcobP3HeavensfallTrioState state = null!;

    public void Run(UcobP3HeavensfallTrioState stateParam, SimWorld world)
    {
        state = stateParam;
        var spread = SpreadAngles(state);
        var towers = TowerAngles(state);
        var burst = BurstSpots(state, towers);
        var ai = new AiManager(world);

        ai.Move(0.5f, () => ByRole(role => S.OnCompass(45f * Array.IndexOf(Enum.GetValues<PartyRole>(), role), 1f)));
        ai.Move(S.DiveCast + 0.16f, () => ByRole(role => S.OnCompass(spread[role], SpreadRadius)), jitter: 0f);
        ai.Move(S.TwisterSnapshot + 0.1f, () => ByRole(role => S.OnCompass(spread[role], HoldRadius)), jitter: 0f);
        ai.Move(S.PuddlesCast + 0.1f, () => ByRole(role => S.OnCompass(towers[role], ThrowFrom)), jitter: 0f);
        ai.Move(S.TowersResolve + 0.1f, () => ByRole(role => burst[role].Wait), jitter: 0f);
        ai.Move(S.ThermionicCasts[0] + 3.04f, () => ByRole(role => burst[role].Slice), jitter: 0f);
        ai.Move(S.ThermionicCasts[^1] + 3.1f, () => ByRole(role => S.OnCompass(45f * Array.IndexOf(Enum.GetValues<PartyRole>(), role), 1f)), jitter: 0f);
    }

    // Where each waits at the edge while the dives go off.
    public static Dictionary<PartyRole, float> SpreadAngles(UcobP3HeavensfallTrioState state)
    {
        var nael = state.NaelDegrees;
        var (twin, bahamut) = UcobP3HeavensfallTrioState.Arrangements[state.Arrangement];
        var naelInMiddle = twin * bahamut < 0;
        var symmetry = naelInMiddle ? nael : nael + 45f * (twin + bahamut) / 2f;
        var offsets = naelInMiddle ? NaelInMiddleOffsets : NaelOnSideOffsets;
        var spots = new Dictionary<PartyRole, float>();
        for (var i = 0; i < 4; i++)
        {
            spots[Clockwise[i]] = symmetry + offsets[i];
            spots[Counterclockwise[i]] = symmetry - offsets[i];
        }
        return spots;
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

    // Those whose tower is on Nael's clockwise half wait 45° clockwise of her and step onto her line;
    // the rest wait 45° clockwise of the line's far end and step onto that. Lined up 1.5y apart
    // outward from 3y, in tower order.
    public static Dictionary<PartyRole, (Vector3 Wait, Vector3 Slice)> BurstSpots(UcobP3HeavensfallTrioState state, Dictionary<PartyRole, float> towers)
    {
        var nael = state.NaelDegrees;
        var spots = new Dictionary<PartyRole, (Vector3, Vector3)>();
        foreach (var half in towers.GroupBy(t => ClockwiseFrom(nael, t.Value) is >= -5f and < 175f))
        {
            var line = half.Key ? nael : nael + 180f;
            var lined = half.OrderBy(t => ClockwiseFrom(nael, t.Value)).ToList();
            for (var i = 0; i < lined.Count; i++)
            {
                var radius = 3f + 1.5f * i;
                spots[lined[i].Key] = (S.OnCompass(line + 45f, radius), S.OnCompass(line, radius));
            }
        }
        return spots;
    }

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
}
