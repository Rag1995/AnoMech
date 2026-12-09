using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P3HelloWorld;

// Hello, World splits the party into four pairs that walk the same four-round cycle a round apart:
// pair 0 starts as the stack with the red rot, pair 1 as the defamation with the blue rot, pair 2 on
// the remote tether and pair 3 on the local one. Only who sits in each pair is rolled.
public sealed class TopP3HelloWorldState
{
    public const int Pairs = 4;
    public const int Rounds = 4;

    private readonly RoleList cycle;

    public TopP3HelloWorldState(Rng rng, SimParty party, TopP3HelloWorldStateOverrides overrides)
    {
        cycle = new RoleListBuilder
        {
            Slots = overrides.PlayerPair is { } pair and >= 0 and < Pairs
                ? new System.Collections.Generic.Dictionary<PartyRole, int[]> { [party.PlayerRole] = [pair * 2, pair * 2 + 1] }
                : null,
        }.Build(rng, party);
    }

    public PartyRole At(int pair, int member) => cycle[pair * 2 + member];

    public int PairOf(PartyRole role)
    {
        for (var i = 0; i < Pairs * 2; i++)
            if (cycle[i] == role) return i / 2;
        return -1;
    }

    // Which pair holds each job in a round.
    public static int StackPair(int round) => round switch { 0 => 0, 1 => 2, 2 => 1, _ => 3 };
    public static int DefamationPair(int round) => round switch { 0 => 1, 1 => 3, 2 => 0, _ => 2 };
    public static int RemotePair(int round) => round switch { 0 => 2, 1 => 1, 2 => 3, _ => 0 };
    public static int LocalPair(int round) => round switch { 0 => 3, 1 => 0, 2 => 2, _ => 1 };
}
