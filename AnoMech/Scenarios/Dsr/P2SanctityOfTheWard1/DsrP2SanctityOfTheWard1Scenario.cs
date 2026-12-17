using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using Actions = AnoMech.Scenarios.Dsr.DsrActions;

namespace AnoMech.Scenarios.Dsr.P2SanctityOfTheWard1;

// DSR P2's first Sanctity of the Ward: Zephirin's Sacred Sever shared four times, swords one and
// two in turn, while Adelphel and Janlenoux dash three chords round the edge leaving Brightspheres
// that burst behind them, and Thordan and the eye glare as the first dashes go.
public sealed class DsrP2SanctityOfTheWard1Scenario : IScenario
{
    public string Name => "Sanctity of the Ward (first half)";
    public IPhase Phase => DsrZone.P2;
    public float BgmSecondsAtStart => 198.15f;

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrP2SanctityOfTheWard1JpAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly DsrP2SanctityOfTheWard1SettingsWindow settingsWindow = new();

    public const float DashRadius = 21f;
    public const float DashTurnDegrees = 112.5f;
    public const float KnightStart = 5f;
    public const float ZephirinRadius = 15f;
    public const float ThordanRadius = 25f;
    public static readonly float[] DashTimes = [20.08f, 21.70f, 23.23f];
    // Both knights leave one at each in turn along their own path: where they stood, then along each dash.
    public static readonly float[] SphereSpawns = [20.73f, 21.03f, 21.37f, 22.33f, 22.64f, 22.95f, 23.92f, 24.17f, 24.54f];
    public const float SphereCastsAfter = 0.74f;
    private const float SphereFadesAfter = 2.4f;
    private const float DashSpeed = 40f;

    private SimWorld world = null!;
    private DsrP2SanctityOfTheWard1State state = null!;
    private SimEnemy? thordan, zephirin, adelphel, janlenoux, grinnaux, charibert, noudenet, hermenost, haumeric;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new DsrP2SanctityOfTheWard1State(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<DsrP2SanctityOfTheWard1State>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, SpawnActors);
        world.Events.Add(1.38f, () => Timeline(Knights(), TimelineId.KnightAppears));
        world.Events.Add(2.50f, () => thordan?.Cast(ActionId.SanctityOfTheWard, animationLock: 3.1f));
        world.Events.Add(9.51f, () => thordan?.SetTargetable(false));
        world.Events.Add(9.57f, () => Timeline([thordan], ActionTimelineId.WarpStart));
        world.Events.Add(9.64f, () => Timeline(Knights(), ActionTimelineId.WarpStart));
        world.Events.Add(10.42f, LandForSanctity);
        world.Events.Add(10.74f, () => world.Map.AddEffect(MapEffect.EyeOpens, (byte)state.Eye.Index()));
        world.Events.Add(10.82f, () => Timeline([zephirin, adelphel, janlenoux], ActionTimelineId.WarpEnd));
        world.Events.Add(10.90f, () => ListInEnemyList([zephirin, adelphel, janlenoux], true));
        world.Events.Add(11.97f, MarkSwords);
        world.Events.Add(13.01f, () => Timeline([thordan], ActionTimelineId.WarpEnd));
        world.Events.Add(15.06f, () => thordan?.Cast(ActionId.DragonsGaze, animationLock: 2.1f));
        world.Events.Add(20.00f, () => Sever(state.SwordOne));
        world.Events.Add(21.78f, () => Sever(state.SwordTwo));
        world.Events.Add(23.63f, () => Sever(state.SwordOne));
        world.Events.Add(25.34f, () => Sever(state.SwordTwo));
        for (var i = 0; i < DashTimes.Length; i++)
        {
            var dash = i;
            world.Events.Add(DashTimes[i], () => Dash(dash));
        }
        for (var i = 0; i < SphereSpawns.Length; i++)
        {
            var sphere = i;
            world.Events.Add(SphereSpawns[i], () => SpawnSpheres(sphere));
        }
        world.Events.Add(20.13f, () => world.Map.AddEffect(MapEffect.EyeGlares, (byte)state.Eye.Index()));
        world.Events.Add(20.18f, Gazes);
        world.Events.Add(21.10f, () => world.Map.AddEffect(MapEffect.EyeCloses, (byte)state.Eye.Index()));
        world.Events.Add(24.79f, () => Leave(adelphel));
        world.Events.Add(24.79f, () => Leave(janlenoux));
        world.Events.Add(26.90f, () => Leave(zephirin));
    }

    public void RunInstanceEvents(SimWorld instanceWorld) { }

    // Where each knight stands before its dashes, then the three ends of them.
    public static Vector3[] DashCorners(DsrP2SanctityOfTheWard1State state, bool adelphel)
    {
        var east = state.AdelphelEast == adelphel;
        var firstHeading = adelphel ? 180f : 0f;
        return
        [
            new Vector3(east ? KnightStart : -KnightStart, 0f, 0f),
            .. Enumerable.Range(0, 3).Select(i => OnCompass(firstHeading + state.Turn * DashTurnDegrees * i, DashRadius)),
        ];
    }

    // Where each Brightsphere appears, in SphereSpawns order.
    public static Vector3[] SphereSpots(DsrP2SanctityOfTheWard1State state, bool adelphel)
    {
        var c = DashCorners(state, adelphel);
        return
        [
            c[0], Vector3.Lerp(c[0], c[1], 0.5f), c[1],
            Vector3.Lerp(c[1], c[2], 1f / 3f), Vector3.Lerp(c[1], c[2], 2f / 3f), c[2],
            Vector3.Lerp(c[2], c[3], 1f / 3f), Vector3.Lerp(c[2], c[3], 2f / 3f), c[3],
        ];
    }

    public static Vector3 OnCompass(float degrees, float radius)
    {
        var rad = degrees * MathF.PI / 180f;
        return new Vector3(radius * MathF.Sin(rad), 0f, -radius * MathF.Cos(rad));
    }

    private IEnumerable<SimEnemy?> Knights() => [adelphel, janlenoux, hermenost, grinnaux, haumeric, zephirin, noudenet, charibert];

    private void SpawnActors()
    {
        thordan = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KingThordanP2,
            NameId: BNpcNameId.KingThordan,
            Level: Level,
            Targetable: true,
            Placement: new Placement(Vector3.Zero, 0f),
            LayoutId: LayoutId.KingThordanP2,
            Appearance: Appearance.KingThordanP2));
        adelphel = SpawnHidden(BNpcBaseId.SerAdelphel, BNpcNameId.SerAdelphel, LayoutId.SerAdelphel, Appearance.SerAdelphel, new Placement(new Vector3(0f, 0f, 8f), -MathF.PI));
        janlenoux = SpawnHidden(BNpcBaseId.SerJanlenoux, BNpcNameId.SerJanlenoux, LayoutId.SerJanlenoux, Appearance.SerJanlenoux, new Placement(new Vector3(5.66f, 0f, 5.66f), -2.36f));
        hermenost = SpawnHidden(BNpcBaseId.SerHermenost, BNpcNameId.SerHermenost, LayoutId.SerHermenost, Appearance.SerHermenost, new Placement(new Vector3(0f, 0f, -8f), 0f));
        grinnaux = SpawnHidden(BNpcBaseId.SerGrinnaux, BNpcNameId.SerGrinnaux, LayoutId.SerGrinnaux, Appearance.SerGrinnaux, new Placement(new Vector3(5.66f, 0f, -5.66f), -0.79f));
        haumeric = SpawnHidden(BNpcBaseId.SerHaumeric, BNpcNameId.SerHaumeric, LayoutId.SerHaumeric, Appearance.SerHaumeric, new Placement(new Vector3(-5.66f, 0f, -5.66f), 0.79f));
        zephirin = SpawnHidden(BNpcBaseId.SerZephirin, BNpcNameId.SerZephirin, LayoutId.SerZephirin, Appearance.SerZephirin, new Placement(new Vector3(-8f, 0f, 0f), MathF.PI / 2f));
        noudenet = SpawnHidden(BNpcBaseId.SerNoudenet, BNpcNameId.SerNoudenet, LayoutId.SerNoudenet, Appearance.SerNoudenet, new Placement(new Vector3(8f, 0f, 0f), -MathF.PI / 2f));
        charibert = SpawnHidden(BNpcBaseId.SerCharibert, BNpcNameId.SerCharibert, LayoutId.SerCharibert, Appearance.SerCharibert, new Placement(new Vector3(-5.66f, 0f, 5.66f), 2.36f));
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

    // Only Zephirin, Adelphel, Janlenoux and Thordan show again; the rest wait unseen in their
    // second-half spots.
    private void LandForSanctity()
    {
        zephirin?.TeleportTo(state.Zephirin.Apply(new Placement(new Vector3(0f, 0f, -ZephirinRadius), 0f)));
        adelphel?.TeleportTo(new Placement(DashCorners(state, adelphel: true)[0], 0f));
        janlenoux?.TeleportTo(new Placement(DashCorners(state, adelphel: false)[0], MathF.PI));
        thordan?.TeleportTo(state.Thordan.Apply(new Placement(new Vector3(0f, 0f, -ThordanRadius), 0f)));
        charibert?.TeleportTo(new Placement(new Vector3(0f, 0f, -6f), 0f));
        hermenost?.TeleportTo(new Placement(new Vector3(0f, 0f, 6f), MathF.PI));
        haumeric?.TeleportTo(new Placement(new Vector3(-6f, 0f, 0f), MathF.PI / 2f));
        noudenet?.TeleportTo(new Placement(new Vector3(6f, 0f, 0f), -MathF.PI / 2f));
        grinnaux?.TeleportTo(new Placement(Vector3.Zero, 0f));
    }

    private void MarkSwords()
    {
        world.Party.Get(state.SwordOne)?.AttachLockonVfx(LockonId.SwordOne);
        world.Party.Get(state.SwordTwo)?.AttachLockonVfx(LockonId.SwordTwo);
    }

    private void Sever(PartyRole role)
    {
        if (world.Party.Get(role) is { } target && target.IsAlive())
            zephirin?.Cast(Actions.SacredSever, target);
    }

    private void Dash(int dash)
    {
        foreach (var (knight, isAdelphel) in new[] { (adelphel, true), (janlenoux, false) })
        {
            if (knight is null) continue;
            var corners = DashCorners(state, isAdelphel);
            var from = corners[dash];
            var to = corners[dash + 1];
            knight.SetRotation(MathF.Atan2(to.X - from.X, to.Z - from.Z));
            knight.Cast(Actions.ShiningBlade(Vector3.Distance(from, to)), to);
            world.Events.Add(0.1f, () => knight.MoveTo(to, DashSpeed));
        }
    }

    private void SpawnSpheres(int index)
    {
        foreach (var isAdelphel in new[] { true, false })
        {
            var spot = SphereSpots(state, isAdelphel)[index];
            if (world.SpawnEnemy(new EnemySpawnConfig(
                    BNpcBaseId: BNpcBaseId.Brightsphere,
                    NameId: BNpcNameId.Brightsphere,
                    Level: Level,
                    EnemyList: EnemyListMode.Never,
                    Placement: new Placement(spot, 0f),
                    LayoutId: LayoutId.Brightsphere)) is not { } sphere) continue;
            world.Events.Add(SphereCastsAfter, () => sphere.Cast(Actions.BrightFlare));
            world.Events.Add(SphereFadesAfter, sphere.Despawn);
        }
    }

    private void Gazes()
    {
        thordan?.CastFromHelper(Actions.DragonsGazeHit);
        thordan?.CastFromHelper(Actions.DragonsGlory, at: state.Eye.Apply(new Placement(new Vector3(0f, 6.5f, -Geometry.P5EyeRadius), 0f)));
    }
}
