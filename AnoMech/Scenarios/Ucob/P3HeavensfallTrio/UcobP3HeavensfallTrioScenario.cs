using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Ucob.UcobConstants;
using Actions = AnoMech.Scenarios.Ucob.UcobActions;

namespace AnoMech.Scenarios.Ucob.P3HeavensfallTrio;

// UCOB P3's fourth trio: Nael, Twintania and Bahamut land in a row at the edge; Megaflare Dive and
// Twisting Dive cross the arena at their markers, twisters drop under four, eight Megaflare towers
// appear and Megaflare puddles fall under four more, Heavensfall throws everyone 11y out from the
// middle into the towers, then Thermionic Burst sweeps the arena in pairs of slices while Hypernova
// falls three times, and Twintania's Fireball is shared by all.
public sealed class UcobP3HeavensfallTrioScenario : IScenario
{
    public string Name => "Heavensfall Trio";
    public IPhase Phase => UcobZone.P3;
    public float BgmSecondsAtStart => 175.18f;

    public IReadOnlyList<IScenarioAi> AiStrats => [new UcobP3HeavensfallTrioJpAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly UcobP3HeavensfallTrioSettingsWindow settingsWindow = new();

    public const float BossRadius = 24f;
    public const float TowerRadius = 22f;
    public const float DiveCast = 10.34f;
    public const float DivesHit = 14.32f;
    public const float TwisterSnapshot = 15.0f;
    public const float TowersCast = 16.35f;
    public const float PuddlesCast = 17.30f;
    public const float PuddlesHit = 20.34f;
    public const float HeavensfallHits = 21.90f;
    public const float TowersResolve = 24.30f;
    // Each pair turns 22.5° further from Nael's line.
    public static readonly float[] ThermionicCasts = [25.96f, 27.97f, 28.47f, 28.98f, 29.53f, 30.07f, 30.58f, 31.17f];
    public static readonly float[] HypernovaFalls = [27.49f, 29.10f, 30.73f];
    public const float FireballMarker = 31.61f;
    public const float FireballHits = 36.77f;
    private const float HypernovaPuddleAfter = 1.4f;
    private const float TwistersFade = 21.43f;
    // The pillar rises in the middle as Heavensfall lands and stays until the last slices; its
    // beats step through its rise, hold and fall.
    public const float PillarRises = 21.87f;
    public const float PillarGone = 32.99f;
    private static readonly (float At, uint State, uint Mask)[] PillarBeats =
    [
        (21.87f, 0x4, 0x8), (22.39f, 0x10, 0x20), (25.89f, 0x40, 0x80), (27.66f, 0x100, 0x200),
        (29.43f, 0x400, 0x800), (31.25f, 0x1000, 0x2000), (32.99f, 0x4000, 0x8000),
    ];
    private const float PillarReach = 5.5f;

    private SimWorld world = null!;
    private UcobP3HeavensfallTrioState state = null!;
    private SimEnemy? bahamut, twintania, nael;
    private Twisters twisters = null!;
    private int puddles;
    private Core.Game.Geometry.IObstacle? pillar;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new UcobP3HeavensfallTrioState(world.Rng, settingsWindow.Overrides);
        twisters = new Twisters(world, EObjId.Twister, DirectorEventId, showsAfterSnapshot: 0.6f, reach: 1f, avoidRadius: 2f);
        puddles = 0;
        pillar = null;
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UcobP3HeavensfallTrioState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, SpawnActors);
        world.Events.Add(2.00f, () => bahamut?.Cast(ActionId.HeavensfallTrio, animationLock: 3.1f));
        world.Events.Add(2.00f, () => nael?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(2.00f, () => twintania?.PlayActionTimeline(ActionTimelineId.WarpEnd2));
        world.Events.Add(8.02f, () => bahamut?.SetTargetable(false));
        world.Events.Add(8.02f, () => bahamut?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(8.02f, () => nael?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(8.02f, () => twintania?.PlayActionTimeline(ActionTimelineId.WarpStart2));
        world.Events.Add(9.10f, LandInARow);
        world.Events.Add(9.17f, () => bahamut?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(9.17f, () => nael?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(9.17f, () => twintania?.PlayActionTimeline(ActionTimelineId.WarpEnd2));
        world.Events.Add(10.26f, MarkDives);
        world.Events.Add(DiveCast, () => Dive(bahamut, state.MegaflareDiveTarget, Actions.MegaflareDive));
        world.Events.Add(DiveCast, () => Dive(twintania, state.TwistingDiveTarget, Actions.TwistingDive));
        world.Events.Add(TwisterSnapshot, () => twisters.LeaveUnder(state.Twisters.Select(r => world.Party.Get(r)).OfType<SimCharacter>()));
        world.Events.Add(TowersCast, Towers);
        world.Events.Add(16.82f, () => nael?.Cast(ActionId.HeavensfallVisual, animationLock: 2.1f));
        world.Events.Add(PuddlesCast, MegaflarePuddles);
        world.Events.Add(TwistersFade, twisters.Fade);
        world.Events.Add(TwistersFade + 1f, twisters.Despawn);
        world.Events.Add(HeavensfallHits, () => nael?.CastFromHelper(Actions.Heavensfall, at: new Placement(Vector3.Zero, 0f)));
        foreach (var (at, beatState, mask) in PillarBeats)
            world.Events.Add(at, () => UcobZone.Instance.HeavensfallPillar?.PlayBeat(beatState, mask));
        world.Events.Add(22.39f, () => UcobZone.Instance.HeavensfallFloor?.EObjSetState(2, 0x8005023C));
        world.Events.Add(PillarGone, () => UcobZone.Instance.HeavensfallFloor?.EObjSetState(1, 0x8005023C));
        world.Events.Add(PillarRises, () => pillar = world.Obstacles.Add(new Core.Game.Geometry.CircleObstacle(Vector2.Zero, PillarReach)));
        world.Events.Add(PillarGone, () => { if (pillar is not null) world.Obstacles.Remove(pillar); pillar = null; });
        for (var k = 0; k < ThermionicCasts.Length; k++)
        {
            var pair = k;
            world.Events.Add(ThermionicCasts[k], () => ThermionicBurst(pair));
        }
        for (var k = 0; k < HypernovaFalls.Length; k++)
        {
            var which = k;
            world.Events.Add(HypernovaFalls[k], () => Hypernova(which));
        }
        world.Events.Add(FireballMarker, () => world.Party.Get(state.FireballTarget)?.AttachLockonVfx(LockonId.Fireball));
        world.Events.Add(32.29f, () => nael?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(34.19f, () => twintania?.PlayActionTimeline(ActionTimelineId.WarpEnd2));
        world.Events.Add(34.44f, () => bahamut?.TeleportTo(new Placement(Vector3.Zero, 0f)));
        world.Events.Add(34.52f, () => bahamut?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(FireballHits, Fireball);
    }

    public void RunInstanceEvents(SimWorld instanceWorld) { }

    public void OnActionResolved(ActionResolved resolved) =>
        Core.Game.Towers.ResolveTower(world, resolved, ActionId.MegaflareTower, Actions.MegaflareStrike, minSoakers: 1);

    public void Tick(float delta, float elapsed) =>
        twisters.SetOffSteppedInto((stepper, spot) => bahamut?.CastFromHelper(Actions.Twister, stepper, at: new Placement(spot, 0f)));

    public static Vector3 OnCompass(float degrees, float radius)
    {
        var rad = degrees * MathF.PI / 180f;
        return new Vector3(radius * MathF.Sin(rad), 0f, -radius * MathF.Cos(rad));
    }

    // The rotation that faces this compass direction.
    public static float Facing(float degrees) => MathF.PI - degrees * MathF.PI / 180f;

    public static Vector3 Tower(int spot) => OnCompass(22.5f * spot, TowerRadius);

    private void SpawnActors()
    {
        bahamut = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.BahamutPrime,
            NameId: BNpcNameId.BahamutPrime,
            Level: Level,
            Targetable: true,
            Placement: new Placement(Vector3.Zero, 0f),
            LayoutId: BNpcLayoutId.BahamutPrime));
        nael = SpawnHidden(BNpcBaseId.NaelDeusDarnus, BNpcNameId.NaelDeusDarnus, BNpcLayoutId.NaelDeusDarnus, new Placement(new Vector3(2f, 0f, -3.89f), 0f));
        twintania = SpawnHidden(BNpcBaseId.Twintania, BNpcNameId.Twintania, BNpcLayoutId.Twintania, new Placement(new Vector3(10f, 0f, 3.05f), 0f));
    }

    private SimEnemy? SpawnHidden(uint bnpcBaseId, uint nameId, uint layoutId, Placement placement)
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: bnpcBaseId,
            NameId: nameId,
            Level: Level,
            EnemyList: EnemyListMode.Manual,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: placement,
            LayoutId: layoutId));

    private void LandInARow()
    {
        foreach (var (boss, at) in new[] { (nael, state.Nael), (twintania, state.Twintania), (bahamut, state.Bahamut) })
        {
            var degrees = at.RadiansFromNorth * 180f / MathF.PI;
            boss?.TeleportTo(new Placement(OnCompass(degrees, BossRadius), Facing(degrees + 180f)));
        }
    }

    private void MarkDives()
    {
        world.Party.Get(state.MegaflareDiveTarget)?.AttachLockonVfx(LockonId.MegaflareDive);
        world.Party.Get(state.TwistingDiveTarget)?.AttachLockonVfx(LockonId.TwistingDive);
    }

    // The line is set when the cast starts; the marked player can step out of it.
    private void Dive(SimEnemy? boss, PartyRole role, Core.EnemyActions.EnemyAction dive)
    {
        if (boss is null) return;
        var target = world.Party.Get(role) is { } member && member.IsAlive() ? member.Position : Vector3.Zero;
        boss.SetRotation(MathF.Atan2(target.X - boss.Position.X, target.Z - boss.Position.Z));
        boss.Cast(dive);
    }

    private void Towers()
    {
        foreach (var spot in state.Towers)
            bahamut?.CastFromHelper(Actions.MegaflareTower, at: new Placement(Tower(spot), 0f));
    }

    private void MegaflarePuddles()
    {
        foreach (var member in state.Puddles.Select(r => world.Party.Get(r)).OfType<SimCharacter>().Where(m => m.IsAlive()))
            bahamut?.CastFromHelper(Actions.MegaflarePuddle, at: new Placement(member.Position with { Y = 0f }, 0f));
    }

    private void ThermionicBurst(int pair)
    {
        var degrees = state.NaelDegrees + state.Turn * 22.5f * pair;
        foreach (var side in new[] { 0f, 180f })
            nael?.CastFromHelper(Actions.ThermionicBurst, at: new Placement(Vector3.Zero, Facing(degrees + side)));
    }

    private void Hypernova(int which)
    {
        var member = world.Party.Get(state.Hypernovas[which]) is { } m && m.IsAlive()
            ? m
            : world.Party.ActiveMembers().FirstOrDefault(p => p.IsAlive());
        if (member is null) return;
        var spot = member.Position with { Y = 0f };
        nael?.CastFromHelper(Actions.Hypernova, at: new Placement(spot, 0f));
        var n = puddles++;
        world.Events.Add(HypernovaPuddleAfter, () => world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = EObjId.HypernovaPuddle,
            Placement = new Placement(spot, 0f),
            EventId = DirectorEventId,
            TargetableStatus = 5,
            Arg2 = (0x48u + (uint)n) << 16 | 3,
        }));
    }

    private void Fireball()
    {
        var target = world.Party.Get(state.FireballTarget) is { } m && m.IsAlive()
            ? m
            : world.Party.ActiveMembers().FirstOrDefault(p => p.IsAlive());
        if (target is not null) twintania?.Cast(Actions.Fireball, target);
    }
}
