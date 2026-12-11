using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P4FateAlpha;

public enum FateAlphaDebuff
{
    None,
    // 名誉罰: a 30y circle on the holder that kills everyone else in it.
    Defamation,
    // 集団罰: a 4y stack on the holder, three or more.
    SharedSentence,
    // 加重罰: a hit with a vulnerability on the holder, who dies to the stack on top of it.
    AggravatedAssault,
}

// Per-run randomization: whose future is which punishment, the order of Ordained Motion and Stillness,
// which of the two middle Alexanders is safe and the order the other three show their Sacrament in.
public sealed class TeaP4FateAlphaState
{
    // The four Perfect Alexander clones from west to east, 23.5y out at these compass headings.
    public static readonly float[] CloneHeadings = [-67.5f, -22.5f, 22.5f, 67.5f];
    public const float CloneRadius = 23.5f;

    public IReadOnlyDictionary<PartyRole, FateAlphaDebuff> Debuffs { get; }
    public bool FirstMotion { get; }
    public bool SecondMotion { get; }
    // 1 (north-north-west) or 2 (north-north-east).
    public int SafeClone { get; }
    // The three other clones, in the order their Sacraments show.
    public IReadOnlyList<int> SacramentOrder { get; }

    public float SafeHeading => CloneHeadings[SafeClone];

    public FateAlphaDebuff DebuffOf(PartyRole role) => Debuffs.TryGetValue(role, out var debuff) ? debuff : FateAlphaDebuff.None;

    public IReadOnlyList<PartyRole> Holders(FateAlphaDebuff debuff)
        => PerRole.All.Where(r => DebuffOf(r) == debuff).ToList();

    public TeaP4FateAlphaState(Rng rng, SimParty party, TeaP4FateAlphaStateOverrides overrides)
    {
        FirstMotion = overrides.FirstMotion ?? rng.NextBool();
        SecondMotion = overrides.SecondMotion ?? rng.NextBool();
        SafeClone = overrides.SafeEast is { } east ? east ? 2 : 1 : rng.NextBool() ? 2 : 1;
        SacramentOrder = rng.Shuffle(Enumerable.Range(0, 4).Where(i => i != SafeClone)).ToList();
        Debuffs = Deal(rng, party.PlayerRole, overrides.MyDebuff);
    }

    // One Defamation, one Shared Sentence, three Aggravated Assaults and three without; the local
    // player's ask takes a slot of that kind first.
    private static Dictionary<PartyRole, FateAlphaDebuff> Deal(Rng rng, PartyRole local, FateAlphaDebuff? asked)
    {
        FateAlphaDebuff[] deck =
        [
            FateAlphaDebuff.Defamation, FateAlphaDebuff.SharedSentence,
            FateAlphaDebuff.AggravatedAssault, FateAlphaDebuff.AggravatedAssault, FateAlphaDebuff.AggravatedAssault,
            FateAlphaDebuff.None, FateAlphaDebuff.None, FateAlphaDebuff.None,
        ];
        var cards = rng.Shuffle(deck).ToList();
        var roles = rng.Shuffle(PerRole.All).ToList();
        var dealt = new Dictionary<PartyRole, FateAlphaDebuff>();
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
