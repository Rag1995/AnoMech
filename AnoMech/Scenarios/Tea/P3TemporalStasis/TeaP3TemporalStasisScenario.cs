using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea.P3TemporalStasis;

// Alexander Prime's Temporal Stasis. Time 0 is its cast. Brute Justice and Cruise Chaser stand either
// side of the centre; the party gets two Aggravated Assaults, a House Arrest pair, a Restraining Order
// pair and two without. When the cast ends time stops and everyone freezes where they stand; the
// tethers are checked, the Aggravated Assaults take a small hit, then Cruise Chaser's Alpha Swords go to
// its three nearest and Brute Justice's Flarethrowers to its two nearest. A second hit kills, and any
// hit kills an Aggravated Assault.
//
// Timeline after cactbot's and BossMod Reborn's TEA modules.
public sealed class TeaP3TemporalStasisScenario : IScenario
{
    private const float Debuffs = 0.8f;
    public const float StasisCastEnds = 8.0f;
    public const float TimeStops = 9.2f;
    // UNVERIFIED: how long time stays stopped.
    private const float StoppedFor = 7.0f;
    private const float Surety = 11.1f;
    private static readonly float[] AlphaSwords = [13.1f, 14.1f, 15.2f];
    private static readonly float[] Flarethrowers = [13.2f, 15.4f];

    public string Name => "Temporal Stasis";
    public IPhase Phase => TeaZone.P3;
    public IReadOnlyList<IScenarioAi> AiStrats => [new TeaP3TemporalStasisJpAi()];
    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;

    private const float HouseArrestReach = 5f;
    private const float RestrainingOrderReach = 30f;
    // UNVERIFIED: where Alexander Prime floats while he casts it.
    private static readonly Vector3 AlexanderPrimeSpot = new(0f, 0f, -14f);

    private readonly TeaP3TemporalStasisSettingsWindow settingsWindow = new();
    private SimWorld world = null!;
    private SimParty party = null!;
    private TeaP3TemporalStasisState state = null!;
    private SimEnemy? alexanderPrime;
    private SimEnemy? bruteJustice;
    private SimEnemy? cruiseChaser;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        state = new TeaP3TemporalStasisState(world.Rng, party, settingsWindow.Overrides);
        DiagnosticLog.Info($"[TeaP3TemporalStasis] Roll: Brute Justice {(state.BruteJusticeWest ? "west" : "east")}, "
                           + $"debuffs {string.Join(" ", PerRole.All.Select(r => $"{r}={state.DebuffOf(r)}"))}.");

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TeaP3TemporalStasisState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnActors);
        world.Events.Add(0f, () => alexanderPrime?.Cast(ActionId.TemporalStasis));
        world.Events.Add(0.5f, () =>
        {
            bruteJustice?.PlayActionTimeline(ActionTimelineId.WarpEnd);
            cruiseChaser?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        });
        world.Events.Add(Debuffs, Convict);
        world.Events.Add(TimeStops, StopTime);
        world.Events.Add(Surety, Judge);
        world.Events.Add(AlphaSwords[0], () => BaitNearest(cruiseChaser, TeaActions.AlphaSwordP3, AlphaSwords));
        world.Events.Add(Flarethrowers[0], () => BaitNearest(bruteJustice, TeaActions.FlarethrowerP3, Flarethrowers));
        world.Events.Add(TimeStops + StoppedFor + 1.0f, () =>
        {
            bruteJustice?.PlayActionTimeline(ActionTimelineId.WarpStart);
            cruiseChaser?.PlayActionTimeline(ActionTimelineId.WarpStart);
        });
    }

    public void Tick(float delta, float elapsed) { }

    private void SpawnActors()
    {
        alexanderPrime = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.AlexanderPrime, NameId: BNpcNameId.AlexanderPrime, Level: Level,
            Targetable: false, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible,
            Placement: new Placement(AlexanderPrimeSpot, 0f), LayoutId: BNpcLayoutId.AlexanderPrime, ModelState: 0x15));
        bruteJustice = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.BruteJustice, NameId: BNpcNameId.BruteJustice, Level: Level,
            Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(new Vector3(state.BruteJusticeX, 0f, 0f), 0f), LayoutId: BNpcLayoutId.BruteJustice));
        cruiseChaser = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.CruiseChaser, NameId: BNpcNameId.CruiseChaser, Level: Level,
            Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(new Vector3(state.CruiseChaserX, 0f, 0f), 0f), LayoutId: BNpcLayoutId.CruiseChaser));
    }

    private SimCharacter? Living(PartyRole role) => party.Get(role) is { } member && member.IsAlive() ? member : null;

    private IEnumerable<SimCharacter> Living(StasisDebuff debuff) => state.Holders(debuff).Select(Living).OfType<SimCharacter>();

    private void Convict()
    {
        var until = Surety - Debuffs;
        foreach (var member in Living(StasisDebuff.AggravatedAssault)) member.AddStatus(StatusId.AggravatedAssault, until + 6f);
        Tether(StasisDebuff.HouseArrest, StatusId.HouseArrest, TetherId.HouseArrest, until);
        Tether(StasisDebuff.RestrainingOrder, StatusId.RestrainingOrder, TetherId.RestrainingOrder, until);
    }

    private void Tether(StasisDebuff debuff, ushort statusId, ushort tetherId, float seconds)
    {
        var pair = Living(debuff).ToList();
        foreach (var member in pair) member.AddStatus(statusId, seconds);
        if (pair.Count == 2) world.Tether(pair[0], pair[1], tetherId, seconds);
    }

    private void StopTime()
    {
        foreach (var member in PerRole.All.Select(Living).OfType<SimCharacter>())
        {
            member.StopMoving();
            member.AddStatus(StatusId.TemporalDisplacement, StoppedFor);
        }
    }

    private void Judge()
    {
        foreach (var member in Living(StasisDebuff.AggravatedAssault))
            alexanderPrime?.CastFromHelper(TeaActions.PlaintOfSeverity, member);
        CheckPair(StasisDebuff.HouseArrest, d => d > HouseArrestReach);
        CheckPair(StasisDebuff.RestrainingOrder, d => d < RestrainingOrderReach);
    }

    private void CheckPair(StasisDebuff debuff, Func<float, bool> failed)
    {
        var pair = Living(debuff).ToList();
        if (pair.Count != 2) return;
        var distance = Vector2.Distance(Flat(pair[0].Position), Flat(pair[1].Position));
        DiagnosticLog.Info($"[TeaP3TemporalStasis] {debuff}: {distance:F1}y apart.");
        if (!failed(distance)) return;
        foreach (var member in pair) alexanderPrime?.CastFromHelper(TeaActions.DivineRetributionTether, member);
    }

    // Each robot picks its nearest players as time stops them, nearest first, one per hit.
    private void BaitNearest(SimEnemy? robot, EnemyAction action, float[] times)
    {
        if (robot is null) return;
        var baits = PerRole.All.Select(Living).OfType<SimCharacter>()
            .OrderBy(m => Vector2.Distance(Flat(m.Position), Flat(robot.Position)))
            .Take(times.Length).ToList();
        for (var k = 0; k < baits.Count; k++)
        {
            var bait = baits[k];
            world.Events.Add(times[k] - times[0], () => robot.Cast(action, bait));
        }
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);
}
