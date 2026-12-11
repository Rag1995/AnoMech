using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P6AlphaOmega;

// Lily Doll's P6 (TOP macro):
//   【AA】MT北内 ST東外 他南西内
//   【コスモダイブ1回目】MT北内 ST東内 他南西外
//   【1回目波動砲:リミッターカット】中央集合→1回目エクサフレア安置側マーカーに向かってAoE捨て
//   【波動砲1･2回目】頭割りC集合 / ■ペア散開 MTD3 H2D4 / H1D1 STD2
//     ■8方向 D3 MT D4 / H1 H2 / D1 ST D2
//   【2回目波動砲:リミッターカット→コスモダイブ】6個目のAOEを捨てた位置から MT時計 ST反時計 他その場
//     この後のAAはこの方角のまま受ける
//   【コスモメテオ】頭割り基本A集合 ※D3フレア時頭割りC集合 / MT D3 D4 / H1 H2 / D1 ST D2
//   LB3: Cosmo Memory ST; Magic Numbers MT→H1→ST→H2 (the scenario presses them for bots)
// The exaflare route and the first Cosmo Arrow's safe squares follow Knucklesssss/AnoMech-TW; the
// second Cosmo Arrow follows Exasquares/WC2's Standard strat, mirrored onto the macro's pairs.
public sealed class TopP6AlphaOmegaJpAi : IScenarioAi<TopP6AlphaOmegaState>
{
    public string Name => "JP · Lily Doll";
    public string? Group => "JP";

    private const float Exact = 0f;
    private const float Clock = 13.63f;

    private static readonly Vector2 AaMainTank = new(0f, -5f);
    private static readonly Vector2 AaOffTank = new(17f, 0f);
    private static readonly Vector2 AaRest = new(-4.5f, 4.5f);

    private static readonly Dictionary<PartyRole, float> EightWay = new()
    {
        [PartyRole.MainTank] = 0f, [PartyRole.CasterDps] = 45f, [PartyRole.ShieldHealer] = 90f, [PartyRole.MeleeDpsB] = 135f,
        [PartyRole.OffTank] = 180f, [PartyRole.MeleeDpsA] = 225f, [PartyRole.RegenHealer] = 270f, [PartyRole.PhysRangedDps] = 315f,
    };

    private static readonly Dictionary<PartyRole, float> MeteorSpread = new()
    {
        [PartyRole.PhysRangedDps] = 0f, [PartyRole.CasterDps] = 45f, [PartyRole.ShieldHealer] = 90f, [PartyRole.MeleeDpsB] = 135f,
        [PartyRole.OffTank] = 180f, [PartyRole.MeleeDpsA] = 225f, [PartyRole.RegenHealer] = 270f, [PartyRole.MainTank] = 315f,
    };

    private TopP6AlphaOmegaState state = null!;
    private TopP6Timeline time = null!;
    private AiManager ai = null!;

    public void Run(TopP6AlphaOmegaState stateParam, SimWorld world)
    {
        state = stateParam;
        time = state.Timeline;
        ai = new AiManager(world);

        if (time.HasOpening)
        {
            Move(0.3f, AutoSpot);
            FirstArrow(time.CosmoMemory, state.FirstArrowInFirst);
            Move(time.CosmoMemory + 37.8f, AutoSpot);
        }
        else Move(0.1f, _ => Vector2.Zero);

        if (time.HasFirstUnlimited)
        {
            Unlimited(time.FirstUnlimited, 0);
            Move(time.FirstUnlimited + TopP6Timeline.LastPuddle + 0.05f, r => At(EightWay[r], 2f));
            Move(time.FirstCannon + 0.05f, r => At(EightWay[r], Clock));
            Move(time.FirstCannon + TopP6Timeline.SecondProtean + 0.05f, StackOnC);
            Move(time.FirstCharge + 0.05f, AutoSpot);
            SecondArrow(time.SecondArrow, state.SecondArrowInFirst);
            ai.Move(time.SecondArrow + 20f, () => All(StackOnC), Exact, arrivalTime: time.SecondArrow + 27f);
            Move(time.SecondCharge + 0.05f, AutoSpot);
        }

        if (time.HasSecondUnlimited)
        {
            var (last, turn, direction) = Unlimited(time.SecondUnlimited, 1);
            // One more step off the sixth puddle and the rest stay there; MT a quarter clockwise,
            // ST a quarter anticlockwise, both inside for Cosmo Dive's two tankbusters.
            var held = last + direction * turn;
            Move(time.SecondUnlimited + TopP6Timeline.LastPuddle + 0.05f, r => r switch
            {
                PartyRole.MainTank => At(held + 45f, 6f),
                PartyRole.OffTank => At(held - 45f, 6f),
                _ => At(held, 14f),
            });
            // Then the autos the same way round: ST out to be the furthest.
            Move(time.SecondDive + TopP6Timeline.CosmoDiveHit + 0.1f, r => r == PartyRole.OffTank ? At(held - 45f, 18f) : null);
        }

        CosmoMeteor(time.CosmoMeteor);
    }

    // ---- The opening -----------------------------------------------------------------------------

    private static Vector2? AutoSpot(PartyRole role) => role switch
    {
        PartyRole.MainTank => AaMainTank,
        PartyRole.OffTank => AaOffTank,
        _ => AaRest,
    };

    // Everyone on the south-west safe squares, then MT north and ST east inside for Cosmo Dive, the
    // rest staying south-west outside as its stack.
    private void FirstArrow(float t0, bool inFirst)
    {
        Func<PartyRole, Vector2?> sw(float d) => _ => new Vector2(-d, d);
        if (inFirst)
        {
            Move(t0 + 14.5f, sw(6f));
            Move(t0 + 23f, sw(4f));
            Move(t0 + 27f, sw(11f));
            Move(t0 + 33f, r => IsTank(r) ? null : new Vector2(-9f, 9f));
        }
        else
        {
            Move(t0 + 14.5f, sw(9f));
            Move(t0 + 23f, sw(11f));
            Move(t0 + 27f, sw(9f));
            Move(t0 + 29f, sw(11f));
            Move(t0 + 31f, sw(9f));
        }
        Move(t0 + 32.7f, r => r switch { PartyRole.MainTank => new Vector2(0f, -6f), PartyRole.OffTank => new Vector2(6f, 0f), _ => null });
    }

    // ---- Unlimited Wave Cannon -------------------------------------------------------------------

    // Everyone in the centre, then one puddle each 7y towards the side the exaflares have left: two
    // steps straight out, then round the edge. Returns the last bait's heading.
    private (float Last, float Turn, float Direction) Unlimited(float at, int which)
    {
        var (startDegrees, clockwise) = state.Unlimited[which];
        var direction = clockwise ? 1f : -1f;
        var heading = startDegrees - direction * 67.5f;
        var turn = float.RadiansToDegrees(2f * MathF.Asin(7f / 28f));
        Move(at, _ => Vector2.Zero);
        var angle = heading;
        for (var step = 1; step <= 5; step++)
        {
            var radius = Math.Min(step, 2) * 7f;
            angle = heading + direction * Math.Max(0, step - 2) * turn;
            var spot = At(angle, radius);
            Move(at + TopP6Timeline.FirstPuddle + (step - 1) * TopP6Timeline.PuddleInterval + 0.05f, _ => spot);
        }
        return (angle, turn, direction);
    }

    private static Vector2? StackOnC(PartyRole role) => IsTank(role) ? new Vector2(0f, 11.63f) : new Vector2(0f, 13.63f);

    // ---- The second Cosmo Arrow ------------------------------------------------------------------

    // Exasquares/WC2's Standard: pairs on the corners, the DPS on the corner and the support moved
    // round towards a cardinal. Worked in its seats, then mirrored across the NE-SW diagonal so the
    // supports turn clockwise, and reseated onto the macro's pairs (MT/D3 NW, H2/D4 NE, H1/D1 SW,
    // ST/D2 SE): MT north, H2 east, ST south, H1 west.
    private static readonly Dictionary<PartyRole, Vector2> StandardCorner = new()
    {
        [PartyRole.MainTank] = new(1f, -1f), [PartyRole.OffTank] = new(-1f, 1f), [PartyRole.RegenHealer] = new(-1f, -1f), [PartyRole.ShieldHealer] = new(1f, 1f),
        [PartyRole.MeleeDpsA] = new(-1f, 1f), [PartyRole.MeleeDpsB] = new(1f, 1f), [PartyRole.PhysRangedDps] = new(1f, -1f), [PartyRole.CasterDps] = new(-1f, -1f),
    };

    private static readonly Dictionary<PartyRole, PartyRole> StandardSeatToLily = new()
    {
        [PartyRole.MainTank] = PartyRole.ShieldHealer, [PartyRole.PhysRangedDps] = PartyRole.CasterDps,
        [PartyRole.ShieldHealer] = PartyRole.MainTank, [PartyRole.MeleeDpsB] = PartyRole.PhysRangedDps,
        [PartyRole.OffTank] = PartyRole.RegenHealer, [PartyRole.MeleeDpsA] = PartyRole.MeleeDpsA,
        [PartyRole.RegenHealer] = PartyRole.OffTank, [PartyRole.CasterDps] = PartyRole.MeleeDpsB,
    };

    private void SecondArrow(float b, bool inFirst)
    {
        Standard(b + 2f, seat => Corner(seat, inFirst ? 6f : 9f));
        Standard(b + 10.5f, seat => Corner(seat, inFirst ? 4f : 11f));
        if (inFirst)
        {
            Standard(b + 14.5f, seat => Split(seat, 11f, -5f, -11f));
            Standard(b + 18.5f, seat => IsSupport(seat) ? Split(seat, 0f, 1f, -10f) : null);
            Standard(b + 20.5f, seat => Split(seat, 9f, 1f, -8f));
        }
        else
        {
            Standard(b + 14.5f, seat => Corner(seat, 9f));
            Standard(b + 16.5f, seat => Split(seat, 11f, 1f, -10f));
            Standard(b + 18.5f, seat => Split(seat, 9f, 1f, -8f));
        }
    }

    private static bool IsSupport(PartyRole seat) => seat is PartyRole.MainTank or PartyRole.OffTank or PartyRole.RegenHealer or PartyRole.ShieldHealer;

    private static Vector2 Corner(PartyRole seat, float distance) => StandardCorner[seat] * distance;

    private static Vector2 Split(PartyRole seat, float dpsCorner, float right, float front)
    {
        var p = StandardCorner[seat];
        if (!IsSupport(seat)) return p * dpsCorner;
        return seat switch
        {
            PartyRole.MainTank => p + new Vector2(-right, front),
            PartyRole.OffTank => p + new Vector2(right, -front),
            PartyRole.RegenHealer => p + new Vector2(front, right),
            _ => p + new Vector2(-front, -right),
        };
    }

    private void Standard(float at, Func<PartyRole, Vector2?> spotForSeat)
    {
        Move(at, lily =>
        {
            var seat = StandardSeatToLily.First(e => e.Value == lily).Key;
            return spotForSeat(seat) is { } p ? new Vector2(-p.Y, -p.X) : null;
        });
    }

    // ---- Cosmo Meteor ----------------------------------------------------------------------------

    private void CosmoMeteor(float m)
    {
        // The puddles all go down in the centre; out to the spread spots before they land.
        Move(Math.Max(0.1f, m - 0.5f), _ => Vector2.Zero);
        Move(m + 5.064f, r => At(MeteorSpread[r], Clock));

        // The flares to the edge, the rest to the stack: A, or C with D3 flaring (D3 then takes A).
        var stack = state.D3Flare ? new Vector2(0f, Clock) : new Vector2(0f, -Clock);
        var edges = new Dictionary<char, Vector2> { ['A'] = new(0f, -19f), ['B'] = new(19f, 0f), ['C'] = new(0f, 19f), ['D'] = new(-19f, 0f) };
        var free = state.D3Flare ? new[] { 'B', 'D' } : new[] { 'B', 'C', 'D' };
        var spots = new Dictionary<PartyRole, Vector2>();
        if (state.D3Flare) spots[PartyRole.PhysRangedDps] = edges['A'];
        var others = state.Flares.Where(r => !(state.D3Flare && r == PartyRole.PhysRangedDps)).ToList();
        var best = Permutations(free, others.Count)
            .MinBy(perm => others.Select((r, i) => Vector2.Distance(At(MeteorSpread[r], Clock), edges[perm[i]])).Sum())!;
        for (var i = 0; i < others.Count; i++) spots[others[i]] = edges[best[i]];
        Move(m + TopP6Timeline.FlareMarkers + 1f, r => spots.TryGetValue(r, out var p) ? p : stack);
        Move(m + TopP6Timeline.FlaresGoOff + 0.1f, _ => new Vector2(0f, 4f));
    }

    private static IEnumerable<char[]> Permutations(char[] items, int count)
    {
        if (count == 0) { yield return []; yield break; }
        for (var i = 0; i < items.Length; i++)
        {
            var rest = items.Where((_, j) => j != i).ToArray();
            foreach (var tail in Permutations(rest, count - 1)) yield return [items[i], .. tail];
        }
    }

    // ---- Helpers ---------------------------------------------------------------------------------

    private static bool IsTank(PartyRole role) => role is PartyRole.MainTank or PartyRole.OffTank;

    // Compass degrees, clockwise from north; x east, z south.
    private static Vector2 At(float degrees, float radius)
    {
        var a = float.DegreesToRadians(degrees);
        return new Vector2(radius * MathF.Sin(a), -radius * MathF.Cos(a));
    }

    private void Move(float at, Func<PartyRole, Vector2?> spot) => ai.Move(at, () => All(spot), Exact);

    private static IAiMove All(Func<PartyRole, Vector2?> spot) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(spot).ToArray()).NaturalOrder();
}
