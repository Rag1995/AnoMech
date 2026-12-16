using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea.P4FinalWord;

// Perfect Alexander's opener: The Final Word through the second Optical Sight. Time 0 is The Final
// Word's cast. It splits the party into a light beacon with three followers and a dark beacon with
// three; Ordained Motion or Stillness resolves, the followers are forced to march (toward the light
// beacon, away from the dark one), the other of Motion and Stillness resolves, then one Optical Sight
// stacks on two players and the other spreads everyone, in either order.
//
// Timeline after cactbot's and BossMod Reborn's TEA modules. Ordained Motion and Stillness are judged
// for the seats a human holds; a bot's counts as done.
public sealed class TeaP4FinalWordScenario : IScenario
{
    private const float Debuffs = 4.75f;
    public const float FirstOrdained = 11.1f;
    private const float Ordained = 14.7f;
    // The march runs 5y/s from about 0.9s into the orders until they wear off, 5s after they land.
    public const float ForcedMarch = 15.6f;
    public const float ForcedMarchDistance = 20f;
    public const float ForcedMarchSeconds = 4.0f;
    public const float SecondOrdained = 22.2f;
    public static readonly float[] OpticalSights = [29.4f, 35.55f];
    public static readonly float[] Reprobations = [34.5f, 40.6f];

    public string Name => "The Final Word";
    public IPhase Phase => TeaZone.P4;
    public IReadOnlyList<IScenarioAi> AiStrats => [new TeaP4FinalWordJpAi()];
    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    // UNVERIFIED: The Final Word comes about this far into P4's track, counted from cactbot's P4 sync.
    public float BgmSecondsAtStart => 5.1f;

    private const float OrdainedCast = 4.0f;
    // UNVERIFIED: how close a light follower may march to the light beacon.
    private const float ContactReach = 1f;
    private const float EscapeReach = 5f;
    private const float ArenaInside = 19.5f;
    private const float StackIconLead = 0.1f;

    private readonly TeaP4FinalWordSettingsWindow settingsWindow = new();
    private SimWorld world = null!;
    private SimParty party = null!;
    private TeaP4FinalWordState state = null!;
    private SimEnemy? perfectAlexander;
    // Each follower's march walks it to an invisible helper of its own.
    private readonly Dictionary<SimCharacter, SimEnemy> marchTo = new();
    // Light followers that will walk into the light beacon.
    private readonly List<SimCharacter> doomed = [];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        state = new TeaP4FinalWordState(world.Rng, party, settingsWindow.Overrides);
        marchTo.Clear();
        doomed.Clear();
        DiagnosticLog.Info($"[TeaP4FinalWord] Roll: {(state.FirstMotion ? "motion" : "stillness")} first, {(state.StackFirst ? "stack" : "spread")} first, "
                           + $"stacks on {string.Join(" ", state.StackTargets)}, debuffs {string.Join(" ", PerRole.All.Select(r => $"{r}={state.DebuffOf(r)}"))}.");

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TeaP4FinalWordState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnPerfectAlexander);
        world.Events.Add(0f, () => perfectAlexander?.Cast(ActionId.FinalWord));
        world.Events.Add(Debuffs, Judge);
        world.Events.Add(FirstOrdained - OrdainedCast, () => OrdainedCastStarts(state.FirstMotion));
        world.Events.Add(FirstOrdained, () => OrdainedResolves(state.FirstMotion));
        world.Events.Add(Ordained, Ordain);
        world.Events.Add(ForcedMarch, March);
        world.Events.Add(SecondOrdained - OrdainedCast, () => OrdainedCastStarts(!state.FirstMotion));
        world.Events.Add(ForcedMarch + ForcedMarchSeconds, EndMarch);
        world.Events.Add(SecondOrdained, () => OrdainedResolves(!state.FirstMotion));
        for (var k = 0; k < OpticalSights.Length; k++)
        {
            var stack = (k == 0) == state.StackFirst;
            world.Events.Add(OpticalSights[k] - StackIconLead, () => Mark(stack));
            world.Events.Add(OpticalSights[k], () => perfectAlexander?.Cast(stack ? ActionId.OpticalSightStackCast : ActionId.OpticalSightSpreadCast));
            world.Events.Add(Reprobations[k], () => Reprobate(stack));
        }
    }

    public void Tick(float delta, float elapsed) { }

    private void SpawnPerfectAlexander()
    {
        perfectAlexander = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.PerfectAlexander, NameId: BNpcNameId.PerfectAlexander, Level: Level,
            Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible,
            Placement: new Placement(Vector3.Zero, 0f)));
    }

    private SimCharacter? Living(PartyRole role) => party.Get(role) is { } member && member.IsAlive() ? member : null;

    private IEnumerable<SimCharacter> Living(FinalWordDebuff debuff) => state.Holders(debuff).Select(Living).OfType<SimCharacter>();

    private void Judge()
    {
        var until = Ordained - Debuffs;
        foreach (var member in Living(FinalWordDebuff.LightBeacon)) member.AddStatus(StatusId.FinalWordContactRegulation, until);
        foreach (var member in Living(FinalWordDebuff.LightFollower)) member.AddStatus(StatusId.FinalWordContactProhibition, until);
        foreach (var member in Living(FinalWordDebuff.DarkBeacon)) member.AddStatus(StatusId.FinalWordEscapeDetection, until);
        foreach (var member in Living(FinalWordDebuff.DarkFollower)) member.AddStatus(StatusId.FinalWordEscapeProhibition, until);
    }

    private void Ordain()
    {
        var marchIn = ForcedMarch - Ordained;
        foreach (var member in Living(FinalWordDebuff.LightBeacon)) member.AddStatus(StatusId.ContactRegulationOrdained, marchIn + ForcedMarchSeconds);
        foreach (var member in Living(FinalWordDebuff.LightFollower)) member.AddStatus(StatusId.ContactProhibitionOrdained, marchIn);
        foreach (var member in Living(FinalWordDebuff.DarkBeacon)) member.AddStatus(StatusId.EscapeDetectionOrdained, marchIn + ForcedMarchSeconds);
        foreach (var member in Living(FinalWordDebuff.DarkFollower)) member.AddStatus(StatusId.EscapeProhibitionOrdained, marchIn);
        foreach (var follower in Living(FinalWordDebuff.LightFollower).Concat(Living(FinalWordDebuff.DarkFollower)))
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.Helper, Level: 1, Targetable: false,
                    EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.InvisibleHelper,
                    Placement: new Placement(Vector3.Zero, 0f))) is { } helper)
                marchTo[follower] = helper;
    }

    // The followers walk, out of the players' hands, toward the light beacon or away from the dark one.
    // A dark follower too far from the dark beacon dies instead of marching; a light follower that would
    // reach the light beacon dies as the march ends.
    private void March()
    {
        if (Living(FinalWordDebuff.LightBeacon).FirstOrDefault() is { } light)
            foreach (var follower in Living(FinalWordDebuff.LightFollower))
            {
                if (Vector2.Distance(Flat(follower.Position), Flat(light.Position)) < ForcedMarchDistance + ContactReach) doomed.Add(follower);
                MarchToward(follower, Flat(light.Position) - Flat(follower.Position));
            }
        if (Living(FinalWordDebuff.DarkBeacon).FirstOrDefault() is { } dark)
            foreach (var follower in Living(FinalWordDebuff.DarkFollower))
            {
                var distance = Vector2.Distance(Flat(follower.Position), Flat(dark.Position));
                DiagnosticLog.Info($"[TeaP4FinalWord] Forced march: dark follower {distance:F1}y from the dark beacon.");
                if (distance > EscapeReach) perfectAlexander?.CastFromHelper(TeaActions.DivineRetribution, follower);
                else MarchToward(follower, Flat(follower.Position) - Flat(dark.Position));
            }
    }

    private void MarchToward(SimCharacter follower, Vector2 way)
    {
        if (!marchTo.TryGetValue(follower, out var helper) || way.LengthSquared() < 0.01f) return;
        var to = Flat(follower.Position) + Vector2.Normalize(way) * ForcedMarchDistance;
        if (to.Length() > ArenaInside) to *= ArenaInside / to.Length();
        helper.SetPosition(new Placement(new Vector3(to.X, 0f, to.Y), 0f));
        follower.ForceFollow(helper, ForcedMarchDistance / ForcedMarchSeconds);
    }

    private void EndMarch()
    {
        foreach (var (follower, helper) in marchTo)
        {
            follower.ForceFollow(null);
            helper.Despawn();
        }
        marchTo.Clear();
        foreach (var follower in doomed.Where(f => f.IsAlive()))
            perfectAlexander?.CastFromHelper(TeaActions.DivineRetribution, follower);
        doomed.Clear();
    }

    private void OrdainedCastStarts(bool motion) =>
        perfectAlexander?.Cast(motion ? ActionId.OrdainedMotion : ActionId.OrdainedStillness);

    // A human seat dies for moving through Stillness or standing through Motion.
    private void OrdainedResolves(bool motion)
    {
        foreach (var role in PerRole.All)
        {
            if (Living(role) is not { } member) continue;
            var failed = member is SimPlayer player && !party.IsBotDriven(member) && player.IsMoving != motion;
            DiagnosticLog.Info($"[TeaP4FinalWord] {(motion ? "Motion" : "Stillness")}: {role} failed={failed}.");
            if (failed)
                perfectAlexander?.CastFromHelper(motion ? TeaActions.OrdainedMotionFail : TeaActions.OrdainedStillnessFail, member);
            else
                perfectAlexander?.CastFromHelper(motion ? ActionId.OrdainedMotionSuccess : ActionId.OrdainedStillnessSuccess, member);
        }
    }

    private void Mark(bool stack)
    {
        if (stack)
            foreach (var target in state.StackTargets.Select(Living).OfType<SimCharacter>())
                target.AttachLockonVfx(LockonId.OpticalSightStack);
        else
            foreach (var member in PerRole.All.Select(Living).OfType<SimCharacter>())
                member.AttachLockonVfx(LockonId.OpticalSightSpread);
    }

    private void Reprobate(bool stack)
    {
        if (stack)
            foreach (var target in state.StackTargets.Select(Living).OfType<SimCharacter>())
                perfectAlexander?.CastFromHelper(TeaActions.CollectiveReprobation, target, at: target.Placement());
        else
            foreach (var member in PerRole.All.Select(Living).OfType<SimCharacter>())
                perfectAlexander?.CastFromHelper(TeaActions.IndividualReprobation, member, at: member.Placement());
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);
}
