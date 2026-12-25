using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top;

// TOP P6's second Cosmo Arrow (exasquares) and the Wave Cannon after it, Lily Doll's way (TOP
// macro, P6):
//   【波動砲1･2回目】頭割りC集合 / ■ペア散開 MTD3 H2D4 / H1D1 STD2
// Exasquares/WC2's Standard route: pairs on the corners, the DPS on the corner and the support moved
// round towards a cardinal. Worked in its seats, then mirrored across the NE-SW diagonal so the
// supports turn clockwise, and reseated onto the macro's pairs (MT/D3 NW, H2/D4 NE, H1/D1 SW,
// ST/D2 SE): MT north, H2 east, ST south, H1 west. Then everyone stacks on C for the wild charge,
// tanks in front. `b` is when the arrow's sequence starts (Cosmo Arrow cast at b + 1.9s).
internal static class LilyDollSecondArrow
{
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

    // The stack on C, tanks in front.
    public static Vector2? StackOnC(PartyRole role)
        => role is PartyRole.MainTank or PartyRole.OffTank ? new Vector2(0f, 11.63f) : new Vector2(0f, 13.63f);

    public static void Run(AiManager ai, float b, bool inFirst)
    {
        void Standard(float at, Func<PartyRole, Vector2?> spotForSeat) => Move(ai, at, lily =>
        {
            var seat = StandardSeatToLily.First(e => e.Value == lily).Key;
            return spotForSeat(seat) is { } p ? new Vector2(-p.Y, -p.X) : null;
        });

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
        ai.Move(b + 20f, () => All(StackOnC), 0f, arrivalTime: b + 27f);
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

    private static void Move(AiManager ai, float at, Func<PartyRole, Vector2?> spot) => ai.Move(at, () => All(spot), 0f);

    private static IAiMove All(Func<PartyRole, Vector2?> spot) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(spot).ToArray()).NaturalOrder();
}
