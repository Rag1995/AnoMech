using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Tea.P4AlmightyJudgment;

// Per-run randomization: the order the three sets of circles show in, and whom Irresistible Grace
// lands on.
public sealed class TeaP4AlmightyJudgmentState
{
    // The three sets, scenario-local XZ. Together they cover a 5x5 grid 8y apart, every point once,
    // so a spot struck last always sits beside one struck first.
    public static readonly IReadOnlyList<Vector2[]> Sets =
    [
        [
            new(-16f, -16f), new(16f, -16f), new(8f, -8f), new(-8f, 0f), new(0f, 0f), new(8f, 0f),
            new(-8f, 8f), new(-16f, 16f), new(16f, 16f),
        ],
        [
            new(0f, -16f), new(-8f, -8f), new(-16f, -8f), new(16f, 0f), new(-16f, 8f), new(0f, 8f),
            new(-8f, 16f), new(8f, 16f),
        ],
        [
            new(-8f, -16f), new(8f, -16f), new(0f, -8f), new(16f, -8f), new(-16f, 0f), new(8f, 8f),
            new(16f, 8f), new(0f, 16f),
        ],
    ];

    public static readonly IReadOnlyList<int[]> Orders =
        [[0, 1, 2], [0, 2, 1], [1, 0, 2], [1, 2, 0], [2, 0, 1], [2, 1, 0]];

    // The set each of the three waves strikes.
    public IReadOnlyList<int> Order { get; }
    public PartyRole GraceTarget { get; }

    public Vector2[] Wave(int wave) => Sets[Order[wave]];

    public TeaP4AlmightyJudgmentState(Rng rng, TeaP4AlmightyJudgmentStateOverrides overrides)
    {
        Order = overrides.Order is { } index ? Orders[index] : rng.Shuffle(Enumerable.Range(0, 3)).ToList();
        GraceTarget = rng.NextRole();
    }
}
