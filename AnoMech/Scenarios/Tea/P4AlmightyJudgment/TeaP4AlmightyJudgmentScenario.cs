using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea.P4AlmightyJudgment;

// Perfect Alexander's Almighty Judgment and the Irresistible Grace after it. Time 0 is Almighty
// Judgment's cast. Three sets of circles show one after another, then strike in the same order 2s
// apart, the first as Irresistible Grace, a stack for the whole party, starts casting.
//
// Timeline after cactbot's and BossMod Reborn's TEA modules.
public sealed class TeaP4AlmightyJudgmentScenario : IScenario
{
    public static readonly float[] Reveals = [6.1f, 8.15f, 10.1f];
    public static readonly float[] Strikes = [14.2f, 16.2f, 18.2f];

    public string Name => "Almighty Judgment";
    public IPhase Phase => TeaZone.P4;
    public IReadOnlyList<IScenarioAi> AiStrats => [new TeaP4AlmightyJudgmentJpAi()];
    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    // UNVERIFIED: the first Almighty Judgment comes about this far into P4's track, counted from cactbot's P4 sync.
    public float BgmSecondsAtStart => 223.2f;

    private readonly TeaP4AlmightyJudgmentSettingsWindow settingsWindow = new();
    private SimWorld world = null!;
    private SimParty party = null!;
    private TeaP4AlmightyJudgmentState state = null!;
    private SimEnemy? perfectAlexander;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        state = new TeaP4AlmightyJudgmentState(world.Rng, settingsWindow.Overrides);
        DiagnosticLog.Info($"[TeaP4AlmightyJudgment] Roll: sets {string.Join(" ", state.Order)}, Irresistible Grace on {state.GraceTarget}.");

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TeaP4AlmightyJudgmentState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnPerfectAlexander);
        world.Events.Add(0f, () => perfectAlexander?.Cast(ActionId.AlmightyJudgment));
        for (var wave = 0; wave < Reveals.Length; wave++)
        {
            var set = state.Wave(wave);
            world.Events.Add(Reveals[wave], () => Reveal(set));
        }
        world.Events.Add(Strikes[0], IrresistibleGrace);
        for (var wave = 0; wave < Strikes.Length; wave++)
        {
            var set = state.Wave(wave);
            world.Events.Add(Strikes[wave], () => Strike(set));
        }
    }

    private void SpawnPerfectAlexander()
    {
        perfectAlexander = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.PerfectAlexander, NameId: BNpcNameId.PerfectAlexander, Level: Level,
            Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible,
            Placement: new Placement(Vector3.Zero, 0f)));
    }

    private void Reveal(Vector2[] set)
    {
        foreach (var spot in set)
            perfectAlexander?.CastFromHelper(ActionId.AlmightyJudgmentReveal, Ground(spot), new Placement(Ground(spot), 0f));
    }

    private void Strike(Vector2[] set)
    {
        foreach (var spot in set)
            perfectAlexander?.CastFromHelper(TeaActions.AlmightyJudgmentStrike, Ground(spot), new Placement(Ground(spot), 0f));
    }

    private void IrresistibleGrace()
    {
        var target = Living(state.GraceTarget) ?? PerRole.All.Select(Living).OfType<SimCharacter>().FirstOrDefault();
        if (target is not null) perfectAlexander?.Cast(TeaActions.IrresistibleGrace, target);
    }

    private SimCharacter? Living(PartyRole role) => party.Get(role) is { } member && member.IsAlive() ? member : null;

    private static Vector3 Ground(Vector2 spot) => new(spot.X, 0f, spot.Y);
}
