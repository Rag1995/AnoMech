namespace AnoMech.Scenarios.Top.P3ColossalBlow;

// User-forced rolls for TopP3ColossalBlowState; null leaves a field randomized.
public sealed class TopP3ColossalBlowStateOverrides
{
    // True: the first arm units stand north, southwest and southeast.
    public bool? NorthFirst { get; set; }

    public PerRoleSetting<SniperFodder> Fodder { get; set; } = new();
}
