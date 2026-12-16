namespace AnoMech.Scenarios.Dsr.P2SanctityOfTheWard2;

// User-forced rolls for DsrP2SanctityOfTheWard2State; null leaves a field randomized.
public sealed class DsrP2SanctityOfTheWard2StateOverrides
{
    public bool? PreyOnSupports { get; set; }
    public bool? StormsOnSupports { get; set; }

    public PerRoleSetting<bool> Prey { get; set; } = new();
}
