using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P3TemporalStasis;

public enum StasisDebuff
{
    None,
    // 加重罰 (lightning): dies to any hit.
    AggravatedAssault,
    // 接近強制 (green): within 5y of its partner.
    HouseArrest,
    // 接近禁止 (blue): 30y or more from its partner.
    RestrainingOrder,
}

// Per-run randomization: which side Brute Justice stands on (Cruise Chaser the other) and whose debuff
// is which.
public sealed class TeaP3TemporalStasisState
{
    // The two robots stand this far either side of the centre.
    public const float RobotOffset = 6f;

    public bool BruteJusticeWest { get; }
    // UNVERIFIED: each debuff goes to one tank or healer and one DPS, as the strats assume.
    public IReadOnlyDictionary<PartyRole, StasisDebuff> Debuffs { get; }

    public float BruteJusticeX => BruteJusticeWest ? -RobotOffset : RobotOffset;
    public float CruiseChaserX => -BruteJusticeX;

    public StasisDebuff DebuffOf(PartyRole role) => Debuffs[role];

    public IReadOnlyList<PartyRole> Holders(StasisDebuff debuff) => PerRole.All.Where(r => DebuffOf(r) == debuff).ToList();

    public TeaP3TemporalStasisState(Rng rng, SimParty party, TeaP3TemporalStasisStateOverrides overrides)
    {
        BruteJusticeWest = overrides.BruteJusticeWest ?? rng.NextBool();
        Debuffs = Deal(rng, party.PlayerRole, overrides.MyDebuff);
    }

    private static Dictionary<PartyRole, StasisDebuff> Deal(Rng rng, PartyRole local, StasisDebuff? asked)
    {
        var kinds = System.Enum.GetValues<StasisDebuff>();
        var supports = rng.Shuffle(PerRole.All.Where(IsSupport)).ToList();
        var dps = rng.Shuffle(PerRole.All.Where(r => !IsSupport(r))).ToList();
        var dealt = new Dictionary<PartyRole, StasisDebuff>();
        var supportCards = rng.Shuffle(kinds).ToList();
        var dpsCards = rng.Shuffle(kinds).ToList();
        if (asked is { } wanted)
        {
            var (own, cards) = IsSupport(local) ? (supports, supportCards) : (dps, dpsCards);
            own.Remove(local);
            cards.Remove(wanted);
            dealt[local] = wanted;
        }
        for (var i = 0; i < supports.Count; i++) dealt[supports[i]] = supportCards[i];
        for (var i = 0; i < dps.Count; i++) dealt[dps[i]] = dpsCards[i];
        return dealt;
    }

    public static bool IsSupport(PartyRole role) => (int)role < 4;
}
