using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Tea.P3Inception;

public enum InceptionDebuff
{
    None,
    SharedSentence,
    // Dies to any hit until it resolves.
    AggravatedAssault,
    // 30y or more from its partner.
    RestrainingOrder,
}

// Per-run randomization: whether Alexander Prime stands north (the True Heart's Shanoa south) or the
// other way round, who is tethered to which plasmasphere and who drops a Judgment Crystal, the
// Inception debuffs, and where the True Heart flies off.
//
// Brute Justice stands west and Cruise Chaser east throughout. UNVERIFIED that they never swap.
public sealed class TeaP3InceptionState
{
    public const float RobotX = 19.4f;
    public const float EdgeRadius = 19.4f;

    public bool AlexanderNorth { get; }
    // The four plasmaspheres' players, in the order the spheres are numbered: two on Brute Justice's
    // side toward Alexander Prime, nearer him first, then two on Cruise Chaser's toward Shanoa.
    public IReadOnlyList<PartyRole> Tethered { get; }
    // The other four, in party order.
    public IReadOnlyList<PartyRole> CrystalDroppers { get; }
    // UNVERIFIED: Shared Sentence and both Aggravated Assaults on DPS, the Restraining Orders on a tank and
    // the fourth DPS, as the strats' groups assume.
    public IReadOnlyDictionary<PartyRole, InceptionDebuff> Debuffs { get; }
    // UNVERIFIED: one of eight compass headings.
    public float HeartHeading { get; }

    // -1 when Alexander Prime is north (scenario-local z grows south).
    public float PrimeSide => AlexanderNorth ? -1f : 1f;

    public InceptionDebuff DebuffOf(PartyRole role) => Debuffs.TryGetValue(role, out var debuff) ? debuff : InceptionDebuff.None;

    public IReadOnlyList<PartyRole> Holders(InceptionDebuff debuff) => PerRole.All.Where(r => DebuffOf(r) == debuff).ToList();

    // Outside the arena's edge, two on Brute Justice's side toward Alexander Prime and two on Cruise
    // Chaser's toward Shanoa. UNVERIFIED: how far out.
    public const float SphereSpawnRadius = 22f;

    public Vector2 SphereSpawn(int sphere) => Vector2.Normalize(sphere switch
    {
        0 => new Vector2(-18.1f, 7f * PrimeSide),
        1 => new Vector2(-19.3f, 2f * PrimeSide),
        2 => new Vector2(18.8f, -5f * PrimeSide),
        _ => new Vector2(17.3f, -9f * PrimeSide),
    }) * SphereSpawnRadius;

    public TeaP3InceptionState(Rng rng, TeaP3InceptionStateOverrides overrides)
    {
        AlexanderNorth = overrides.AlexanderNorth ?? rng.NextBool();
        var order = rng.Shuffle(PerRole.All).ToList();
        Tethered = order.Take(4).ToList();
        CrystalDroppers = PerRole.All.Where(r => !Tethered.Contains(r)).ToList();
        HeartHeading = overrides.HeartHeading ?? 45f * rng.Next(8);

        var dps = rng.Shuffle(PerRole.All.Where(r => (int)r >= 4)).ToList();
        Debuffs = new Dictionary<PartyRole, InceptionDebuff>
        {
            [dps[0]] = InceptionDebuff.SharedSentence,
            [dps[1]] = InceptionDebuff.AggravatedAssault,
            [dps[2]] = InceptionDebuff.AggravatedAssault,
            [dps[3]] = InceptionDebuff.RestrainingOrder,
            [rng.NextBool() ? PartyRole.MainTank : PartyRole.OffTank] = InceptionDebuff.RestrainingOrder,
        };
    }
}
