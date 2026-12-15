using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P4FateBeta;

// Four light and four dark: each colour has a beacon, a child tethered near, a child tethered far and
// one more child. The light one without a tether takes the Shared Sentence.
public enum FateBetaDebuff
{
    // 接触保護: the light children are forced to march toward it, and must not reach it.
    LightBeacon,
    // 接触禁止 + 集団罰.
    LightSharedSentence,
    // 接触禁止 + 接近強制 (House Arrest, green): within 5y of the dark child it is tethered to.
    LightNearTether,
    // 接触禁止 + 接近禁止 (Restraining Order, blue): 30y or more from the dark child it is tethered to.
    LightFarTether,
    // 逃亡監察: the dark children are forced to march away from it, and must start within 5y of it.
    DarkBeacon,
    DarkUntethered,
    DarkNearTether,
    DarkFarTether,
}

// Per-run randomization: whose future is which debuff, which of the two mirrored layouts the
// projections stand in, stack or spread, and which of the three Alexanders that jump casts Radiant
// Sacrament.
public sealed class TeaP4FateBetaState
{
    // Where each projection stands before its debuff shows, in the layout with the light beacon east;
    // the other layout mirrors it east to west.
    public static readonly IReadOnlyDictionary<FateBetaDebuff, Vector2> ProjectionSpots = new Dictionary<FateBetaDebuff, Vector2>
    {
        [FateBetaDebuff.LightBeacon] = new(17.6f, 7.0f),
        [FateBetaDebuff.LightSharedSentence] = new(-12.5f, -4.7f),
        [FateBetaDebuff.LightNearTether] = new(9.0f, -9.7f),
        [FateBetaDebuff.LightFarTether] = new(0.3f, 12.7f),
        [FateBetaDebuff.DarkBeacon] = new(4.0f, 17.7f),
        [FateBetaDebuff.DarkUntethered] = new(2.3f, 16.0f),
        [FateBetaDebuff.DarkNearTether] = new(9.6f, 8.8f),
        [FateBetaDebuff.DarkFarTether] = new(-9.9f, 9.2f),
    };

    public IReadOnlyDictionary<PartyRole, FateBetaDebuff> Debuffs { get; }
    // The light beacon's projection stands west.
    public bool Mirrored { get; }
    public bool Stack { get; }
    // The Alexanders, west to east, that jump onto the light beacon's, the dark beacon's and the
    // untethered dark child's projections; the fourth stays put and shows the stack or spread.
    public IReadOnlyList<int> Jumpers => Mirrored ? [3, 2, 0] : [0, 1, 3];
    public int StillClone => Mirrored ? 1 : 2;
    // One of the Jumpers.
    public int SacramentClone { get; }

    public FateBetaDebuff DebuffOf(PartyRole role) => Debuffs[role];

    public PartyRole Holder(FateBetaDebuff debuff) => Debuffs.First(d => d.Value == debuff).Key;

    public static bool IsLight(FateBetaDebuff debuff) => debuff <= FateBetaDebuff.LightFarTether;

    public Vector2 ProjectionSpot(FateBetaDebuff debuff)
    {
        var spot = ProjectionSpots[debuff];
        return Mirrored ? new Vector2(-spot.X, spot.Y) : spot;
    }

    public TeaP4FateBetaState(Rng rng, SimParty party, TeaP4FateBetaStateOverrides overrides)
    {
        Mirrored = overrides.Mirrored ?? rng.NextBool();
        Stack = overrides.Stack ?? rng.NextBool();
        SacramentClone = overrides.SacramentClone is { } clone && Jumpers.Contains(clone) ? clone : Jumpers[rng.Next(3)];
        Debuffs = Deal(rng, party.PlayerRole, overrides.MyDebuff);
    }

    // One of each; the local player's ask first.
    private static Dictionary<PartyRole, FateBetaDebuff> Deal(Rng rng, PartyRole local, FateBetaDebuff? asked)
    {
        var cards = rng.Shuffle(System.Enum.GetValues<FateBetaDebuff>()).ToList();
        var roles = rng.Shuffle(PerRole.All).ToList();
        var dealt = new Dictionary<PartyRole, FateBetaDebuff>();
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
