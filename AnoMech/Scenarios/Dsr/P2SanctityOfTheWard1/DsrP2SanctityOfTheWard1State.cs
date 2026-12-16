using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Dsr.P2SanctityOfTheWard1;

public enum SwordMark
{
    None,
    SwordOne,
    SwordTwo,
}

// Zephirin lands on an intercardinal. Adelphel and Janlenoux land either side of the centre, Adelphel
// dashing south first and Janlenoux north, both turning 112.5° a dash: clockwise when Adelphel is
// east, counterclockwise when west. Thordan lands on any of the eight points, the eye two to six
// eighths clockwise of him. Any two take the swords.
public sealed class DsrP2SanctityOfTheWard1State
{
    public Direction Zephirin { get; }
    public bool AdelphelEast { get; }
    public Direction Thordan { get; }
    public Direction Eye { get; }
    public PartyRole SwordOne { get; }
    public PartyRole SwordTwo { get; }

    // 1 when the dashes turn clockwise, -1 counterclockwise.
    public int Turn => AdelphelEast ? 1 : -1;

    public DsrP2SanctityOfTheWard1State(Rng rng, PartyRole playerRole, DsrP2SanctityOfTheWard1StateOverrides overrides)
    {
        Zephirin = overrides.Zephirin ?? rng.NextIntercardinal();
        AdelphelEast = overrides.AdelphelEast ?? rng.NextBool();
        Thordan = overrides.Thordan ?? rng.NextDirection();
        Eye = Thordan.Rotate(overrides.EyeSteps ?? 2 + rng.Next(5));
        (SwordOne, SwordTwo) = PickSwords(rng, overrides.Sword.Resolve(playerRole));
    }

    private static (PartyRole, PartyRole) PickSwords(Rng rng, IReadOnlyList<(PartyRole Role, SwordMark Mark)> forced)
    {
        var one = forced.Where(f => f.Mark == SwordMark.SwordOne).Select(f => (PartyRole?)f.Role).FirstOrDefault();
        var two = forced.Where(f => f.Mark == SwordMark.SwordTwo && f.Role != one).Select(f => (PartyRole?)f.Role).FirstOrDefault();
        var unmarked = forced.Where(f => f.Mark == SwordMark.None).Select(f => f.Role).ToHashSet();
        var free = Enum.GetValues<PartyRole>().Where(r => r != one && r != two).ToList();
        var open = rng.Shuffle(free.Count(r => !unmarked.Contains(r)) >= 2 ? free.Where(r => !unmarked.Contains(r)) : free);
        var next = 0;
        one ??= open[next++];
        two ??= open[next];
        return (one.Value, two.Value);
    }
}
