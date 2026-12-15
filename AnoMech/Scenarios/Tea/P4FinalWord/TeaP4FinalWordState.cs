using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P4FinalWord;

public enum FinalWordDebuff
{
    // 接触保護 (big light): the light followers are forced to march toward it, and must not reach it.
    LightBeacon,
    // 接触禁止 (small light).
    LightFollower,
    // 逃亡監察 (big dark): the dark followers are forced to march away from it, and must start within 5y.
    DarkBeacon,
    // 逃亡禁止 (small dark).
    DarkFollower,
}

// Per-run randomization: whose debuff is which, whether Ordained Motion or Stillness comes first, whether
// the stack or the spread comes first, and whom the two stacks land on.
public sealed class TeaP4FinalWordState
{
    public IReadOnlyDictionary<PartyRole, FinalWordDebuff> Debuffs { get; }
    public bool FirstMotion { get; }
    public bool StackFirst { get; }
    // UNVERIFIED: one tank or healer and one DPS, as the party's stack groups assume.
    public IReadOnlyList<PartyRole> StackTargets { get; }

    public FinalWordDebuff DebuffOf(PartyRole role) => Debuffs[role];

    public IReadOnlyList<PartyRole> Holders(FinalWordDebuff debuff) => PerRole.All.Where(r => DebuffOf(r) == debuff).ToList();

    public TeaP4FinalWordState(Rng rng, SimParty party, TeaP4FinalWordStateOverrides overrides)
    {
        FirstMotion = overrides.FirstMotion ?? rng.NextBool();
        StackFirst = overrides.StackFirst ?? rng.NextBool();
        StackTargets = [rng.NextSupportRole(), rng.NextDpsRole()];
        Debuffs = Deal(rng, party.PlayerRole, overrides.MyDebuff);
    }

    private static Dictionary<PartyRole, FinalWordDebuff> Deal(Rng rng, PartyRole local, FinalWordDebuff? asked)
    {
        FinalWordDebuff[] deck =
        [
            FinalWordDebuff.LightBeacon, FinalWordDebuff.LightFollower, FinalWordDebuff.LightFollower, FinalWordDebuff.LightFollower,
            FinalWordDebuff.DarkBeacon, FinalWordDebuff.DarkFollower, FinalWordDebuff.DarkFollower, FinalWordDebuff.DarkFollower,
        ];
        var cards = rng.Shuffle(deck).ToList();
        var roles = rng.Shuffle(PerRole.All).ToList();
        var dealt = new Dictionary<PartyRole, FinalWordDebuff>();
        if (asked is { } wanted)
        {
            cards.Remove(wanted);
            roles.Remove(local);
            dealt[local] = wanted;
        }
        for (var i = 0; i < roles.Count; i++) dealt[roles[i]] = cards[i];
        return dealt;
    }
}
