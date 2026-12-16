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
    // The projections' first step, in the layout with the light beacon east (the other layout mirrors
    // it east to west): a row south of Perfect Alexander, the light ones on the light beacon's side.
    public static readonly IReadOnlyDictionary<FateBetaDebuff, Vector2> FirstSteps = new Dictionary<FateBetaDebuff, Vector2>
    {
        [FateBetaDebuff.LightBeacon] = new(6.5f, 7.5f),
        [FateBetaDebuff.LightSharedSentence] = new(10.4f, 7.3f),
        [FateBetaDebuff.LightNearTether] = new(7.3f, 7.9f),
        [FateBetaDebuff.LightFarTether] = new(5.3f, 5.7f),
        [FateBetaDebuff.DarkBeacon] = new(-7.6f, 7.5f),
        [FateBetaDebuff.DarkUntethered] = new(-3.8f, 7.3f),
        [FateBetaDebuff.DarkNearTether] = new(-7.0f, 8.0f),
        [FateBetaDebuff.DarkFarTether] = new(-8.8f, 5.7f),
    };

    // Where each projection stands before its debuff shows, in the same layout.
    public static readonly IReadOnlyDictionary<FateBetaDebuff, Vector2> ProjectionSpots = new Dictionary<FateBetaDebuff, Vector2>
    {
        [FateBetaDebuff.LightBeacon] = new(17.6f, 7.3f),
        [FateBetaDebuff.LightSharedSentence] = new(-9.2f, -3.9f),
        [FateBetaDebuff.LightNearTether] = new(7.1f, -7.1f),
        [FateBetaDebuff.LightFarTether] = new(0.1f, 9.9f),
        [FateBetaDebuff.DarkBeacon] = new(7.3f, 17.5f),
        [FateBetaDebuff.DarkUntethered] = new(4.6f, 16.4f),
        [FateBetaDebuff.DarkNearTether] = new(7.1f, 7.0f),
        [FateBetaDebuff.DarkFarTether] = new(-7.0f, 7.0f),
    };

    // Where each child's projection's forced march leaves it, in the same layout: the tethered light
    // children walk right into the light beacon, the dark ones off to the edge or across.
    public static readonly IReadOnlyDictionary<FateBetaDebuff, Vector2> MarchEnds = new Dictionary<FateBetaDebuff, Vector2>
    {
        [FateBetaDebuff.LightSharedSentence] = new(13.0f, 5.3f),
        [FateBetaDebuff.LightNearTether] = new(17.6f, 7.3f),
        [FateBetaDebuff.LightFarTether] = new(17.5f, 7.3f),
        [FateBetaDebuff.DarkUntethered] = new(-17.5f, 7.3f),
        [FateBetaDebuff.DarkNearTether] = new(6.8f, -10.4f),
        [FateBetaDebuff.DarkFarTether] = new(-4.1f, -4.9f),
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

    public Vector2 FirstStep(FateBetaDebuff debuff) => InLayout(FirstSteps[debuff]);

    public Vector2 ProjectionSpot(FateBetaDebuff debuff) => InLayout(ProjectionSpots[debuff]);

    public Vector2? MarchEnd(FateBetaDebuff debuff) => MarchEnds.TryGetValue(debuff, out var end) ? InLayout(end) : null;

    private Vector2 InLayout(Vector2 spot) => Mirrored ? new Vector2(-spot.X, spot.Y) : spot;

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
