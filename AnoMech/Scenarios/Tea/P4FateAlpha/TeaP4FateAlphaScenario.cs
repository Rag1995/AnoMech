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

namespace AnoMech.Scenarios.Tea.P4FateAlpha;

// Perfect Alexander's Fate Projection α through Fate Calibration α's Sacraments. Time 0 is Fate
// Projection α's cast. Each player is tethered to a projection of their future self, and while Fate
// Calibration α casts the projections live it out: Ordained Motion or Stillness, a Defamation, a Shared
// Sentence, three Aggravated Assaults, a second Ordained Motion or Stillness and three of the four
// Alexanders' Sacraments. When the cast ends the party lives the same, in the same order.
//
// Timeline after cactbot's and BossMod Reborn's TEA modules. Ordained Motion and Stillness are judged
// for the seats a human holds; a bot's counts as done.
public sealed class TeaP4FateAlphaScenario : IScenario
{
    private const float CalibrationStarts = 8.0f;
    private const float CalibrationEnds = 30.0f;
    public const float FirstOrdained = 37.2f;
    // Obloquy, then the Shared Sentence, then Severity with the second Ordained.
    public const float Obloquy = 40.28f;
    public const float Solidarity = 40.85f;
    public const float SecondOrdained = 41.35f;
    public static readonly float[] Sacraments = [41.35f, 41.9f, 42.45f];

    public string Name => "Fate Calibration α";
    public IPhase Phase => TeaZone.P4;
    public IReadOnlyList<IScenarioAi> AiStrats => [new TeaP4FateAlphaJpAi()];
    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    // UNVERIFIED: Fate Projection α comes about this far into P4's track, counted from cactbot's P4 sync.
    public float BgmSecondsAtStart => 52.6f;

    private readonly TeaP4FateAlphaSettingsWindow settingsWindow = new();
    private SimWorld world = null!;
    private SimParty party = null!;
    private TeaP4FateAlphaState state = null!;
    private SimEnemy? perfectAlexander;
    private readonly SimEnemy?[] clones = new SimEnemy?[4];
    private readonly Dictionary<PartyRole, SimEnemy> projections = new();
    private Rng wanderRng = Rng.Detached;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        state = new TeaP4FateAlphaState(world.Rng, party, settingsWindow.Overrides);
        Array.Clear(clones);
        projections.Clear();
        wanderRng = world.Rng.Fork("projections");
        DiagnosticLog.Info($"[TeaP4FateAlpha] Roll: {(state.FirstMotion ? "motion" : "stillness")} then {(state.SecondMotion ? "motion" : "stillness")}, "
                           + $"safe Alexander {state.SafeClone}, punishments {string.Join(" ", PerRole.All.Select(r => $"{r}={state.DebuffOf(r)}"))}.");

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TeaP4FateAlphaState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnPerfectAlexander);
        world.Events.Add(0f, () => perfectAlexander?.Cast(ActionId.FateProjectionAlpha));
        world.Events.Add(6.2f, Project);
        // The projections' own steps (Lodestone write-ups by Lucina Eufonie and Untoko Dokkoisho): from
        // their players' spots onto the ring about Perfect Alexander, standing for Stillness and walking
        // through Motion; again onto the ring's eight even spots before the punishments; and, through a
        // second Stillness, the four left alive walk in toward him and die of it.
        world.Events.Add(FirstStep, SplitEastAndWest);
        world.Events.Add(state.FirstMotion ? FirstOrdainedOnProjections - 0.8f : FirstOrdainedOnProjections + 0.7f, OntoRingEvenly);
        if (!state.SecondMotion)
            world.Events.Add(SecondOrdainedOnProjections - 0.5f, WalkIn);
        world.Events.Add(CalibrationStarts, () => perfectAlexander?.Cast(ActionId.FateCalibrationAlpha));
        // UNVERIFIED: the future's sky for as long as Fate Calibration α casts.
        world.Events.Add(CalibrationStarts, () => world.Map.SetWeather(Weather.FateProjection));
        world.Events.Add(CalibrationEnds, () => world.Map.SetWeather(Weather.FairSkiesP4));

        // The future, on the projections.
        world.Events.Add(ClonesAppear, SpawnClones);
        world.Events.Add(ClonesAppear, () => perfectAlexander?.SetModelState(CalibratingModelState));
        world.Events.Add(13.2f, () => SafeClone?.Cast(ActionId.FateOrdained1));
        world.Events.Add(FirstOrdainedOnProjections, () => OnProjections(state.FirstMotion ? ActionId.FateMotion1 : ActionId.FateStillness1, PerRole.All));
        world.Events.Add(20.25f, () =>
        {
            foreach (var role in state.Holders(FateAlphaDebuff.Defamation))
                if (projections.TryGetValue(role, out var projection))
                    perfectAlexander?.CastFromHelper(ActionId.FateDefamation, at: projection.Placement());
        });
        world.Events.Add(20.85f, () => OnProjections(ActionId.FateSharedSentence, state.Holders(FateAlphaDebuff.SharedSentence)));
        world.Events.Add(21.33f, () =>
        {
            SafeClone?.Cast(ActionId.FateOrdained2);
            OnProjections(ActionId.FateAggravatedAssault, state.Holders(FateAlphaDebuff.AggravatedAssault));
        });
        world.Events.Add(SecondOrdainedOnProjections, () => OnProjections(state.SecondMotion ? ActionId.FateMotion2 : ActionId.FateStillness2,
            [.. state.Holders(FateAlphaDebuff.None), .. state.Holders(FateAlphaDebuff.Defamation)]));
        for (var k = 0; k < 3; k++)
        {
            var clone = state.SacramentOrder[k];
            world.Events.Add(23.37f + Sacraments[k] - Sacraments[0], () => clones[clone]?.Cast(ActionId.FateSacrament));
        }
        world.Events.Add(ProjectionsGone, DespawnProjections);
        world.Events.Add(ClonesStepOut, ClonesLeave);
        world.Events.Add(ClonesStepBack, () =>
        {
            foreach (var clone in clones) clone?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        });
        world.Events.Add(CalibrationEnds + 1.2f, () => perfectAlexander?.SetModelState(0));

        // The present.
        // He warps out about 3s after the calibration ends; the four Alexanders past the edge warp out
        // together 4s after the last Sacrament, and he warps back in a second after.
        world.Events.Add(PerfectAlexanderGoes, PerfectAlexanderLeaves);
        world.Events.Add(FirstOrdained, () => Ordained(state.FirstMotion));
        world.Events.Add(Obloquy, Defame);
        world.Events.Add(Solidarity, SharedSentence);
        world.Events.Add(SecondOrdained, Assault);
        world.Events.Add(SecondOrdained, () => Ordained(state.SecondMotion));
        for (var k = 0; k < 3; k++)
        {
            var clone = state.SacramentOrder[k];
            world.Events.Add(Sacraments[k], () => clones[clone]?.Cast(TeaActions.SacramentAlpha));
        }
        world.Events.Add(ClonesGo, ClonesLeave);
        world.Events.Add(ClonesGo + 2f, DespawnClones);
        world.Events.Add(PerfectAlexanderBack, PerfectAlexanderReturns);
    }

    public void Tick(float delta, float elapsed) { }

    private const float ProjectionsGone = 24.8f;
    private const float PerfectAlexanderGoes = 33.3f;
    private static readonly float ClonesGo = Sacraments[^1] + 4.0f;
    private static readonly float PerfectAlexanderBack = Sacraments[^1] + 5.0f;
    // The four Alexanders past the edge show with the projections, step out as the calibration
    // ends and back in for the present; he takes his calibrating look for as long.
    private const float ClonesAppear = 6.1f;
    private const float ClonesStepOut = 28.45f;
    private const float ClonesStepBack = 30.24f;
    private const byte CalibratingModelState = 4;
    private const float TetherAfterSpawn = 0.3f;
    private const float FirstOrdainedOnProjections = 14.33f;
    private const float SecondOrdainedOnProjections = 23.1f;
    // The projections first split to either side of him, then take the ring's even spots.
    private const float FirstStep = 9.3f;
    private const float SplitX = 8f;
    private static readonly float[] SplitZ = [-3f, -1f, 1f, 3f];
    private const float RingRadius = 10f;
    private const float StepSpeed = 6.2f;
    private const float WalkInRadius = 4f;
    private const float WalkInSpeed = 6f;

    public static Vector3 ClonePosition(int index) => Geometry.OnCompass(TeaP4FateAlphaState.CloneHeadings[index], TeaP4FateAlphaState.CloneRadius);

    private SimEnemy? SafeClone => clones[state.SafeClone];

    private void SpawnPerfectAlexander()
    {
        perfectAlexander = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.PerfectAlexander, NameId: BNpcNameId.PerfectAlexander, Level: Level,
            Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible,
            Placement: new Placement(Vector3.Zero, 0f)));
    }

    // The four Alexanders past the north edge, facing the centre, warping in.
    private void SpawnClones()
    {
        for (var i = 0; i < clones.Length; i++)
        {
            var at = ClonePosition(i);
            clones[i] = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.PerfectAlexander, NameId: BNpcNameId.PerfectAlexander, Level: Level,
                Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.Visible,
                Placement: new Placement(at, 0f).Face(Vector3.Zero)));
            clones[i]?.PlayActionTimeline(ActionTimelineId.WarpEnd);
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
            if (party.Get(role) is not { } member || !member.IsAlive()) continue;
            if (world.SpawnEnemy(new EnemySpawnConfig(
                    BNpcBaseId: BNpcBaseId.FateProjection, Level: Level,
                    Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.Visible,
                    Placement: member.Placement(), Appearance: member.CopyAppearance() ?? ProjectionLook)) is not { } projection) continue;
            projections[role] = projection;
            // The arrows, once the client has the projection to point them at.
            world.Events.Add(TetherAfterSpawn, () =>
            {
                if (projection.IsActive) world.Tether(member, projection, TetherId.FateProjection);
            });
        }
    }

    // Each onto a spot of the ring of its own, the eight spread about it from a random turn, so a
    // projection may stop near where it stood or cross under him to the far side.
    // Four to each side of him, at random. UNVERIFIED who goes which way.
    private void SplitEastAndWest()
    {
        var spots = Shuffled(Enumerable.Range(0, 8).Select(k => (float)k));
        var i = 0;
        foreach (var role in PerRole.All)
            if (projections.TryGetValue(role, out var projection))
            {
                var k = (int)spots[i++ % spots.Count];
                var x = k < 4 ? SplitX : -SplitX;
                projection.MoveTo(new Vector3(x, 0f, SplitZ[k % 4]), StepSpeed);
            }
    }

    // The eight even spots between the waymarks' lines, one each at random.
    private void OntoRingEvenly() =>
        StepTo(Shuffled(Enumerable.Range(0, 8).Select(i => 22.5f + 45f * i)), RingRadius, StepSpeed);

    private void WalkIn()
    {
        foreach (var role in state.Holders(FateAlphaDebuff.None).Concat(state.Holders(FateAlphaDebuff.Defamation)))
            if (projections.TryGetValue(role, out var projection))
            {
                var at = projection.Placement().Position;
                var flat = new Vector2(at.X, at.Z);
                if (flat.Length() <= WalkInRadius) continue;
                flat *= WalkInRadius / flat.Length();
                projection.MoveTo(new Vector3(flat.X, at.Y, flat.Y), WalkInSpeed);
            }
    }

    private void StepTo(IReadOnlyList<float> headings, float radius, float speed)
    {
        var i = 0;
        foreach (var role in PerRole.All)
            if (projections.TryGetValue(role, out var projection))
                projection.MoveTo(Geometry.OnCompass(headings[i++ % headings.Count], radius), speed);
    }

    private List<float> Shuffled(IEnumerable<float> items)
    {
        var list = items.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = (int)(wanderRng.NextSingle() * (i + 1));
            if (j > i) j = i;
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }

    // He goes as Fate Calibration α ends, the way Alexander Prime leaves in P3.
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

    private void DespawnProjections()
    {
        foreach (var projection in projections.Values) projection.Despawn();
        projections.Clear();
    }

    private void OnProjections(uint actionId, IEnumerable<PartyRole> roles)
    {
        foreach (var role in roles)
            if (projections.TryGetValue(role, out var projection))
                perfectAlexander?.CastFromHelper(actionId, projection, at: projection.Placement());
    }

    private SimCharacter? Living(PartyRole role) => party.Get(role) is { } member && member.IsAlive() ? member : null;

    // A human seat dies for moving through Stillness or standing through Motion.
    private void Ordained(bool motion)
    {
        perfectAlexander?.Cast(motion ? ActionId.ResolveOrdainedMotion : ActionId.ResolveOrdainedStillness);
        foreach (var role in PerRole.All)
        {
            if (Living(role) is not { } member) continue;
            var failed = member is SimPlayer player && !party.IsBotDriven(member) && player.IsMoving != motion;
            DiagnosticLog.Info($"[TeaP4FateAlpha] {(motion ? "Motion" : "Stillness")}: {role} failed={failed}.");
            if (failed)
                perfectAlexander?.CastFromHelper(motion ? TeaActions.OrdainedMotionFail : TeaActions.OrdainedStillnessFail, member);
            else
                perfectAlexander?.CastFromHelper(motion ? ActionId.OrdainedMotionSuccess : ActionId.OrdainedStillnessSuccess, member);
        }
    }

    private void Defame()
    {
        foreach (var member in state.Holders(FateAlphaDebuff.Defamation).Select(Living).OfType<SimCharacter>())
            perfectAlexander?.CastFromHelper(TeaActions.PlaintOfObloquy, member, at: member.Placement());
    }

    private void Assault()
    {
        foreach (var member in state.Holders(FateAlphaDebuff.AggravatedAssault).Select(Living).OfType<SimCharacter>())
            perfectAlexander?.CastFromHelper(TeaActions.PlaintOfSeverity, member);
    }

    private void SharedSentence()
    {
        foreach (var member in state.Holders(FateAlphaDebuff.SharedSentence).Select(Living).OfType<SimCharacter>())
            perfectAlexander?.CastFromHelper(TeaActions.PlaintOfSolidarity, member, at: member.Placement());
    }
}
