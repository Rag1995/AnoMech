using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top;

// Rebuilds a strat's seat order from the signs the player put on the party by hand: whoever wears
// a sign takes the seat the automarker would have given that sign. A sign nobody wears leaves its
// seat as the strat dealt it, so a half-marked party still resolves. Those in `keepInPlace` (the
// debuff holders, placed by the mechanic) never move.
internal static class HandPlacedSigns
{
    // The seat each sign stands for, read off what the automarker would have placed.
    public static IReadOnlyList<(Sign Sign, int Seat)> Plan(IReadOnlyDictionary<Core.Game.Party.PartyRole, Sign> automarks, IReadOnlyList<Core.Game.Party.PartyRole> seats)
        => automarks.Select(kv => (kv.Value, seats.ToList().IndexOf(kv.Key))).Where(p => p.Item2 >= 0).ToList();

    public static RoleList Reorder(SimParty party, IReadOnlyList<Core.Game.Party.PartyRole> seats,
        IReadOnlyList<(Sign Sign, int Seat)> plan, IReadOnlyCollection<Core.Game.Party.PartyRole> keepInPlace)
    {
        var order = seats.ToList();
        foreach (var (sign, seat) in plan)
        {
            if (party.WearerOf(sign) is not { } role || keepInPlace.Contains(role) || keepInPlace.Contains(order[seat])) continue;
            var current = order.IndexOf(role);
            if (current < 0 || current == seat) continue;
            (order[seat], order[current]) = (order[current], order[seat]);
        }
        return new RoleList(party, order);
    }
}
