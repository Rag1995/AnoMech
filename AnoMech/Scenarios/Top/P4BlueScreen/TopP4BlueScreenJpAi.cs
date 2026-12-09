using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Top.P4BlueScreen;

// Lily Doll's P4 (TOP macro), the tuuufless layout:
//     MT … ST
//   (D)D3 ★ D4(B)
//     H1 … H2
//   (3)D1 … D2(2)
//      頭(C)頭
// Spreads on a 15y circle, west and east halves, north to south tanks, ranged, healers, melee,
// 22.5° apart. The stacks go just either side of south. 頭割り：下調整, 人数調整：D1D2 — with both
// markers on one side, the lower of the two crosses over and the other side's melee comes back.
public sealed class TopP4BlueScreenJpAi : IScenarioAi<TopP4BlueScreenState>
{
    public string Name => "JP · Lily Doll";
    public string? Group => "JP";

    private static readonly PartyRole[] NorthToSouth =
    [
        PartyRole.MainTank, PartyRole.OffTank, PartyRole.PhysRangedDps, PartyRole.CasterDps,
        PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB,
    ];

    private const float SpreadRadius = 15f;
    private const float StackRadius = 14.5f;
    private const float InsideTheRingRadius = 9f;
    private const float StackAngle = 22.5f;

    private TopP4BlueScreenState state = null!;

    public void Run(TopP4BlueScreenState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);
        const float jitter = 0.05f;

        ai.Move(0.1f, () => ByRole(Spread), jitter);
        ai.Move(15.0f, () => ByRole(r => Stack(0, r, StackRadius)), jitter);
        ai.Move(20.0f, () => ByRole(r => Vector2.Normalize(Stack(0, r, StackRadius) + Spread(r)) * 8f), jitter);  // inside the second ring
        ai.Move(22.35f, () => ByRole(Spread), jitter);
        ai.Move(25.05f, () => ByRole(r => Stack(1, r, InsideTheRingRadius)), jitter);                            // the 12-18y ring
        ai.Move(26.50f, () => ByRole(r => Stack(1, r, StackRadius)), jitter);
        ai.Move(29.85f, () => ByRole(Spread), jitter);
        ai.Move(35.40f, () => ByRole(r => Stack(2, r, StackRadius)), jitter);
        ai.Move(41.95f, () => ByRole(r => Stack(2, r, InsideTheRingRadius)), jitter);                            // after the 6-12y ring
        ai.Move(45.70f, () => ByRole(_ => new Vector2(0f, 9f)), 0.3f);
    }

    public static bool West(PartyRole role) => Array.IndexOf(NorthToSouth, role) % 2 == 0;

    public static Vector2 Spread(PartyRole role)
    {
        var rank = Array.IndexOf(NorthToSouth, role) / 2;
        return Polar((112.5f - 22.5f * rank) * (West(role) ? -1f : 1f), SpreadRadius);
    }

    // Which side of south each role stacks on this round.
    public static bool StacksWest(PartyRole role, PartyRole first, PartyRole second)
    {
        if (West(first) != West(second)) return West(role);
        var lower = Array.IndexOf(NorthToSouth, first) > Array.IndexOf(NorthToSouth, second) ? first : second;
        var otherMelee = West(first) ? PartyRole.MeleeDpsB : PartyRole.MeleeDpsA;
        return role == lower || role == otherMelee ? !West(role) : West(role);
    }

    private Vector2 Stack(int round, PartyRole role, float radius)
    {
        var targets = state.StackTargets[round];
        return Polar(StacksWest(role, targets[0], targets[1]) ? -StackAngle : StackAngle, radius);
    }

    // Degrees from south, positive towards the east; x = east, z = south.
    private static Vector2 Polar(float degrees, float radius)
    {
        var a = degrees * MathF.PI / 180f;
        return new Vector2(MathF.Sin(a), MathF.Cos(a)) * radius;
    }

    private static IAiMove ByRole(Func<PartyRole, Vector2> at) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(r => (Vector2?)at(r)).ToArray()).NaturalOrder();
}
