using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P4BlueScreen;

// Three rounds of Wave Cannon: a line from Omega through every player, then two lines through the
// two marked players for four each.
public sealed class TopP4BlueScreenState
{
    public const int Rounds = 3;

    public PartyRole[][] StackTargets { get; }

    public TopP4BlueScreenState(Rng rng, SimParty party, TopP4BlueScreenStateOverrides overrides)
    {
        var membership = overrides.StackTarget.Resolve(party.PlayerRole).ToDictionary(f => f.Role, f => f.Value);
        StackTargets = Enumerable.Range(0, Rounds)
            .Select(_ => new RoleListBuilder { Size = 2, Membership = membership }.Build(rng, party).List)
            .ToArray();
    }
}
