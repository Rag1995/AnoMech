using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using Actions = AnoMech.Scenarios.Top.TopActions;

namespace AnoMech.Scenarios.Top.P3ColossalBlow;

// TOP P3's opener: two Wave Repeaters, each a circle at the centre and three rings walking out
// behind it, two triangles of arm units' Colossal Blows, and Sniper Cannon's spreads and stacks
// as the last ring goes out.
public sealed class TopP3ColossalBlowScenario : IScenario
{
    public string Name => "Wave Repeater/Colossal Blow";
    public IPhase Phase => TopZone.P3;

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP3ColossalBlowJpAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly TopP3ColossalBlowSettingsWindow settingsWindow = new();

    private const float ArmRadius = 14f;
    private const float SniperFodderDuration = 19f;

    // North-first: the first triangle points north, the second south.
    private static readonly Vector3[] FirstArms = [Arm(0f), Arm(MathF.PI * 2f / 3f), Arm(-MathF.PI * 2f / 3f)];
    private static readonly Vector3[] SecondArms = [Arm(MathF.PI), Arm(-MathF.PI / 3f), Arm(MathF.PI / 3f)];
    private static readonly bool[] FirstArmsRight = [true, false, false];
    private static readonly bool[] SecondArmsRight = [true, true, false];

    private SimWorld world = null!;
    private TopP3ColossalBlowState state = null!;
    private SimEnemy? omega;
    private List<SimEnemy?> firstArms = [];
    private List<SimEnemy?> secondArms = [];

    private static Vector3 Arm(float clockwiseFromNorth) =>
        new(ArmRadius * MathF.Sin(clockwiseFromNorth), 0f, -ArmRadius * MathF.Cos(clockwiseFromNorth));

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new TopP3ColossalBlowState(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides);
        firstArms = [];
        secondArms = [];
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<TopP3ColossalBlowState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, PlacePlayersNearTheCentre);
        world.Events.Add(0.00f, SpawnOmega);
        world.Events.Add(9.23f, MarkSniperFodder);
        // Each triangle warps in 13.5s before its blow. UNVERIFIED for the first: players are already
        // heading for their side before then, so it is shown earlier here.
        world.Events.Add(9.31f, () => firstArms = SpawnArms(FirstArms, FirstArmsRight));
        world.Events.Add(9.31f, () => omega?.CastFromHelper(Actions.WaveRepeater, at: new Placement(Vector3.Zero, 0f)));
        world.Events.Add(15.38f, () => secondArms = SpawnArms(SecondArms, SecondArmsRight));
        world.Events.Add(16.40f, () => Ring(0));
        world.Events.Add(17.47f, () => omega?.CastFromHelper(Actions.WaveRepeater, at: new Placement(Vector3.Zero, 0f)));
        world.Events.Add(18.45f, () => Ring(1));
        world.Events.Add(20.50f, () => Ring(2));
        world.Events.Add(24.36f, () => firstArms.ForEach(arm => arm?.Cast(Actions.ColossalBlow)));
        world.Events.Add(24.55f, () => Ring(0));
        world.Events.Add(26.61f, () => Ring(1));
        world.Events.Add(26.90f, () => secondArms.ForEach(arm => arm?.Cast(Actions.ColossalBlow)));
        world.Events.Add(28.34f, SniperCannons);
        world.Events.Add(28.66f, () => Ring(2));
    }

    private void PlacePlayersNearTheCentre()
    {
        foreach (var player in world.Party.Players().ToList())
            if (player.IsAlive()) player.TeleportTo(new Placement(new Vector3(0f, 0f, 4f), MathF.PI));
    }

    // UNVERIFIED: its name, layout and look; it is untargetable through the opener.
    private void SpawnOmega()
    {
        omega = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.OmegaReconfigured,
            NameId: BNpcNameId.OmegaM_1DD3,
            Level: Level,
            Targetable: false,
            EnemyList: EnemyListMode.Always,
            Placement: new Placement(Vector3.Zero, MathF.PI)));
    }

    private List<SimEnemy?> SpawnArms(Vector3[] northFirst, bool[] right) =>
        northFirst.Select((offset, i) =>
        {
            var position = state.Oriented(offset);
            var arm = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: right[i] ? BNpcBaseId.RightArmUnit : BNpcBaseId.LeftArmUnit,
                NameId: right[i] ? BNpcNameId.RightArmUnit : BNpcNameId.LeftArmUnit,
                Level: Level,
                Targetable: false,
                EnemyList: EnemyListMode.Manual,
                LayoutId: right[i] ? BNpcLayoutId.RightArmUnit : BNpcLayoutId.LeftArmUnit,
                Placement: new Placement(position, MathF.Atan2(-position.X, -position.Z))));
            arm?.PlayActionTimeline(right[i] ? ActionTimelineId.WarpEnd : ActionTimelineId.WarpEnd2);
            return arm;
        }).ToList();

    private void Ring(int ring) => omega?.CastFromHelper(Actions.WaveRepeaterRings[ring], at: new Placement(Vector3.Zero, 0f));

    private IEnumerable<SimCharacter> Alive() => world.Party.ActiveMembers().Where(m => m.IsAlive());

    private void MarkSniperFodder()
    {
        foreach (var member in Alive())
            if (member is ISimPartyMember { Role: var role } && state.Fodder.TryGetValue(role, out var fodder) && fodder != SniperFodder.None)
                member.AddStatus(fodder == SniperFodder.Spread ? StatusId.SniperCannonFodder : StatusId.HighPoweredSniperCannonFodder, SniperFodderDuration);
    }

    private void SniperCannons()
    {
        foreach (var member in Alive().ToList())
            if (member is ISimPartyMember { Role: var role } && state.Fodder.TryGetValue(role, out var fodder) && fodder != SniperFodder.None)
                omega?.CastFromHelper(fodder == SniperFodder.Spread ? Actions.SniperCannon : Actions.HighPoweredSniperCannon, member);
    }
}
