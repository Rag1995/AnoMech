namespace AnoMech.Scenarios.Dsr.P2SanctityOfTheWard1;

// User-forced rolls for DsrP2SanctityOfTheWard1State; null leaves a field randomized.
public sealed class DsrP2SanctityOfTheWard1StateOverrides
{
    public Direction? Zephirin { get; set; }
    public bool? AdelphelEast { get; set; }
    public Direction? Thordan { get; set; }
    // Eighths clockwise from Thordan: 2 to 6.
    public int? EyeSteps { get; set; }

    public PerRoleSetting<SwordMark> Sword { get; set; } = new();
}
