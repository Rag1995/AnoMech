using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Dsr.P2SanctityOfTheWard1;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using Actions = AnoMech.Scenarios.Dsr.DsrActions;

namespace AnoMech.Scenarios.Dsr.P2SanctityOfTheWard2;

// DSR P2's second Sanctity of the Ward: Hiemal Storm on four with Heavens' Stake's circles and ring,
// Conviction's first eight towers, Holy Comet dropping seven comets apiece on the two Preys, then
// Faith Unmoving throwing everyone else from the middle into the eight late towers.
public sealed class DsrP2SanctityOfTheWard2Scenario : IScenario
{
    public string Name => "Sanctity of the Ward (second half)";
    public IPhase Phase => DsrZone.P2;
    public float BgmSecondsAtStart => 222.15f;

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrP2SanctityOfTheWard2JpAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly DsrP2SanctityOfTheWard2SettingsWindow settingsWindow = new();

    public const float EarlyTowersCast = 6.49f;
    public const float StormHits = 14.16f;
    public const float EarlyTowersResolve = 18.37f;
    // A comet lands where its Prey stood this long before it shows.
    public const float CometSnapshotLead = 0.5f;
    public static readonly float[] CometSpawns = [19.02f, 20.62f, 21.85f, 23.47f, 24.60f, 26.27f, 27.41f];
    public const float LateTowersCast = 20.77f;
    public const float FaithUnmovingCast = 24.50f;
    public const float LateTowersResolve = 31.70f;
    public const float LateTowerRadius = 18f;
    private const float CometFallsAfter = 0.75f;
    // A comet landing within this of another sets off Holy Impact. UNVERIFIED against retail, whose
    // comets were only ever seen 7y apart.
    public const float CometLinkRange = 4f;
    private const float StakeRadius = 12f;
    private const float VoidzonesSpentAt = 28.33f;
    private const float SpentVoidzoneFadeOut = 3.2f;
    // Stepping into fire gives Burns, into ice Frostbite: 60s damage over time each, not stacking.
    // UNVERIFIED: the reach, taken as 6y.
    private const float VoidzoneReach = 6f;
    private const float VoidzoneStatusSeconds = 60f;
    private const float PreySeconds = 23f;

    private SimWorld world = null!;
    private DsrP2SanctityOfTheWard2State state = null!;
    private SimEnemy? charibert, hermenost, haumeric, noudenet, grinnaux;
    private readonly List<SimEnemy> comets = new();
    private readonly List<(SimEventObject Zone, ushort StatusId)> voidzones = new();

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new DsrP2SanctityOfTheWard2State(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides);
        comets.Clear();
        voidzones.Clear();
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<DsrP2SanctityOfTheWard2State>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, SpawnActors);
        world.Events.Add(2.10f, () => Timeline([charibert, haumeric, hermenost, noudenet], ActionTimelineId.WarpEnd));
        world.Events.Add(2.20f, () => ListInEnemyList([charibert, haumeric, hermenost, noudenet], true));
        world.Events.Add(6.34f, MarkPrey);
        world.Events.Add(EarlyTowersCast, EarlyTowers);
        world.Events.Add(6.49f, () => hermenost?.Cast(ActionId.ConvictionEarlyTowers, animationLock: 2.1f));
        world.Events.Add(6.49f, () => noudenet?.Cast(ActionId.HolyComet, animationLock: 2.1f));
        world.Events.Add(6.49f, HeavensStake);
        world.Events.Add(6.56f, () => haumeric?.Cast(ActionId.HiemalStorm, animationLock: 2.1f));
        world.Events.Add(StormHits - 0.25f, HiemalStorm);
        world.Events.Add(14.60f, LeaveFireWhereStakesLanded);
        world.Events.Add(15.60f, () => Leave(charibert));
        world.Events.Add(15.60f, () => Timeline([grinnaux], ActionTimelineId.WarpEnd));
        world.Events.Add(15.66f, () => Leave(haumeric));
        world.Events.Add(15.70f, () => ListInEnemyList([grinnaux], true));
        foreach (var spawn in CometSpawns)
        {
            world.Events.Add(spawn - CometSnapshotLead, () =>
            {
                var spots = PreyPositions().ToList();
                world.Events.Add(CometSnapshotLead, () => DropComets(spots));
            });
        }
        world.Events.Add(20.52f, () => Leave(noudenet));
        world.Events.Add(LateTowersCast, LateTowers);
        world.Events.Add(LateTowersCast, () => hermenost?.Cast(ActionId.ConvictionLateTowers, animationLock: 2.1f));
        world.Events.Add(FaithUnmovingCast, () => grinnaux?.Cast(Actions.FaithUnmovingP2));
        world.Events.Add(VoidzonesSpentAt, SpendVoidzones);
        world.Events.Add(30.91f, () => Leave(grinnaux));
        world.Events.Add(35.00f, () => Leave(hermenost));
    }

    public void RunInstanceEvents(SimWorld instanceWorld) { }

    public void Tick(float delta, float elapsed) => AfflictWhoeverStandsInAVoidzone();

    public void OnActionResolved(ActionResolved resolved)
    {
        Towers.ResolveTower(world, resolved, ActionId.ConvictionEarlyTowersHit, Actions.EternalConviction, minSoakers: 1);
        Towers.ResolveTower(world, resolved, ActionId.ConvictionLateTowersHit, Actions.EternalConviction, minSoakers: 1);
    }

    public static Vector3 OuterTower(int spot) => DsrP2SanctityOfTheWard1Scenario.OnCompass(30f * spot, DsrP2SanctityOfTheWard2State.OuterTowerRadius);

    public static Vector3 InnerTower(int spot) => DsrP2SanctityOfTheWard1Scenario.OnCompass(45f + 90f * spot, DsrP2SanctityOfTheWard2State.InnerTowerRadius);

    // Every 45° from north.
    public static Vector3 LateTower(int spot) => DsrP2SanctityOfTheWard1Scenario.OnCompass(45f * spot, LateTowerRadius);

    private void SpawnActors()
    {
        charibert = SpawnHidden(BNpcBaseId.SerCharibert, BNpcNameId.SerCharibert, LayoutId.SerCharibert, Appearance.SerCharibert, new Placement(new Vector3(0f, 0f, -6f), 0f));
        hermenost = SpawnHidden(BNpcBaseId.SerHermenost, BNpcNameId.SerHermenost, LayoutId.SerHermenost, Appearance.SerHermenost, new Placement(new Vector3(0f, 0f, 6f), MathF.PI));
        haumeric = SpawnHidden(BNpcBaseId.SerHaumeric, BNpcNameId.SerHaumeric, LayoutId.SerHaumeric, Appearance.SerHaumeric, new Placement(new Vector3(-6f, 0f, 0f), MathF.PI / 2f));
        noudenet = SpawnHidden(BNpcBaseId.SerNoudenet, BNpcNameId.SerNoudenet, LayoutId.SerNoudenet, Appearance.SerNoudenet, new Placement(new Vector3(6f, 0f, 0f), -MathF.PI / 2f));
        grinnaux = SpawnHidden(BNpcBaseId.SerGrinnaux, BNpcNameId.SerGrinnaux, LayoutId.SerGrinnaux, Appearance.SerGrinnaux, new Placement(Vector3.Zero, 0f));
    }

    private SimEnemy? SpawnHidden(uint bnpcBaseId, uint nameId, uint layoutId, NpcAppearance appearance, Placement placement)
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: bnpcBaseId,
            NameId: nameId,
            Level: Level,
            EnemyList: EnemyListMode.Manual,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: placement,
            LayoutId: layoutId,
            Appearance: appearance));

    private static void Timeline(IEnumerable<SimEnemy?> actors, ushort timeline)
    {
        foreach (var actor in actors) actor?.PlayActionTimeline(timeline);
    }

    private static void ListInEnemyList(IEnumerable<SimEnemy?> actors, bool listed)
    {
        foreach (var actor in actors) actor?.SetVisibleInEnemyList(listed);
    }

    private static void Leave(SimEnemy? knight)
    {
        knight?.SetVisibleInEnemyList(false);
        knight?.PlayActionTimeline(TimelineId.KnightLeaves);
    }

    private IEnumerable<SimCharacter> Alive() => world.Party.ActiveMembers().Where(m => m.IsAlive());

    private void MarkPrey()
    {
        foreach (var member in state.Prey.Select(role => world.Party.Get(role)).OfType<SimCharacter>())
        {
            member.AttachLockonVfx(LockonId.Prey);
            member.AddStatus(StatusId.Prey, PreySeconds);
        }
    }

    private void EarlyTowers()
    {
        foreach (var spot in state.OuterTowers)
            hermenost?.CastFromHelper(Actions.ConvictionEarlyTowersHit, at: new Placement(OuterTower(spot), 0f));
        foreach (var spot in state.InnerTowers)
            hermenost?.CastFromHelper(Actions.ConvictionEarlyTowersHit, at: new Placement(InnerTower(spot), 0f));
    }

    private void LateTowers()
    {
        for (var spot = 0; spot < 8; spot++)
            hermenost?.CastFromHelper(Actions.ConvictionLateTowersHit, at: new Placement(LateTower(spot), 0f));
    }

    private void HeavensStake()
    {
        charibert?.Cast(ActionId.HeavensStake, animationLock: 2.1f);
        foreach (var point in Direction.Intercardinal)
            charibert?.CastFromHelper(Actions.HeavensStakeHit, at: point.Apply(new Placement(new Vector3(0f, 0f, -StakeRadius), 0f)));
        charibert?.CastFromHelper(Actions.HeavensStakeDonut, at: new Placement(Vector3.Zero, 0f));
    }

    private void HiemalStorm()
    {
        var spots = new List<Vector3>();
        foreach (var member in Alive().ToList())
        {
            if (member is not ISimPartyMember { Role: var role } || DsrP2SanctityOfTheWard2State.IsSupport(role) != state.StormsOnSupports) continue;
            haumeric?.CastFromHelper(Actions.HiemalStormHit, member);
            spots.Add(member.Position);
        }
        world.Events.Add(14.60f - (StormHits - 0.25f), () => LeaveIce(spots));
    }

    private void LeaveFireWhereStakesLanded()
    {
        foreach (var point in Direction.Intercardinal)
            SpawnVoidzone(EObjId.HeavensStakeFire, StatusId.Burns, point.Apply(new Vector3(0f, 0f, -StakeRadius)));
    }

    private void LeaveIce(IEnumerable<Vector3> spots)
    {
        foreach (var spot in spots) SpawnVoidzone(EObjId.HiemalStormIce, StatusId.Frostbite, spot);
    }

    private void SpawnVoidzone(uint eobjId, ushort statusId, Vector3 spot)
    {
        if (world.SpawnEventObject(new EventObjectSpawnConfig
            {
                EObjId = eobjId,
                Placement = new Placement(spot, 0f),
                EventId = DirectorEventId,
                TargetableStatus = 5,
                Arg2 = (0x50u + (uint)voidzones.Count) << 16 | 3,
            }) is { } voidzone)
            voidzones.Add((voidzone, statusId));
    }

    private void AfflictWhoeverStandsInAVoidzone()
    {
        foreach (var (zone, statusId) in voidzones)
            foreach (var member in Alive())
                if (!member.HasStatus(statusId) && Vector3.Distance(member.Position with { Y = 0f }, zone.Position with { Y = 0f }) <= VoidzoneReach)
                    member.AddStatus(statusId, VoidzoneStatusSeconds);
    }

    private void SpendVoidzones()
    {
        foreach (var (voidzone, _) in voidzones)
        {
            voidzone.DirectorEObjMod(7);
            world.Events.Add(SpentVoidzoneFadeOut, voidzone.Despawn);
        }
        voidzones.Clear();
    }

    private IEnumerable<Vector3> PreyPositions() =>
        state.Prey.Select(role => world.Party.Get(role)).Where(m => m is not null && m.IsAlive()).Select(m => m!.Position with { Y = 0f });

    private void DropComets(IEnumerable<Vector3> spots)
    {
        foreach (var spot in spots)
        {
            var tooClose = comets.FirstOrDefault(c => Vector3.Distance(c.Position with { Y = 0f }, spot) < CometLinkRange);
            if (world.SpawnEnemy(new EnemySpawnConfig(
                    BNpcBaseId: BNpcBaseId.HolyComet,
                    NameId: BNpcNameId.HolyComet,
                    Level: Level,
                    EnemyList: EnemyListMode.Never,
                    Placement: new Placement(spot, 0f),
                    LayoutId: LayoutId.HolyComet)) is not { } comet) continue;
            comets.Add(comet);
            world.Events.Add(CometFallsAfter, () => comet.Cast(Actions.HolyCometHit));
            if (tooClose is not null)
                world.Events.Add(CometFallsAfter + 0.1f, () => comet.Cast(Actions.HolyImpact));
        }
    }
}
