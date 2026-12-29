using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top.P5Sigma;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class TopP5SigmaMoogleAiTests
{
    private static readonly int Moogle = new TopP5SigmaScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is TopP5SigmaMoogleAi)
        .index;

    [TestCase(0, 2, 0)]
    [TestCase(0, 4, 4)]
    [TestCase(6, 1, 1)]
    [TestCase(2, 4, 4)]
    [TestCase(7, 3, 7)]
    [TestCase(4, 6, 4)]
    public void WaveCannonBaitsFollowWestToEastLineup(int firstSkip, int secondSkip, int westSkip)
    {
        PartyRole[] order = [MainTank, OffTank, RegenHealer, ShieldHealer, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];
        var eastSkip = westSkip == firstSkip ? secondSkip : firstSkip;
        var positions = new Dictionary<PartyRole, Vector3>();
        var options = new ScenarioRunOptions
        {
            StopAt = 30.5f,
            Overrides = o =>
            {
                var overrides = (TopP5SigmaStateOverrides)o;
                overrides.NewNorthA = Direction.N;
                overrides.Order = order;
                overrides.WaveCannonSkips = (firstSkip, secondSkip);
            },
            Probe = p =>
            {
                if (!p.Crossed(30f)) return;
                foreach (var role in order)
                    positions[role] = p.Member(role)!.Position;
            },
        };
        var run = ScenarioRun.Execute(typeof(TopP5SigmaScenario), Moogle, seed: 1, options);
        Assert.That(run.Passed, Is.True, run.ToString);

        Assert.Multiple(() =>
        {
            Assert.That(positions[order[westSkip]].X, Is.Negative, "NW bait X");
            Assert.That(positions[order[westSkip]].Z, Is.Negative, "NW bait Z");
            Assert.That(positions[order[eastSkip]].X, Is.Positive, "NE bait X");
            Assert.That(positions[order[eastSkip]].Z, Is.Negative, "NE bait Z");
        });
    }
}
