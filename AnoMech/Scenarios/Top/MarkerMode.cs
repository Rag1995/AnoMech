namespace AnoMech.Scenarios.Top;

// Who marks the party for Hello World: the sim's automarker, or the player by hand through the
// party list or /mk, the bots then going where the signs they wear send them.
public enum MarkerMode
{
    Auto,
    Hand,
    // By hand with bind1-2 on the two who take the monitor (or the tethers) and attack1-4 on the
    // other four. Only P5 Omega offers it; elsewhere it reads as Hand.
    HandBind,
}
