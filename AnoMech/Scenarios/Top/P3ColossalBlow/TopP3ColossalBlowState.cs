using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P3ColossalBlow;

public enum SniperFodder
{
    Spread,
    Stack,
    None,
}

// Six arm units on a 14y hexagon fire Colossal Blow in two triangles, one pointing north and the
// other south, in either order. Sniper Cannon marks four for spreads and two for stacks.
public sealed class TopP3ColossalBlowState
{
    private static readonly Dictionary<SniperFodder, int> Counts = new()
    {
        [SniperFodder.Spread] = 4,
        [SniperFodder.Stack] = 2,
        [SniperFodder.None] = 2,
    };

    public bool NorthFirst { get; }
    public IReadOnlyDictionary<PartyRole, SniperFodder> Fodder { get; }

    public TopP3ColossalBlowState(Rng rng, PartyRole playerRole, TopP3ColossalBlowStateOverrides overrides)
    {
        NorthFirst = overrides.NorthFirst ?? rng.NextBool();
        var fodder = new Dictionary<PartyRole, SniperFodder>();
        foreach (var (role, value) in overrides.Fodder.Resolve(playerRole))
            if (fodder.Values.Count(v => v == value) < Counts[value]) fodder[role] = value;
        var open = rng.Shuffle(Enum.GetValues<PartyRole>().Where(r => !fodder.ContainsKey(r))).ToList();
        var left = Counts.SelectMany(c => Enumerable.Repeat(c.Key, c.Value - fodder.Values.Count(v => v == c.Key))).ToList();
        foreach (var (role, value) in open.Zip(left)) fodder[role] = value;
        Fodder = fodder;
    }

    // North-first offsets turned to this roll.
    public Vector3 Oriented(Vector3 northFirst) => NorthFirst ? northFirst : -northFirst;

    public IEnumerable<PartyRole> Holding(SniperFodder fodder) => Fodder.Where(f => f.Value == fodder).Select(f => f.Key);
}
