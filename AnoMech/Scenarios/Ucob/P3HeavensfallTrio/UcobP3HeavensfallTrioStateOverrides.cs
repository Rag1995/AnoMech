namespace AnoMech.Scenarios.Ucob.P3HeavensfallTrio;

// User-forced rolls for UcobP3HeavensfallTrioState; null leaves a field randomized.
public sealed class UcobP3HeavensfallTrioStateOverrides
{
    public Direction? Nael { get; set; }
    // Index into UcobP3HeavensfallTrioState.Arrangements.
    public int? Arrangement { get; set; }
    // 1 clockwise, -1 counterclockwise.
    public int? Turn { get; set; }
}
