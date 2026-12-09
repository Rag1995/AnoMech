namespace AnoMech.Scenarios.Top.P4BlueScreen;

public sealed class TopP4BlueScreenStateOverrides
{
    // Marked for the stack in every round, never, or rolled.
    public PerRoleSetting<bool> StackTarget { get; set; } = new();
}
