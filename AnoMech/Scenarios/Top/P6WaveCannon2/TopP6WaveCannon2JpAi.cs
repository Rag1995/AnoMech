using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P6WaveCannon2;

// Exasquares and the Wave Cannon after them with Lily Doll's pairs; the same route the JP P6 strat
// takes for its second Cosmo Arrow.
public sealed class TopP6WaveCannon2JpAi : IScenarioAi<TopP6WaveCannon2State>
{
    public string Name => "JP · Lily Doll";
    public string? Group => "JP";

    public void Run(TopP6WaveCannon2State state, SimWorld world) => LilyDollSecondArrow.Run(new AiManager(world), 0f, state.InFirst);
}
