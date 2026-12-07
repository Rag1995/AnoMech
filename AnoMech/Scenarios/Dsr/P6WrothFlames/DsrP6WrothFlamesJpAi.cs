using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Scenarios.Dsr.P6WrothFlames;

public sealed class DsrP6WrothFlamesJpAi : DsrP6WrothFlamesAi
{
    private static readonly PartyRole[] FromNidhogg =
    [
        PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB,
        PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.RegenHealer, PartyRole.ShieldHealer,
    ];

    private static readonly Vector2[] HotWingPairs = [new(-17f, 0f), new(-8.5f, 0f)];

    private static readonly Vector2[] HotWingSpreads =
        [new(1f, -2.3f), new(6.5f, 1.7f), new(12f, -2f), new(17.5f, 1.5f)];

    private static readonly Vector2[] HotTailPairs = [new(-17f, -12f), new(-9f, -15f)];

    private static readonly Vector2[] HotTailSpreads =
        [new(-1f, -12f), new(5f, -17f), new(11f, -12f), new(17f, -17f)];

    public override string Name => "JP · Lily Doll (priority line)";
    public override string? Group => "JP";

    protected override Dictionary<PartyRole, Sign> FlameMarkers() => [];

    protected override IAiMove FlameSpots()
    {
        var pairs = state.HotWing ? HotWingPairs : HotTailPairs;
        var spreads = state.HotWing ? HotWingSpreads : HotTailSpreads;
        var spots = new Dictionary<PartyRole, Vector2>();
        Seat(WrothFlame.Entangled, pairs);
        Seat(WrothFlame.None, pairs);
        Seat(WrothFlame.Spreading, spreads);
        return ByRole(role => spots.TryGetValue(role, out var spot) ? OnThirdOrbsSide(spot.X, spot.Y) : null);

        void Seat(WrothFlame flame, Vector2[] line)
        {
            foreach (var (role, spot) in FromNidhogg.Where(r => state.Flame[r] == flame).Zip(line))
                spots[role] = spot;
        }
    }
}
