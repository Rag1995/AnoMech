using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using Actions = AnoMech.Scenarios.Top.TopActions;

namespace AnoMech.Scenarios.Top.P4BlueScreen;

// TOP P4: three rounds of a spread Wave Cannon (a line through everyone), its echo down the same
// lines 5s later and a stack Wave Cannon through two marked players, with two sets of Wave
// Repeater rings, then Blue Screen. Timings and IDs follow YS6720/AnoMechTL's recording.
public sealed class TopP4BlueScreenScenario : IScenario
{
    public string Name => "Blue Screen";
    public IPhase Phase => TopZone.P4;

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP4BlueScreenJpAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly TopP4BlueScreenSettingsWindow settingsWindow = new();

    public static readonly float[] StackMarked = [11.84f, 21.98f, 32.22f];
    public static readonly float[] EchoCast = [14.36f, 24.55f, 34.80f];
    public static readonly float[] SpreadHits = [14.90f, 25.09f, 35.34f];
    public static readonly float[] EchoHits = [19.66f, 29.81f, 40.06f];
    public static readonly float[] StackHits = [19.84f, 29.99f, 40.24f];
    public static readonly float[] WaveRepeaterCast = [17.35f, 34.80f];
    // The inner circle lands with the cast's end; then the three rings, ~2.05s apart.
    public static readonly float[][] RingHits = [[24.42f, 26.47f, 28.52f], [41.89f, 43.94f, 45.98f]];

    private const float HitVulnerability = 1.93f;

    private SimWorld world = null!;
    private TopP4BlueScreenState state = null!;
    private SimEnemy? omega;
    private Vector2[] echoDirections = [];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new TopP4BlueScreenState(world.Rng, world.Party, settingsWindow.Overrides);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TopP4BlueScreenState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, SpawnOmega);
        world.Events.Add(9.30f, () => omega?.Cast(Actions.P4WaveCannonStart));
        for (var round = 0; round < TopP4BlueScreenState.Rounds; round++)
        {
            var r = round;
            world.Events.Add(StackMarked[r], () => MarkStacks(r));
            world.Events.Add(EchoCast[r], StartEcho);
            world.Events.Add(SpreadHits[r], () => ResolveSpread(r));
            world.Events.Add(EchoHits[r], () => ResolveEcho(r));
            world.Events.Add(StackHits[r], () => ResolveStacks(r));
        }
        foreach (var at in WaveRepeaterCast)
            world.Events.Add(at, () => omega?.CastFromHelper(Actions.WaveRepeater, at: new Placement(Vector3.Zero, 0f)));
        foreach (var set in RingHits)
            for (var ring = 0; ring < set.Length; ring++)
            {
                var r = ring;
                world.Events.Add(set[r], () => omega?.CastFromHelper(Actions.WaveRepeaterRings[r], at: new Placement(Vector3.Zero, 0f)));
            }
        world.Events.Add(24.42f, () => omega?.Cast(Actions.P4WaveCannonVisual2));
        world.Events.Add(34.80f, () => omega?.Cast(Actions.P4WaveCannonVisual3));
        world.Events.Add(47.05f, () => omega?.Cast(Actions.BlueScreen));
        world.Events.Add(55.11f, () => omega?.CastFromHelper(Actions.BlueScreenSuccess, at: new Placement(Vector3.Zero, 0f)));
        world.Events.Add(57.10f, () => { });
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
            if (player.IsAlive()) player.TeleportTo(new Placement(new Vector3(0f, 0f, 9f), MathF.PI));
    }

    private void MarkStacks(int round)
    {
        foreach (var role in state.StackTargets[round])
            if (world.Party.Get(role) is { } member && member.IsAlive())
                omega?.CastFromHelper(Actions.P4StackMarker, member, at: new Placement(Vector3.Zero, 0f));
    }

    private Vector2?[] Snapshot() => Enumerable.Range(0, 8).Select(i =>
        world.Party.Get(i) is { } m && m.IsAlive() ? (Vector2?)new Vector2(m.Position.X, m.Position.Z) : null).ToArray();

    private static Placement Along(Vector2 direction) => new(Vector3.Zero, MathF.Atan2(direction.X, direction.Y));

    // The echo's lines are where everyone stands as it starts.
    private void StartEcho()
    {
        echoDirections = [.. Snapshot().OfType<Vector2>()];
        foreach (var direction in echoDirections)
            omega?.CastFromHelper(Actions.P4WaveCannonEcho, at: Along(direction));
    }

    private void ResolveSpread(int round)
    {
        var positions = Snapshot();
        foreach (var direction in positions.OfType<Vector2>())
            omega?.CastFromHelper(Actions.P4WaveCannonSpread, at: Along(direction));
        Kill(TopP4BlueScreenMechanics.FailedSpreads(positions), ActionId.P4WaveCannonSpread, $"round {round + 1}: someone else's line went through you, spread out");
        Hit(ActionId.P4WaveCannonSpread);
    }

    private void ResolveEcho(int round)
    {
        omega?.Cast(round == 1 ? Actions.P4WaveCannonVisual1 : round == 2 ? Actions.P4WaveCannonVisual4 : Actions.P4WaveCannonVisual2);
        var positions = Snapshot();
        Kill([.. positions.Select(p => p is { } pos && echoDirections.Any(d => TopP4BlueScreenMechanics.LineContains(d, pos)))],
            ActionId.WaveCannon_7B80, $"round {round + 1}: still on a spread line when its echo came back");
    }

    private void ResolveStacks(int round)
    {
        var positions = Snapshot();
        var targets = state.StackTargets[round].Select(r => (int)r).ToArray();
        foreach (var target in targets)
            if (positions[target] is { } direction)
                omega?.CastFromHelper(Actions.P4WaveCannonStack, at: Along(direction));
        Kill(TopP4BlueScreenMechanics.FailedStacks(positions, targets), ActionId.P4WaveCannonStack,
            $"round {round + 1}: each stack line takes four, and everyone exactly one");
        Hit(ActionId.P4WaveCannonStack);
    }

    private void Kill(bool[] failed, uint actionId, string explanation)
    {
        for (var i = 0; i < failed.Length; i++)
            if (failed[i] && world.Party.Get(i) is { } m && m.IsAlive())
                m.Die(actionId, explanation);
    }

    private void Hit(uint actionId)
    {
        for (var i = 0; i < 8; i++)
        {
            if (world.Party.Get(i) is not { } m || !m.IsAlive()) continue;
            if (m.HasStatus(StatusId.MagicVulnerabilityUp)) m.Die(actionId, "hit again while still vulnerable from the last line");
            else m.AddStatus(StatusId.MagicVulnerabilityUp, HitVulnerability);
        }
    }
}
