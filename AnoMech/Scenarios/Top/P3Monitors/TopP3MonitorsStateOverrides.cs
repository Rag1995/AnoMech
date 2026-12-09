namespace AnoMech.Scenarios.Top.P3Monitors;

public sealed class TopP3MonitorsStateOverrides
{
    // True: Omega's own monitor fires on its right (east, facing north).
    public bool? BossRight { get; set; }

    public PerRoleSetting<bool> Monitor { get; set; } = new();
}
