using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using Actions = AnoMech.Scenarios.Top.TopActions;

namespace AnoMech.Scenarios.Top.P3HelloWorld;

// TOP P3's Hello, World, from the boss's cast to Critical Error: four rounds 21s apart, each with two
// red and two blue towers, a stack and a defamation bug, a remote and a local tether to break, and
// the two rots to pass on. Timings and tower spots follow one replay reconstructed by
// Knucklesssss/AnoMech-TW (UNVERIFIED: the tower spots are that pull's, not rolled).
public sealed class TopP3HelloWorldScenario : IScenario
{
    public string Name => "Hello, World";
    public IPhase Phase => TopZone.P3;

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP3HelloWorldJpAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly TopP3HelloWorldSettingsWindow settingsWindow = new();

    public static readonly float[] TowersAppear = [23.40f, 44.46f, 65.52f, 86.59f];
    public static readonly float[] TethersGoLive = [32.26f, 53.22f, 74.25f, 95.23f];
    public static readonly float[] NextPrepTethers = [33.24f, 54.25f, 75.23f];
    public static readonly float[] RoundResolves = [33.38f, 54.43f, 75.50f, 96.57f];

    public static readonly Vector2[][] DefamationTowers =
    [
        [new(14f, 0f), new(0f, -14f)],
        [new(0f, -14f), new(-14f, 0f)],
        [new(9.9f, 9.9f), new(9.9f, -9.9f)],
        [new(-9.9f, -9.9f), new(-9.9f, 9.9f)],
    ];

    public static readonly Vector2[][] StackTowers =
    [
        [new(0f, 14f), new(-14f, 0f)],
        [new(14f, 0f), new(0f, 14f)],
        [new(-9.9f, 9.9f), new(-9.9f, -9.9f)],
        [new(9.9f, -9.9f), new(9.9f, 9.9f)],
    ];

    private const float RealTetherDuration = 10f;
    private const float PendingBugDuration = 21f;

    private static readonly float[] PrepLocalDuration = [44f, 86f, 65f, 23f];
    private static readonly float[] PrepRemoteDuration = [86f, 44f, 23f, 65f];

    private SimWorld world = null!;
    private TopP3HelloWorldState state = null!;
    private TopP3HelloWorldMechanics mechanics = null!;
    private SimEnemy? omega;
    private readonly SimTether?[] pairTethers = new SimTether?[TopP3HelloWorldState.Pairs];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new TopP3HelloWorldState(world.Rng, world.Party, settingsWindow.Overrides);
        mechanics = new TopP3HelloWorldMechanics(world, () => omega);
        Array.Clear(pairTethers);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TopP3HelloWorldState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, PlacePlayersSouthOfOmega);
        world.Events.Add(0.00f, SpawnOmega);
        world.Events.Add(4.25f, () => omega?.Cast(Actions.HelloWorldP3));
        world.Events.Add(9.22f, HandOutCodeSmells);
        world.Events.Add(12.26f, StartTheCycle);
        for (var r = 0; r < TopP3HelloWorldState.Rounds; r++)
        {
            var round = r;
            world.Events.Add(TowersAppear[round], () => ShowTowers(round));
            world.Events.Add(TethersGoLive[round], () => GoLive(round));
            if (round < TopP3HelloWorldState.Rounds - 1)
                world.Events.Add(NextPrepTethers[round], () => PrepTethers(round + 1));
            world.Events.Add(RoundResolves[round], () => Resolve(round));
        }
        world.Events.Add(109.76f, () => omega?.Cast(Actions.CriticalError));
        world.Events.Add(118.00f, () => { });
    }

    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        instanceWorld.Events.Add(0.10f, () => instanceWorld.Map.AddEffect(0x00200010, 0x01));
        instanceWorld.Events.Add(0.10f, () => instanceWorld.Map.AddEffect(0x00020004, 0x0B));
        instanceWorld.Events.Add(0.10f, () => instanceWorld.Map.AddEffect(0x00080004, 0x0A));
        instanceWorld.Events.Add(0.10f, () => instanceWorld.Map.AddEffect(0x04000004, 0x01));
    }

    public void Tick(float delta, float elapsed) => mechanics.Tick(elapsed);

    public void OnTetherEnded(TetherEnded ended)
    {
        var tetherId = ended.Tether.TetherId;
        if (tetherId is TetherId.HWPrepRemote or TetherId.HWPrepLocal)
        {
            if (ended.Reason == TetherEndReason.EndDied) Explode(ended.Tether, Actions.HwTetherFail);
            return;
        }
        if (tetherId is not (TetherId.HWRemote or TetherId.HWLocal)) return;
        Explode(ended.Tether, ended.Reason == TetherEndReason.Stretched ? Actions.HwTetherBreak : Actions.HwTetherFail);
    }

    private void Explode(SimTether tether, EnemyAction explosion)
    {
        tether.Despawn();
        if (tether.A is not { } a || tether.B is not { } b) return;
        omega?.CastFromHelper(explosion, at: new Placement(a.Position, 0f));
        omega?.CastFromHelper(explosion, at: new Placement(b.Position, 0f));
    }

    private SimCharacter? Member(int pair, int member) => world.Party.Get(state.At(pair, member));

    private IEnumerable<SimCharacter> PairMembers(int pair) =>
        new[] { Member(pair, 0), Member(pair, 1) }.Where(m => m is not null && m.IsAlive()).Cast<SimCharacter>();

    private void PlacePlayersSouthOfOmega()
    {
        foreach (var player in world.Party.Players().ToList())
            if (player.IsAlive()) player.TeleportTo(new Placement(new Vector3(0f, 0f, 6f), MathF.PI));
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
    }

    private void HandOutCodeSmells()
    {
        foreach (var m in PairMembers(0))
        {
            m.AddStatus(StatusId.SynchronizationCodeSmell, 3f);
            m.AddStatus(StatusId.UnderflowCodeSmell, 3f);
        }
        foreach (var m in PairMembers(1))
        {
            m.AddStatus(StatusId.OverflowCodeSmell, 3f);
            m.AddStatus(StatusId.PerformanceCodeSmell, 3f);
        }
        for (var pair = 0; pair < TopP3HelloWorldState.Pairs; pair++)
            foreach (var m in PairMembers(pair))
            {
                m.AddStatus(StatusId.HWPrepLocalTether, PrepLocalDuration[pair]);
                m.AddStatus(StatusId.HWPrepRemoteTether, PrepRemoteDuration[pair]);
                m.AddStatus(StatusId.LatentSynchronizationBug, 69f);
            }
        foreach (var m in PairMembers(3)) m.AddStatus(StatusId.LatentDefect, 27f);
    }

    private void StartTheCycle()
    {
        foreach (var m in PairMembers(0)) m.AddStatus(StatusId.CriticalSynchronizationBug, PendingBugDuration);
        foreach (var m in PairMembers(1)) m.AddStatus(StatusId.CriticalOverflowBug, PendingBugDuration);
        for (var member = 0; member < 2; member++)
        {
            mechanics.Infect(state.At(0, member), StatusId.CriticalUnderflowBug);
            mechanics.Infect(state.At(1, member), StatusId.CriticalPerformanceBug);
        }
        PrepTethers(0);
    }

    private void PrepTethers(int round)
    {
        Tie(TopP3HelloWorldState.LocalPair(round), TetherId.HWPrepLocal, live: false);
        Tie(TopP3HelloWorldState.RemotePair(round), TetherId.HWPrepRemote, live: false);
    }

    private void GoLive(int round)
    {
        var local = TopP3HelloWorldState.LocalPair(round);
        var remote = TopP3HelloWorldState.RemotePair(round);
        foreach (var m in PairMembers(local)) m.RemoveStatus(StatusId.HWPrepLocalTether);
        foreach (var m in PairMembers(remote)) m.RemoveStatus(StatusId.HWPrepRemoteTether);
        Tie(local, TetherId.HWLocal, live: true);
        Tie(remote, TetherId.HWRemote, live: true);
    }

    private void Tie(int pair, ushort tetherId, bool live)
    {
        pairTethers[pair]?.Despawn();
        pairTethers[pair] = null;
        if (Member(pair, 0) is not { } a || Member(pair, 1) is not { } b) return;
        if (!live)
        {
            pairTethers[pair] = world.Tether(a, b, tetherId);
            return;
        }
        var local = tetherId == TetherId.HWLocal;
        pairTethers[pair] = world.Tether(a, b, tetherId, RealTetherDuration, local ? StatusId.HWLocalTether : StatusId.HWRemoteTether)
            .BreaksWhen(t => local ? t.StretchLt(Geometry.HwTetherBreakDistance) : t.StretchGt(Geometry.HwTetherBreakDistance));
    }

    private void ShowTowers(int round)
    {
        omega?.Cast(Actions.LatentDefect);
        foreach (var tower in StackTowers[round])
            omega?.CastFromHelper(Actions.CascadingLatentDefect, at: new Placement(new Vector3(tower.X, 0f, tower.Y), 0f));
        foreach (var tower in DefamationTowers[round])
            omega?.CastFromHelper(Actions.LatentPerformanceDefect, at: new Placement(new Vector3(tower.X, 0f, tower.Y), 0f));
    }

    private void Resolve(int round)
    {
        foreach (var tower in StackTowers[round]) mechanics.ResolveTower(tower, StatusId.CascadingLatentDefect);
        foreach (var tower in DefamationTowers[round]) mechanics.ResolveTower(tower, StatusId.LatentPerformanceDefect);

        foreach (var m in PairMembers(TopP3HelloWorldState.StackPair(round)).Concat(PairMembers(TopP3HelloWorldState.RemotePair(round))).ToList())
            omega?.CastFromHelper(Actions.CriticalSynchronizationBugHit, m);
        foreach (var m in PairMembers(TopP3HelloWorldState.DefamationPair(round)).Concat(PairMembers(TopP3HelloWorldState.LocalPair(round))).ToList())
            omega?.CastFromHelper(Actions.CriticalOverflowBugHit, m);

        if (round >= TopP3HelloWorldState.Rounds - 1) return;
        foreach (var m in PairMembers(TopP3HelloWorldState.StackPair(round + 1))) m.AddStatus(StatusId.CriticalSynchronizationBug, PendingBugDuration);
        foreach (var m in PairMembers(TopP3HelloWorldState.DefamationPair(round + 1))) m.AddStatus(StatusId.CriticalOverflowBug, PendingBugDuration);
    }
}
