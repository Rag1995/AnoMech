using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Top.P3Monitors;

// P3's Oversampled Wave Cannon: Omega, facing north, fires from one side, and three players carry a
// monitor on their left or right. Each source hits two players on its side with a 7y circle.
public sealed class TopP3MonitorsState
{
    public const int Monitors = 3;

    public bool BossRight { get; }
    public IReadOnlyDictionary<PartyRole, bool> MonitorRight { get; }

    public TopP3MonitorsState(Rng rng, PartyRole playerRole, TopP3MonitorsStateOverrides overrides)
    {
        BossRight = overrides.BossRight ?? rng.NextBool();
        var forced = overrides.Monitor.Resolve(playerRole);
        var holders = forced.Where(f => f.Value).Select(f => f.Role).Take(Monitors).ToList();
        var excluded = forced.Where(f => !f.Value).Select(f => f.Role).ToHashSet();
        holders.AddRange(rng.Shuffle(Enum.GetValues<PartyRole>().Where(r => !holders.Contains(r) && !excluded.Contains(r)))
            .Take(Monitors - holders.Count));
        MonitorRight = holders.ToDictionary(r => r, _ => rng.NextBool());
    }

    public bool HasMonitor(PartyRole role) => MonitorRight.ContainsKey(role);
}
