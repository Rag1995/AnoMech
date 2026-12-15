namespace AnoMech.Scenarios.Tea.P4FateBeta;

public sealed class TeaP4FateBetaStateOverrides
{
    // Null = random.
    public FateBetaDebuff? MyDebuff { get; set; }
    public bool? Mirrored { get; set; }
    public bool? Stack { get; set; }
    // The Alexander, 0..3 west to east, that casts Radiant Sacrament; ignored unless it jumps.
    public int? SacramentClone { get; set; }
}
