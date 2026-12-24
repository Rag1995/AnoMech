using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using Actions = AnoMech.Scenarios.Top.TopActions;

namespace AnoMech.Scenarios.Top.P3Monitors;

// TOP P3's Oversampled Wave Cannon, alone: the monitors are handed out, Omega casts, and every
// source fires at two players on its monitor's side. A second circle on anyone is lethal through
// the first's Magic Vulnerability Up. Timings follow YS6720/AnoMechTL's recording.
public sealed class TopP3MonitorsScenario : IScenario
{
    public string Name => "Monitors";
    public IPhase Phase => TopZone.P3;

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP3MonitorsJpAi(hFirst: false), new TopP3MonitorsJpAi(hFirst: true), new TopP3MonitorsCrossAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly TopP3MonitorsSettingsWindow settingsWindow = new();

    public const float MonitorsHandedOut = 5.10f;
    public const float CircleTime = 15.245f;
    private const float MonitorDuration = 10.09f;

    private SimWorld world = null!;
    private TopP3MonitorsState state = null!;
    private SimEnemy? omega;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new TopP3MonitorsState(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TopP3MonitorsState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, SpawnOmega);
        world.Events.Add(MonitorsHandedOut, HandOutMonitors);
        world.Events.Add(5.18f, () => omega?.Cast(state.BossRight ? Actions.P3OversampledWaveCannonRight : Actions.P3OversampledWaveCannonLeft));
        world.Events.Add(CircleTime, FireMonitors);
        world.Events.Add(19.00f, () => { });
    }

    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        instanceWorld.Events.Add(0.10f, () => instanceWorld.Map.AddEffect(0x00200010, 0x01));
        instanceWorld.Events.Add(0.10f, () => instanceWorld.Map.AddEffect(0x00020004, 0x0B));
        instanceWorld.Events.Add(0.10f, () => instanceWorld.Map.AddEffect(0x00080004, 0x0A));
        instanceWorld.Events.Add(0.10f, () => instanceWorld.Map.AddEffect(0x04000004, 0x01));
    }

    private void SpawnOmega()
    {
        omega = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.OmegaReconfigured,
            NameId: BNpcNameId.OmegaFinal,
            Level: Level,
            Targetable: true,
            EnemyList: EnemyListMode.Always,
            Placement: new Placement(Vector3.Zero, MathF.PI)));
        foreach (var player in world.Party.Players().ToList())
            if (player.IsAlive()) player.TeleportTo(new Placement(new Vector3(0f, 0f, 6f), MathF.PI));
    }

    private void HandOutMonitors()
    {
        foreach (var (role, right) in state.MonitorRight)
            world.Party.Get(role)?.AddStatus(right ? StatusId.PlayerMonitorRight : StatusId.PlayerMonitorLeft, MonitorDuration);
    }

    // CharacterFind.OnSideN: -1 picks the source's right, +1 its left.
    private static int Side(bool right) => right ? -1 : 1;

    private void FireMonitors()
    {
        var targets = new List<SimCharacter>(world.Party.Find.OnSideN(world.Rng, new Placement(Vector3.Zero, MathF.PI), Side(state.BossRight), 2));
        foreach (var (role, right) in state.MonitorRight)
            if (world.Party.Get(role) is { } holder && holder.IsAlive())
                targets.AddRange(world.Party.Find.OnSideN(world.Rng, holder.Placement(), Side(right), 2, exclude: holder));
        foreach (var target in targets.ToList())
            omega?.CastFromHelper(Actions.OversampledWaveCannon, target, at: new Placement(Vector3.Zero, 0f));
    }
}
