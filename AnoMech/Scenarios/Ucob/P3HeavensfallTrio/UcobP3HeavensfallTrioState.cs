using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Ucob.P3HeavensfallTrio;

// Nael lands on any of the eight points at the edge, Twintania and Bahamut on two of the points next
// to her so the three stand in a row. Two take the dive markers, four drop twisters, four take
// Megaflare puddles. Eight of the sixteen 22.5° spots get towers. Thermionic Burst starts on Nael's
// line and turns either way; Hypernova falls on three, Fireball on one.
public sealed class UcobP3HeavensfallTrioState
{
    // Eighths clockwise from Nael: Twintania's, then Bahamut's.
    public static readonly (int Twin, int Bahamut)[] Arrangements = [(1, 2), (2, 1), (-1, -2), (-2, -1), (-1, 1), (1, -1)];

    public Direction Nael { get; }
    public int Arrangement { get; }
    public Direction Twintania => Nael.Rotate(Arrangements[Arrangement].Twin);
    public Direction Bahamut => Nael.Rotate(Arrangements[Arrangement].Bahamut);
    public PartyRole MegaflareDiveTarget { get; }
    public PartyRole TwistingDiveTarget { get; }
    public IReadOnlyList<PartyRole> Twisters { get; }
    public IReadOnlyList<PartyRole> Puddles { get; }
    // Of the sixteen 22.5° spots clockwise from north.
    public IReadOnlyList<int> Towers { get; }
    // 1 when Thermionic Burst turns clockwise.
    public int Turn { get; }
    public IReadOnlyList<PartyRole> Hypernovas { get; }
    public PartyRole FireballTarget { get; }

    public float NaelDegrees => Nael.RadiansFromNorth * 180f / MathF.PI;

    public UcobP3HeavensfallTrioState(Rng rng, UcobP3HeavensfallTrioStateOverrides overrides)
    {
        Nael = overrides.Nael ?? rng.NextDirection();
        Arrangement = overrides.Arrangement ?? rng.Next(Arrangements.Length);
        var roles = Enum.GetValues<PartyRole>();
        var dives = rng.Shuffle(roles);
        MegaflareDiveTarget = dives[0];
        TwistingDiveTarget = dives[1];
        Twisters = [.. rng.Shuffle(roles).Take(4)];
        Puddles = [.. rng.Shuffle(roles).Take(4)];
        Towers = [.. rng.Shuffle(Enumerable.Range(0, 16)).Take(8).OrderBy(t => t)];
        Turn = overrides.Turn ?? (rng.NextBool() ? 1 : -1);
        Hypernovas = [rng.NextObj(roles), rng.NextObj(roles), rng.NextObj(roles)];
        FireballTarget = rng.NextObj(roles);
    }
}
