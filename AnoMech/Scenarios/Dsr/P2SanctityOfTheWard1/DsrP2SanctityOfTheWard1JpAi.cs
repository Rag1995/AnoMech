using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P2SanctityOfTheWard1;

// Lily Doll: pairs MT/ST, H1/H2, D1/D2, D3/D4. Sword 1 goes with the MT group (MT H1 D1 D3) to the
// edge across from Zephirin, sword 2 with the ST group (ST H2 D2 D4) to the edge behind him; a
// sword in the wrong group swaps with its partner. Both groups stand a little toward the side the
// dashes turn, step on further that way once the second dash's spheres have gone, and look away
// from Thordan and the eye.
public sealed class DsrP2SanctityOfTheWard1JpAi : IScenarioAi<DsrP2SanctityOfTheWard1State>
{
    public string Name => "JP · Lily Doll";
    public string? Group => "JP";

    private static readonly PartyRole[] MtGroup = [PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps];

    public static readonly Dictionary<PartyRole, PartyRole> Partner = new()
    {
        [PartyRole.MainTank] = PartyRole.OffTank, [PartyRole.OffTank] = PartyRole.MainTank,
        [PartyRole.RegenHealer] = PartyRole.ShieldHealer, [PartyRole.ShieldHealer] = PartyRole.RegenHealer,
        [PartyRole.MeleeDpsA] = PartyRole.MeleeDpsB, [PartyRole.MeleeDpsB] = PartyRole.MeleeDpsA,
        [PartyRole.PhysRangedDps] = PartyRole.CasterDps, [PartyRole.CasterDps] = PartyRole.PhysRangedDps,
    };

    public const float EdgeRadius = 20f;
    public const float FirstOffsetDegrees = 11.7f;
    public const float SecondOffsetDegrees = 33.3f;
    public const float StepOnAt = 24.5f;

    private DsrP2SanctityOfTheWard1State state = null!;
    private SimWorld world = null!;

    public void Run(DsrP2SanctityOfTheWard1State stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);

        ai.Move(0.5f, () => ByRole(WaitBesideThordan));
        ai.Move(12.3f, () => ByRole(role => EdgeSpot(role, FirstOffsetDegrees)), arrivalTime: 16.5f);
        world.Events.Add(19.5f, FaceAwayFromBothGazes);
        ai.Move(StepOnAt, () => ByRole(role => EdgeSpot(role, SecondOffsetDegrees)), jitter: 0f);
    }

    // The MT group after swaps, which stands across from Zephirin.
    public static HashSet<PartyRole> AcrossFromZephirin(DsrP2SanctityOfTheWard1State state)
    {
        var across = MtGroup.ToHashSet();
        if (!across.Contains(state.SwordOne)) Swap(across, state.SwordOne);
        if (across.Contains(state.SwordTwo)) Swap(across, state.SwordTwo);
        return across;
    }

    private static void Swap(HashSet<PartyRole> across, PartyRole role)
    {
        var partner = Partner[role];
        if (across.Remove(role)) across.Add(partner);
        else if (across.Remove(partner)) across.Add(role);
    }

    private static Vector3? WaitBesideThordan(PartyRole role)
    {
        var mt = MtGroup.Contains(role);
        var slot = Array.IndexOf(mt ? MtGroup : MtGroup.Select(r => Partner[r]).ToArray(), role);
        return new Vector3((slot - 1.5f) * 1.5f, 0f, mt ? 4f : 5.5f);
    }

    private Vector3? EdgeSpot(PartyRole role, float offsetDegrees)
    {
        var zephirin = state.Zephirin.RadiansFromNorth * 180f / MathF.PI;
        var heading = AcrossFromZephirin(state).Contains(role) ? zephirin + 180f : zephirin;
        return DsrP2SanctityOfTheWard1Scenario.OnCompass(heading + state.Turn * offsetDegrees, EdgeRadius);
    }

    private void FaceAwayFromBothGazes()
    {
        var gazes = new[]
        {
            state.Thordan.Apply(new Vector3(0f, 0f, -DsrP2SanctityOfTheWard1Scenario.ThordanRadius)),
            state.Eye.Apply(new Vector3(0f, 0f, -DsrConstants.Geometry.P5EyeRadius)),
        };
        foreach (var bot in world.Party.ActiveMembers().Where(world.Party.IsBotDriven).ToList())
        {
            bot.StopMoving();
            var facing = Enumerable.Range(0, 72).Select(step => step * MathF.PI / 36f)
                .MaxBy(angle => gazes.Min(gaze => AngleFrom(bot.Position, angle, gaze)));
            bot.Face(bot.Position + new Vector3(MathF.Sin(facing), 0f, MathF.Cos(facing)));
        }
    }

    private static float AngleFrom(Vector3 from, float facing, Vector3 target)
    {
        var toTarget = MathF.Atan2(target.X - from.X, target.Z - from.Z);
        var delta = MathF.Abs(toTarget - facing) % (2f * MathF.PI);
        return delta > MathF.PI ? 2f * MathF.PI - delta : delta;
    }

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
}
