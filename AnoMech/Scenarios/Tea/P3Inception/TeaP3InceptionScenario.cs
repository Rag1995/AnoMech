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

namespace AnoMech.Scenarios.Tea.P3Inception;

// Alexander Prime's Inception Formation, through Brute Justice's Super Jump. Time 0 is Inception
// Formation's cast. Alexander Prime takes the north or south edge and Shanoa the opposite one, Brute
// Justice the west edge and Cruise Chaser the east. Four plasmaspheres appear past the edge, tethered
// to four players, and drift toward them until they blow up (6y) and leave a
// green puddle; the other four drop Judgment Crystals (5y). The True Heart appears past Shanoa and
// sets off straight for the centre, toward Alexander Prime; the crystals it meets shatter in pairs,
// nearer pair first, each with a light raidwide, and it turns golden and stops short of the centre,
// where the party beats on it. Brute
// Justice's three Flarethrowers go to his three nearest. Then the Inception debuffs land (a Shared
// Sentence, two Aggravated Assaults, a Restraining Order pair), the True Heart flies off to the edge
// and Alexander Prime appears where it left to strike his Sacrament's cross. Last, from the centre,
// Cruise Chaser's three Alpha Swords go to his three nearest and Brute Justice Super Jumps onto his
// farthest.
//
// Timeline after cactbot's and BossMod Reborn's TEA modules; positions after fuucdayo's PF cheat sheet.
public sealed class TeaP3InceptionScenario : IScenario
{
    private const float FormationEnds = 4.0f;
    private const float Spread = 7.1f;
    public const float Spheres = 11.3f;
    private const float CrystalCast = 15.5f;
    public const float CrystalMarkers = 19.2f;
    public const float CrystalsDrop = 24.3f;
    // The True Heart waits at the edge past Shanoa, then walks in and stops 6.8y short of the centre;
    // the nearer two crystals shatter as it passes them, the other two as it reaches them, and it
    // takes the Enigma Codex.
    private const float HeartAppears = 24.75f;
    private const float HeartSetsOff = 29.6f;
    private const float HeartSpeed = 10.4f;
    private const float HeartStartRadius = 21f;
    public const float HeartStopRadius = 6.78f;
    public const float Shatter = 30.34f;
    private const float SecondShatter = 31.23f;
    private const float HeartAwakens = 31.86f;
    public static readonly float[] Flarethrowers = [35.6f, 37.8f, 39.9f];
    public const float Debuffs = 41.9f;
    private const float InceptionCast = 42.1f;
    // The party beats on the True Heart until it flies off, as Inception's cast ends.
    public const float HeartFlies = 47.6f;
    private const float HeartSucceeds = 51.21f;
    private const float HeartGone = 52.33f;
    private const float AlexanderReturns = 51.6f;
    public const float Resolve = 55.2f;
    public const float Sacrament = 55.5f;
    public const float ChaserToCentre = 57.0f;
    private const float SuperJumpCast = 60.5f;
    public static readonly float[] AlphaSwords = [61.4f, 62.5f, 63.6f];
    public const float SuperJumpLands = 64.4f;

    public string Name => "Inception Formation";
    public IPhase Phase => TeaZone.P3;
    public IReadOnlyList<IScenarioAi> AiStrats => [new TeaP3InceptionJpAi()];
    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;

    // A sphere waits where it appears, then drifts at its player; its tether goes 6.8s in, and it
    // shrinks four times after (ModelScale rows 16-19: 0.85, 0.7, 0.55, 0.4 of full size). It blows
    // up on reaching its player, and its puddle lasts 18.8s.
    private const float SphereSetsOff = 5.8f;
    private const float SphereSpeed = 3.5f;
    private const float SphereTetherGoes = 6.8f;
    private static readonly (float At, uint Scale)[] SphereShrinks = [(7.84f, 16), (9.87f, 17), (11.89f, 18), (13.86f, 19)];
    // UNVERIFIED: how close a sphere comes before it blows up.
    private const float SphereBlowsWithin = 3f;
    private const float SpheresBlowBy = 31f;
    private const float PuddleSeconds = 18.8f;
    private const uint PuddleArg2Base = 0x54;
    private const float HeartFlightSpeed = 10f;
    private const float HeartExitRadius = 21.5f;
    private const float RestrainingOrderReach = 30f;
    private const float JumpLands = 0.93f;

    private readonly TeaP3InceptionSettingsWindow settingsWindow = new();
    private SimWorld world = null!;
    private SimParty party = null!;
    private TeaP3InceptionState state = null!;
    private SimEnemy? alexanderPrime;
    private SimEnemy? bruteJustice;
    private SimEnemy? cruiseChaser;
    private SimEnemy? shanoa;
    private SimEnemy? trueHeart;
    // Each live sphere and the player it drifts toward; a sphere leaves once it blows up.
    private readonly Dictionary<SimEnemy, SimCharacter> spheres = new();
    private readonly List<SimEnemy> crystals = [];
    private uint puddles;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        state = new TeaP3InceptionState(world.Rng, settingsWindow.Overrides);
        spheres.Clear();
        crystals.Clear();
        puddles = 0;
        DiagnosticLog.Info($"[TeaP3Inception] Roll: Alexander Prime {(state.AlexanderNorth ? "north" : "south")}, spheres on {string.Join(" ", state.Tethered)}, "
                           + $"heart flies {state.HeartHeading}, debuffs {string.Join(" ", state.Debuffs.Select(d => $"{d.Key}={d.Value}"))}.");

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TeaP3InceptionState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnActors);
        world.Events.Add(0f, () => alexanderPrime?.Cast(ActionId.InceptionFormation));
        world.Events.Add(FormationEnds + 0.5f, () => alexanderPrime?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(Spread, TakeTheEdges);
        world.Events.Add(Spheres, SpawnSpheres);
        world.Events.Add(CrystalCast, () => alexanderPrime?.Cast(ActionId.JudgmentCrystal));
        world.Events.Add(CrystalMarkers, () =>
        {
            foreach (var member in state.CrystalDroppers.Select(Living).OfType<SimCharacter>())
                member.AttachLockonVfx(LockonId.JudgmentCrystal);
        });
        world.Events.Add(CrystalsDrop, DropCrystals);
        world.Events.Add(CrystalsDrop + 0.3f, () => shanoa?.Cast(ActionId.UndyingAffection));
        world.Events.Add(HeartAppears, SpawnTrueHeart);
        world.Events.Add(HeartSetsOff, HeartSetsOffForTheCentre);
        world.Events.Add(Shatter, () => ShatterPair(nearer: true));
        world.Events.Add(SecondShatter, () => ShatterPair(nearer: false));
        world.Events.Add(HeartAwakens, () => trueHeart?.AddStatus(StatusId.EnigmaCodexHeart, 30f));
        world.Events.Add(Flarethrowers[0], FlarethrowersOnNearest);
        world.Events.Add(Debuffs, Convict);
        world.Events.Add(InceptionCast, () => alexanderPrime?.Cast(ActionId.Inception));
        world.Events.Add(HeartFlies, HeartFliesOff);
        world.Events.Add(HeartSucceeds, () => trueHeart?.Cast(ActionId.TrueHeartSuccess));
        world.Events.Add(AlexanderReturns, AlexanderPrimeAtHeart);
        world.Events.Add(Resolve, Judge);
        world.Events.Add(Sacrament, () => alexanderPrime?.Cast(TeaActions.SacramentInception));
        world.Events.Add(ChaserToCentre - 1.0f, () => cruiseChaser?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(ChaserToCentre, () =>
        {
            cruiseChaser?.SetPosition(new Placement(Vector3.Zero, 0f));
            cruiseChaser?.PlayActionTimeline(ActionTimelineId.WarpEnd);
            alexanderPrime?.PlayActionTimeline(ActionTimelineId.WarpStart);
        });
        world.Events.Add(SuperJumpCast, () => bruteJustice?.Cast(TeaActions.SuperJump));
        world.Events.Add(AlphaSwords[0], AlphaSwordsOnNearest);
        world.Events.Add(SuperJumpLands, SuperJumpOnFarthest);
    }

    public void Tick(float delta, float elapsed)
    {
        foreach (var (sphere, target) in spheres.ToList())
        {
            var near = Vector2.Distance(Flat(sphere.Position), Flat(target.Position)) <= SphereBlowsWithin;
            if (!near && elapsed < SpheresBlowBy && target.IsAlive()) continue;
            spheres.Remove(sphere);
            sphere.SetTarget(null);
            sphere.StopMoving();
            sphere.Cast(TeaActions.Aetheroplasm, sphere.Position);
            var at = sphere.Position;
            var n = puddles++;
            world.Events.Add(0.4f, () => world.SpawnEventObject(new EventObjectSpawnConfig
            {
                EObjId = EObjId.PlasmaspherePuddle,
                Placement = new Placement(new Vector3(at.X, 0f, at.Z), 0f),
                EventId = EObjId.DirectorEventId,
                TargetableStatus = 5,
                Arg2 = (PuddleArg2Base + n) << 16 | 3,
                Lifetime = PuddleSeconds,
            }));
            world.Events.Add(1.0f, sphere.Despawn);
        }
    }

    private Vector3 OnPrimeSide(float distance) => new(0f, 0f, state.PrimeSide * distance);

    private void SpawnActors()
    {
        alexanderPrime = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.AlexanderPrime, NameId: BNpcNameId.AlexanderPrime, Level: Level,
            Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible,
            Placement: new Placement(Vector3.Zero, 0f), LayoutId: BNpcLayoutId.AlexanderPrime, ModelState: 0x15));
        bruteJustice = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.BruteJustice, NameId: BNpcNameId.BruteJustice, Level: Level,
            Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(new Vector3(-TeaP3InceptionState.RobotX, 0f, 0f), MathF.PI / 2f), LayoutId: BNpcLayoutId.BruteJustice));
        cruiseChaser = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.CruiseChaser, NameId: BNpcNameId.CruiseChaser, Level: Level,
            Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(new Vector3(TeaP3InceptionState.RobotX, 0f, 0f), -MathF.PI / 2f), LayoutId: BNpcLayoutId.CruiseChaser));
    }

    private void TakeTheEdges()
    {
        if (alexanderPrime is { } prime)
        {
            prime.SetTargetable(false);
            prime.SetPosition(new Placement(OnPrimeSide(TeaP3InceptionState.EdgeRadius), state.AlexanderNorth ? 0f : MathF.PI));
            prime.PlayActionTimeline(ActionTimelineId.WarpEnd);
        }
        bruteJustice?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        cruiseChaser?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        var catSide = -OnPrimeSide(TeaP3InceptionState.EdgeRadius);
        shanoa = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Shanoa, Level: Level, Targetable: false, EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.Visible, Placement: new Placement(catSide, 0f).Face(Vector3.Zero)));
    }

    private SimCharacter? Living(PartyRole role) => party.Get(role) is { } member && member.IsAlive() ? member : null;

    private void SpawnSpheres()
    {
        for (var i = 0; i < state.Tethered.Count; i++)
        {
            if (Living(state.Tethered[i]) is not { } member) continue;
            var at = Ground(state.SphereSpawn(i));
            if (world.SpawnEnemy(new EnemySpawnConfig(
                    BNpcBaseId: BNpcBaseId.Plasmasphere, Level: Level, Targetable: false, EnemyList: EnemyListMode.Never,
                    Visibility: SpawnVisibility.Visible, Placement: new Placement(at, 0f).Face(Vector3.Zero))) is not { } sphere) continue;
            spheres[sphere] = member;
            world.Events.Add(0.3f, () =>
            {
                if (sphere.IsActive) world.Tether(sphere, member, TetherId.Plasmasphere, SphereTetherGoes - 0.3f);
            });
            world.Events.Add(SphereSetsOff, () =>
            {
                if (spheres.ContainsKey(sphere)) sphere.SetTarget(member, follow: true, speed: SphereSpeed);
            });
            foreach (var (shrinkAt, scale) in SphereShrinks)
                world.Events.Add(shrinkAt, () =>
                {
                    if (spheres.ContainsKey(sphere)) sphere.ActorControl.Activate(scale);
                });
        }
    }

    private void DropCrystals()
    {
        foreach (var member in state.CrystalDroppers.Select(Living).OfType<SimCharacter>())
        {
            var at = member.Position;
            alexanderPrime?.CastFromHelper(TeaActions.JudgmentCrystalDrop, member, at: member.Placement());
            world.Events.Add(0.6f, () =>
            {
                if (world.SpawnEnemy(new EnemySpawnConfig(
                        BNpcBaseId: BNpcBaseId.JudgmentCrystal, Level: Level, Targetable: false, EnemyList: EnemyListMode.Never,
                        Visibility: SpawnVisibility.Visible, Placement: new Placement(at, 0f))) is { } crystal)
                    crystals.Add(crystal);
            });
        }
    }

    private void SpawnTrueHeart() =>
        trueHeart = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.TrueHeart, Level: Level, Targetable: false, EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.Visible, Placement: new Placement(-OnPrimeSide(HeartStartRadius), 0f).Face(Vector3.Zero)));

    // Straight for the centre, the way to Alexander Prime, across the crystals.
    private void HeartSetsOffForTheCentre() =>
        trueHeart?.MoveTo(-OnPrimeSide(HeartStopRadius), HeartSpeed);

    // The two crystals nearer the True Heart's start, then the other two.
    private void ShatterPair(bool nearer)
    {
        var start = -OnPrimeSide(HeartStartRadius);
        var ordered = crystals.OrderBy(c => Vector3.Distance(c.Position, start)).ToList();
        var pair = nearer ? ordered.Take(2).ToList() : ordered;
        foreach (var crystal in pair)
        {
            crystals.Remove(crystal);
            crystal.Cast(TeaActions.Tetrashatter, crystal.Position);
            world.Events.Add(1.0f, crystal.Despawn);
        }
    }

    private void FlarethrowersOnNearest() =>
        BaitNearest(bruteJustice, TeaActions.FlarethrowerP3, Flarethrowers);

    private void AlphaSwordsOnNearest() =>
        BaitNearest(cruiseChaser, TeaActions.AlphaSwordP3, AlphaSwords);

    // The robot picks its nearest players at the first hit, nearest first, one per hit.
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

    private void Convict()
    {
        var until = Resolve - Debuffs;
        foreach (var member in state.Holders(InceptionDebuff.SharedSentence).Select(Living).OfType<SimCharacter>())
            member.AddStatus(StatusId.SharedSentence, until);
        foreach (var member in state.Holders(InceptionDebuff.AggravatedAssault).Select(Living).OfType<SimCharacter>())
            member.AddStatus(StatusId.AggravatedAssault, until);
        var pair = state.Holders(InceptionDebuff.RestrainingOrder).Select(Living).OfType<SimCharacter>().ToList();
        foreach (var member in pair) member.AddStatus(StatusId.RestrainingOrder, until);
        if (pair.Count == 2) world.Tether(pair[0], pair[1], TetherId.RestrainingOrder, until);
    }

    private Vector3 HeartExit => Geometry.OnCompass(state.HeartHeading, HeartExitRadius);

    private void HeartFliesOff()
    {
        if (trueHeart is not { } heart) return;
        heart.MoveTo(HeartExit, HeartFlightSpeed);
        world.Events.Add(HeartGone - HeartFlies, heart.Despawn);
    }

    private void AlexanderPrimeAtHeart()
    {
        if (alexanderPrime is not { } prime) return;
        prime.SetPosition(new Placement(Geometry.OnCompass(state.HeartHeading, TeaP3InceptionState.EdgeRadius), 0f).Face(Vector3.Zero));
        prime.PlayActionTimeline(ActionTimelineId.WarpEnd);
    }

    private void Judge()
    {
        foreach (var shared in state.Holders(InceptionDebuff.SharedSentence).Select(Living).OfType<SimCharacter>())
            alexanderPrime?.CastFromHelper(TeaActions.PlaintOfSolidarity, shared, at: shared.Placement());
        foreach (var member in state.Holders(InceptionDebuff.AggravatedAssault).Select(Living).OfType<SimCharacter>())
            alexanderPrime?.CastFromHelper(TeaActions.PlaintOfSeverity, member);
        var pair = state.Holders(InceptionDebuff.RestrainingOrder).Select(Living).OfType<SimCharacter>().ToList();
        if (pair.Count != 2) return;
        var distance = Vector2.Distance(Flat(pair[0].Position), Flat(pair[1].Position));
        DiagnosticLog.Info($"[TeaP3Inception] Restraining Order: {distance:F1}y apart.");
        if (distance >= RestrainingOrderReach) return;
        foreach (var member in pair) alexanderPrime?.CastFromHelper(TeaActions.DivineRetributionTether, member);
    }

    // The hit goes out from where he stood; the server moves him onto the spot as it lands.
    private void SuperJumpOnFarthest()
    {
        if (bruteJustice is not { } boss || party.Find.Farest(boss.Position) is not { } bait) return;
        var landing = new Placement(bait.Position, boss.Rotation);
        boss.Cast(TeaActions.SuperJumpHit, bait);
        world.Events.Add(JumpLands, () => boss.SetPosition(landing));
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private static Vector3 Ground(Vector2 spot) => new(spot.X, 0f, spot.Y);
}
