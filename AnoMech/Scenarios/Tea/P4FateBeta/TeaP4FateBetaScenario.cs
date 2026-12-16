using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Tea.P4FateAlpha;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea.P4FateBeta;

// Perfect Alexander's Fate Projection β through Radiant Sacrament. Time 0 is Fate Projection β's cast.
// Each player is tethered to a projection of their future self, and while Fate Calibration β casts the
// projections live it out: they stand where their debuff puts them, show light or dark and their
// tethers, march, break their tethers, take the Shared Sentence and three of the four Alexanders' J
// Jumps, then the fourth's stack or spread, and one jumper shows Radiant Sacrament. When the cast ends
// the party lives the same: the forced marches, the tethers and the Shared Sentence, the J Jumps on the
// farthest players, the stack or spread on the beacons and the donut around that jumper.
//
// Timeline after cactbot's and BossMod Reborn's TEA modules.
public sealed class TeaP4FateBetaScenario : IScenario
{
    private const float CalibrationStarts = 8.2f;
    private const float CalibrationEnds = 43.1f;
    public const float Ordained = 48.16f;
    // The march runs 5y/s from about 0.9s into the orders until they wear off, 5s after they land.
    public const float ForcedMarch = 49.05f;
    public const float ForcedMarchDistance = 20f;
    public const float ForcedMarchSeconds = 4.0f;
    public const float TethersResolve = 55.2f;
    public const float Jumps = 56.3f;
    public const float OpticalSight = 60.35f;
    public const float Reprobation = 62.4f;
    public const float Sacrament = 67.3f;

    public string Name => "Fate Calibration β";
    public IPhase Phase => TeaZone.P4;
    public IReadOnlyList<IScenarioAi> AiStrats => [new TeaP4FateBetaJpAi()];
    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    // UNVERIFIED: Fate Projection β comes about this far into P4's track, counted from cactbot's P4 sync.
    public float BgmSecondsAtStart => 127.3f;

    private const float TetherAfterSpawn = 0.3f;
    // The projections step twice: first into a row south of Perfect Alexander, then to the spot their
    // debuffs put them on; they march as the players will, all at about 6.2y/s.
    private const float ProjectionsAppear = 6.37f;
    private const float FirstStep = 9.3f;
    private const float TakeTheirSpots = 13.3f;
    private const float ProjectionSpeed = 6.2f;
    private const float ProjectionsMarchAt = 18.3f;
    private const float ProjectionMarchSeconds = 4.2f;
    // The four Alexanders past the edge show with the projections, step out before the calibration
    // ends and back in for the present; he takes his calibrating look for as long.
    private const float ClonesAppear = 6.14f;
    private const float ClonesStepOut = 39.4f;
    private const float ClonesStepBack = 43.25f;
    private const float PerfectAlexanderGoes = 46.2f;
    private const byte CalibratingModelState = 4;
    private const float JumpLands = 0.93f;
    // UNVERIFIED: how close a light child may march to the light beacon.
    private const float ContactReach = 1f;
    private const float EscapeReach = 5f;
    private const float HouseArrestReach = 5f;
    private const float RestrainingOrderReach = 30f;
    private const float ArenaInside = 19.5f;

    private readonly TeaP4FateBetaSettingsWindow settingsWindow = new();
    private SimWorld world = null!;
    private SimParty party = null!;
    private TeaP4FateBetaState state = null!;
    private SimEnemy? perfectAlexander;
    private readonly SimEnemy?[] clones = new SimEnemy?[4];
    private readonly Dictionary<FateBetaDebuff, SimEnemy> projections = new();
    // Each follower's march walks it to an invisible helper of its own.
    private readonly Dictionary<SimCharacter, SimEnemy> marchTo = new();
    // Light children that will walk into the light beacon.
    private readonly List<SimCharacter> doomed = [];
    // The children's projections are marched the same way, each to the helper on its march's end.
    private readonly List<(SimEnemy Projection, SimEnemy Helper)> projectionMarches = [];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        state = new TeaP4FateBetaState(world.Rng, party, settingsWindow.Overrides);
        Array.Clear(clones);
        projections.Clear();
        marchTo.Clear();
        doomed.Clear();
        projectionMarches.Clear();
        DiagnosticLog.Info($"[TeaP4FateBeta] Roll: {(state.Mirrored ? "light beacon west" : "light beacon east")}, {(state.Stack ? "stack" : "spread")}, "
                           + $"Radiant Sacrament from Alexander {state.SacramentClone}, debuffs {string.Join(" ", PerRole.All.Select(r => $"{r}={state.DebuffOf(r)}"))}.");

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TeaP4FateBetaState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnPerfectAlexander);
        world.Events.Add(0f, () => perfectAlexander?.Cast(ActionId.FateProjectionBeta));
        world.Events.Add(ProjectionsAppear, Project);
        world.Events.Add(ClonesAppear, () => perfectAlexander?.SetModelState(CalibratingModelState));
        world.Events.Add(CalibrationStarts, () => perfectAlexander?.Cast(ActionId.FateCalibrationBeta));
        // UNVERIFIED: the future's sky for as long as Fate Calibration β casts.
        world.Events.Add(CalibrationStarts, () => world.Map.SetWeather(Weather.FateProjection));
        world.Events.Add(FirstStep, ProjectionsStepOff);
        world.Events.Add(TakeTheirSpots, ProjectionsTakeTheirSpots);

        // The future, on the projections.
        world.Events.Add(ClonesAppear, () => SpawnClones(warp: true));
        world.Events.Add(18.15f, ShowFates);
        world.Events.Add(ProjectionsMarchAt, ProjectionsMarch);
        world.Events.Add(ProjectionsMarchAt + ProjectionMarchSeconds, EndProjectionMarches);
        world.Events.Add(20.4f, () => KillTethered(FateBetaDebuff.LightNearTether, FateBetaDebuff.DarkNearTether));
        world.Events.Add(21.3f, () => KillTethered(FateBetaDebuff.LightFarTether, FateBetaDebuff.DarkFarTether));
        world.Events.Add(22.39f, () => OnProjection(ActionId.FateSharedSentence, FateBetaDebuff.LightSharedSentence));
        world.Events.Add(23.29f, ProjectionJumps);
        world.Events.Add(28.86f, () => clones[state.StillClone]?.Cast(state.Stack ? ActionId.FateOpticalSightStack : ActionId.FateOpticalSightSpread));
        world.Events.Add(30.94f, () =>
        {
            var kill = state.Stack ? ActionId.FateKillBeaconStack : ActionId.FateKillBeaconSpread;
            OnProjection(kill, FateBetaDebuff.LightBeacon);
            OnProjection(kill, FateBetaDebuff.DarkBeacon);
        });
        world.Events.Add(34.33f, () => clones[state.SacramentClone]?.Cast(ActionId.FateRadiantSacrament));
        world.Events.Add(36.0f, DespawnProjections);
        world.Events.Add(ClonesStepOut, ClonesLeave);
        world.Events.Add(ClonesStepOut + 2.0f, DespawnClones);
        world.Events.Add(CalibrationEnds, () => world.Map.SetWeather(Weather.FairSkiesP4));

        // The present.
        world.Events.Add(ClonesStepBack, () => SpawnClones(warp: true));
        world.Events.Add(CalibrationEnds + 1.1f, () => perfectAlexander?.SetModelState(0));
        world.Events.Add(PerfectAlexanderGoes, PerfectAlexanderLeaves);
        world.Events.Add(Ordained, OrdainTheParty);
        world.Events.Add(ForcedMarch, MarchTheParty);
        world.Events.Add(ForcedMarch + ForcedMarchSeconds, EndMarch);
        world.Events.Add(TethersResolve, ResolveTethers);
        world.Events.Add(Jumps, JumpOnFarthest);
        world.Events.Add(OpticalSight, ShowOpticalSight);
        world.Events.Add(Reprobation, Reprobations);
        world.Events.Add(Sacrament, () => clones[state.SacramentClone]?.Cast(TeaActions.RadiantSacrament));
        world.Events.Add(Sacrament + 4.1f, ClonesLeave);
        world.Events.Add(Sacrament + 6.0f, DespawnClones);
        world.Events.Add(Sacrament + 5.1f, PerfectAlexanderReturns);
    }

    public void Tick(float delta, float elapsed) { }

    private void SpawnPerfectAlexander()
    {
        perfectAlexander = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.PerfectAlexander, NameId: BNpcNameId.PerfectAlexander, Level: Level,
            Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible,
            Placement: new Placement(Vector3.Zero, 0f)));
    }

    // The four Alexanders past the north edge, where Fate Calibration α has them, facing the centre.
    private void SpawnClones(bool warp)
    {
        for (var i = 0; i < clones.Length; i++)
        {
            var at = TeaP4FateAlphaScenario.ClonePosition(i);
            clones[i] = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.PerfectAlexander, NameId: BNpcNameId.PerfectAlexander, Level: Level,
                Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.Visible,
                Placement: new Placement(at, 0f).Face(Vector3.Zero)));
            if (warp) clones[i]?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        }
    }

    private void ClonesLeave()
    {
        foreach (var clone in clones) clone?.PlayActionTimeline(ActionTimelineId.WarpStart);
    }

    private void DespawnClones()
    {
        for (var i = 0; i < clones.Length; i++)
        {
            clones[i]?.Despawn();
            clones[i] = null;
        }
    }

    // Each projection is dressed as its player; this only where the player can't be read.
    private static readonly NpcAppearance ProjectionLook = new(Customize:
        [3, 1, 1, 50, 5, 1, 1, 0, 1, 1, 1, 1, 0, 1, 1, 1, 0, 1, 1, 1, 1, 0, 0, 0, 0, 0]);

    // A projection on each living player, tethered to them.
    private void Project()
    {
        foreach (var role in PerRole.All)
        {
            if (Living(role) is not { } member) continue;
            if (world.SpawnEnemy(new EnemySpawnConfig(
                    BNpcBaseId: BNpcBaseId.FateProjection, Level: Level,
                    Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.Visible,
                    Placement: member.Placement(), Appearance: member.CopyAppearance() ?? ProjectionLook)) is not { } projection) continue;
            projections[state.DebuffOf(role)] = projection;
            world.Events.Add(TetherAfterSpawn, () =>
            {
                if (projection.IsActive) world.Tether(member, projection, TetherId.FateProjection);
            });
        }
    }

    private void ProjectionsStepOff()
    {
        foreach (var (debuff, projection) in projections)
            projection.MoveTo(Ground(state.FirstStep(debuff)), ProjectionSpeed);
    }

    private void ProjectionsTakeTheirSpots()
    {
        foreach (var (debuff, projection) in projections)
            projection.MoveTo(Ground(state.ProjectionSpot(debuff)), ProjectionSpeed);
    }

    private void ShowFates()
    {
        foreach (var (debuff, projection) in projections)
        {
            projection.AddStatus(StatusId.FateCalibrationBeta, 20f, TeaP4FateBetaState.IsLight(debuff) ? StatusId.LightParam : StatusId.DarkParam);
            // UNVERIFIED: that the projections wear the forced-march debuffs.
            projection.AddStatus(debuff switch
            {
                FateBetaDebuff.LightBeacon => StatusId.ContactRegulationOrdained,
                FateBetaDebuff.DarkBeacon => StatusId.EscapeDetectionOrdained,
                _ when TeaP4FateBetaState.IsLight(debuff) => StatusId.ContactProhibitionOrdained,
                _ => StatusId.EscapeProhibitionOrdained,
            }, 2f);
        }
        TetherProjections(FateBetaDebuff.LightNearTether, FateBetaDebuff.DarkNearTether, TetherId.HouseArrest, 1.8f);
        TetherProjections(FateBetaDebuff.LightFarTether, FateBetaDebuff.DarkFarTether, TetherId.RestrainingOrder, 3.1f);
    }

    private void TetherProjections(FateBetaDebuff light, FateBetaDebuff dark, ushort tetherId, float seconds)
    {
        if (projections.TryGetValue(light, out var a) && projections.TryGetValue(dark, out var b))
            world.Tether(a, b, tetherId, seconds);
    }

    // The light children toward the light beacon, the dark ones away from the dark beacon, out of their
    // hands as the players' are: their orders lock them, so a walk order would not move them. The
    // beacons stay where they stand.
    private void ProjectionsMarch()
    {
        foreach (var (debuff, projection) in projections)
        {
            if (state.MarchEnd(debuff) is not { } end || !projection.IsActive) continue;
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Helper, Level: 1, Targetable: false,
                    EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.InvisibleHelper,
                    Placement: new Placement(Ground(end), 0f))) is not { } helper) continue;
            projection.ForceFollow(helper, ProjectionSpeed);
            projectionMarches.Add((projection, helper));
        }
    }

    private void EndProjectionMarches()
    {
        foreach (var (projection, helper) in projectionMarches)
        {
            if (projection.IsActive) projection.ForceFollow(null);
            helper.Despawn();
        }
        projectionMarches.Clear();
    }

    private void KillTethered(FateBetaDebuff light, FateBetaDebuff dark)
    {
        OnProjection(ActionId.FateKillLightTethered, light);
        OnProjection(ActionId.FateKillDarkTethered, dark);
    }

    // The outer two Alexanders onto the light beacon's and the untethered dark child's projections, an
    // inner one onto the dark beacon's.
    private void ProjectionJumps()
    {
        FateBetaDebuff[] onto = [FateBetaDebuff.LightBeacon, FateBetaDebuff.DarkBeacon, FateBetaDebuff.DarkUntethered];
        for (var k = 0; k < onto.Length; k++)
        {
            if (clones[state.Jumpers[k]] is not { } clone || !projections.TryGetValue(onto[k], out var projection)) continue;
            var landing = new Placement(projection.Position, clone.Rotation);
            clone.Cast(ActionId.FateJump, projection.Position);
            world.Events.Add(JumpLands, () => clone.SetPosition(landing));
        }
    }

    private void OnProjection(uint actionId, FateBetaDebuff debuff)
    {
        if (projections.TryGetValue(debuff, out var projection))
            perfectAlexander?.CastFromHelper(actionId, projection, at: projection.Placement());
    }

    private void DespawnProjections()
    {
        foreach (var projection in projections.Values) projection.Despawn();
        projections.Clear();
    }

    // He goes as Fate Calibration β ends, as after Fate Calibration α.
    private void PerfectAlexanderLeaves()
    {
        if (perfectAlexander is not { } boss) return;
        boss.KeepFacing(null);
        boss.SetTargetable(false);
        boss.PlayActionTimeline(ActionTimelineId.WarpStart);
    }

    private void PerfectAlexanderReturns()
    {
        if (perfectAlexander is not { } boss) return;
        boss.SetPosition(new Placement(Vector3.Zero, 0f));
        boss.SetTargetable(true);
        boss.PlayActionTimeline(ActionTimelineId.WarpEnd);
    }

    private SimCharacter? Living(PartyRole role) => party.Get(role) is { } member && member.IsAlive() ? member : null;

    private SimCharacter? Living(FateBetaDebuff debuff) => Living(state.Holder(debuff));

    private IEnumerable<SimCharacter> LivingChildren(bool light) =>
        PerRole.All.Where(r => TeaP4FateBetaState.IsLight(state.DebuffOf(r)) == light
                               && state.DebuffOf(r) is not (FateBetaDebuff.LightBeacon or FateBetaDebuff.DarkBeacon))
            .Select(Living).OfType<SimCharacter>();

    private void OrdainTheParty()
    {
        var marchIn = ForcedMarch - Ordained;
        Living(FateBetaDebuff.LightBeacon)?.AddStatus(StatusId.ContactRegulationOrdained, marchIn + ForcedMarchSeconds);
        Living(FateBetaDebuff.DarkBeacon)?.AddStatus(StatusId.EscapeDetectionOrdained, marchIn + ForcedMarchSeconds);
        foreach (var child in LivingChildren(light: true)) child.AddStatus(StatusId.ContactProhibitionOrdained, marchIn);
        foreach (var child in LivingChildren(light: false)) child.AddStatus(StatusId.EscapeProhibitionOrdained, marchIn);
        foreach (var child in LivingChildren(light: true).Concat(LivingChildren(light: false)))
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Helper, Level: 1, Targetable: false,
                    EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.InvisibleHelper,
                    Placement: new Placement(Vector3.Zero, 0f))) is { } helper)
                marchTo[child] = helper;
        var tethered = TethersResolve - Ordained;
        TetherPlayers(FateBetaDebuff.LightNearTether, FateBetaDebuff.DarkNearTether, TetherId.HouseArrest, StatusId.HouseArrest, tethered);
        TetherPlayers(FateBetaDebuff.LightFarTether, FateBetaDebuff.DarkFarTether, TetherId.RestrainingOrder, StatusId.RestrainingOrder, tethered);
    }

    private void TetherPlayers(FateBetaDebuff light, FateBetaDebuff dark, ushort tetherId, ushort statusId, float seconds)
    {
        if (Living(light) is not { } a || Living(dark) is not { } b) return;
        a.AddStatus(statusId, seconds);
        b.AddStatus(statusId, seconds);
        world.Tether(a, b, tetherId, seconds);
    }

    // The followers walk, out of the players' hands, toward the light beacon or away from the dark one.
    // A dark child too far from the dark beacon dies instead of marching; a light child that would
    // reach the light beacon dies as the march ends.
    private void MarchTheParty()
    {
        if (Living(FateBetaDebuff.LightBeacon) is { } light)
            foreach (var child in LivingChildren(light: true))
            {
                var distance = Vector2.Distance(Flat(child.Position), Flat(light.Position));
                if (distance < ForcedMarchDistance + ContactReach) doomed.Add(child);
                MarchToward(child, Flat(light.Position) - Flat(child.Position));
            }
        if (Living(FateBetaDebuff.DarkBeacon) is { } dark)
            foreach (var child in LivingChildren(light: false))
            {
                var distance = Vector2.Distance(Flat(child.Position), Flat(dark.Position));
                DiagnosticLog.Info($"[TeaP4FateBeta] Forced march: dark child {distance:F1}y from the dark beacon.");
                if (distance > EscapeReach) perfectAlexander?.CastFromHelper(TeaActions.DivineRetribution, child);
                else MarchToward(child, Flat(child.Position) - Flat(dark.Position));
            }
    }

    private void MarchToward(SimCharacter child, Vector2 way)
    {
        if (!marchTo.TryGetValue(child, out var helper) || way.LengthSquared() < 0.01f) return;
        var to = Flat(child.Position) + Vector2.Normalize(way) * ForcedMarchDistance;
        if (to.Length() > ArenaInside) to *= ArenaInside / to.Length();
        helper.SetPosition(new Placement(Ground(to), 0f));
        child.ForceFollow(helper, ForcedMarchDistance / ForcedMarchSeconds);
    }

    private void EndMarch()
    {
        foreach (var (child, helper) in marchTo)
        {
            child.ForceFollow(null);
            helper.Despawn();
        }
        marchTo.Clear();
        foreach (var child in doomed.Where(c => c.IsAlive()))
            perfectAlexander?.CastFromHelper(TeaActions.DivineRetribution, child);
        doomed.Clear();
    }

    private void ResolveTethers()
    {
        if (Living(FateBetaDebuff.LightSharedSentence) is { } shared)
            perfectAlexander?.CastFromHelper(TeaActions.PlaintOfSolidarity, shared, at: shared.Placement());
        BreakTether(FateBetaDebuff.LightNearTether, FateBetaDebuff.DarkNearTether, d => d > HouseArrestReach);
        BreakTether(FateBetaDebuff.LightFarTether, FateBetaDebuff.DarkFarTether, d => d < RestrainingOrderReach);
    }

    private void BreakTether(FateBetaDebuff light, FateBetaDebuff dark, Func<float, bool> failed)
    {
        if (Living(light) is not { } a || Living(dark) is not { } b) return;
        var distance = Vector2.Distance(Flat(a.Position), Flat(b.Position));
        DiagnosticLog.Info($"[TeaP4FateBeta] {light} and {dark}: {distance:F1}y apart.");
        if (!failed(distance)) return;
        perfectAlexander?.CastFromHelper(TeaActions.DivineRetributionTether, a);
        perfectAlexander?.CastFromHelper(TeaActions.DivineRetributionTether, b);
    }

    // Each jumper lands on its farthest player. The hit goes out from where it stood; the server moves
    // it onto the spot as it lands.
    private void JumpOnFarthest()
    {
        foreach (var index in state.Jumpers)
        {
            if (clones[index] is not { } clone || party.Find.Farest(clone.Position) is not { } bait) continue;
            var landing = new Placement(bait.Position, clone.Rotation);
            clone.Cast(TeaActions.JJump, bait);
            world.Events.Add(JumpLands, () => clone.SetPosition(landing));
        }
    }

    // No markers: the stack or spread was only ever shown on the projections.
    private void ShowOpticalSight() =>
        clones[state.StillClone]?.Cast(state.Stack ? ActionId.OpticalSightStack : ActionId.OpticalSightSpread);

    private void Reprobations()
    {
        if (state.Stack)
            foreach (var beacon in new[] { Living(FateBetaDebuff.LightBeacon), Living(FateBetaDebuff.DarkBeacon) }.OfType<SimCharacter>())
                perfectAlexander?.CastFromHelper(TeaActions.CollectiveReprobation, beacon, at: beacon.Placement());
        else
            foreach (var member in PerRole.All.Select(Living).OfType<SimCharacter>())
                perfectAlexander?.CastFromHelper(TeaActions.IndividualReprobation, member, at: member.Placement());
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private static Vector3 Ground(Vector2 spot) => new(spot.X, 0f, spot.Y);
}
