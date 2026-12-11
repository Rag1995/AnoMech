using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P6AlphaOmega;

// One run's rolls. Unlimited Wave Cannon's exaflares start from any of the eight compass points
// and turn either way.
public sealed class TopP6AlphaOmegaState
{
    public TopP6Timeline Timeline { get; }
    public bool FirstArrowInFirst { get; }
    public bool SecondArrowInFirst { get; }
    public (float StartDegrees, bool Clockwise)[] Unlimited { get; }
    public PartyRole[][] ProteanOrder { get; }
    public PartyRole[] WildChargeTarget { get; }
    public PartyRole[][] MeteorSpreadOrder { get; }
    public bool D3Flare { get; }
    public IReadOnlyList<PartyRole> Flares { get; }

    public TopP6AlphaOmegaState(Rng rng, SimParty party, TopP6Start start)
    {
        Timeline = new TopP6Timeline(start);
        FirstArrowInFirst = rng.NextBool();
        SecondArrowInFirst = rng.NextBool();
        Unlimited = [(rng.Next(8) * 45f, rng.NextBool()), (rng.Next(8) * 45f, rng.NextBool())];
        ProteanOrder = [RoleList.Random(rng, party).List, RoleList.Random(rng, party).List];
        WildChargeTarget = [rng.NextRole(), rng.NextRole()];
        MeteorSpreadOrder = [RoleList.Random(rng, party).List, RoleList.Random(rng, party).List];
        D3Flare = rng.NextBool();
        var others = rng.Shuffle(PerRole.All.Where(r => r != PartyRole.PhysRangedDps)).ToList();
        Flares = D3Flare ? [PartyRole.PhysRangedDps, others[0], others[1]] : [others[0], others[1], others[2]];
    }
}
