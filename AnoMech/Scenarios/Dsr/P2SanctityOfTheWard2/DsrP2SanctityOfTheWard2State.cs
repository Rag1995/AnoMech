using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Dsr.P2SanctityOfTheWard2;

// Two of one role group (tanks and healers, or DPS) take Prey; Hiemal Storm lands on the four of
// either group. The first towers: each quadrant has one or two of the twelve outer spots (every
// 30° at 18y, 0 = north, clockwise), one or two quadrants having two, and as many of the four
// inner spots (intercardinals at 6y, 0 = NE, clockwise) as there are quadrants with one.
public sealed class DsrP2SanctityOfTheWard2State
{
    public bool PreyOnSupports { get; }
    public IReadOnlyList<PartyRole> Prey { get; }
    public bool StormsOnSupports { get; }
    public IReadOnlyList<int> OuterTowers { get; }
    public IReadOnlyList<int> InnerTowers { get; }

    public const float OuterTowerRadius = 18f;
    public const float InnerTowerRadius = 6f;

    public static bool IsSupport(PartyRole role) =>
        role is PartyRole.MainTank or PartyRole.OffTank or PartyRole.RegenHealer or PartyRole.ShieldHealer;

    public static int QuadrantOfOuter(int spot) => (spot + 1) % 12 / 3;

    // 0 counterclockwise, 1 on the cardinal, 2 clockwise.
    public static int SlotOfOuter(int spot) => (spot + 1) % 3;

    public DsrP2SanctityOfTheWard2State(Rng rng, PartyRole playerRole, DsrP2SanctityOfTheWard2StateOverrides overrides)
    {
        var forced = overrides.Prey.Resolve(playerRole);
        var forcedPrey = forced.Where(f => f.Value).Select(f => f.Role).ToList();
        var forcedClear = forced.Where(f => !f.Value).Select(f => f.Role).ToHashSet();
        PreyOnSupports = forcedPrey.Count > 0 ? IsSupport(forcedPrey[0]) : overrides.PreyOnSupports ?? rng.NextBool();
        var group = Enum.GetValues<PartyRole>().Where(r => IsSupport(r) == PreyOnSupports).ToList();
        var picked = forcedPrey.Where(group.Contains).Take(2).ToList();
        var open = rng.Shuffle(group.Where(r => !picked.Contains(r) && !forcedClear.Contains(r)));
        var fallback = rng.Shuffle(group.Where(r => !picked.Contains(r) && !open.Contains(r)));
        Prey = [.. picked.Concat(open).Concat(fallback).Take(2)];
        StormsOnSupports = overrides.StormsOnSupports ?? rng.NextBool();

        var doubles = rng.Shuffle(Enumerable.Range(0, 4)).Take(1 + rng.Next(2)).ToHashSet();
        var outer = new List<int>();
        foreach (var quadrant in Enumerable.Range(0, 4))
        {
            var spots = Enumerable.Range(0, 3).Select(slot => (quadrant * 3 - 1 + slot + 12) % 12);
            outer.AddRange(rng.Shuffle(spots).Take(doubles.Contains(quadrant) ? 2 : 1));
        }
        OuterTowers = outer;
        InnerTowers = [.. rng.Shuffle(Enumerable.Range(0, 4)).Take(4 - doubles.Count)];
    }
}
