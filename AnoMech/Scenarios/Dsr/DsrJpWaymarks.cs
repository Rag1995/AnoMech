using System.Numerics;
using AnoMech.Core.Game;

namespace AnoMech.Scenarios.Dsr;

// The JP PF (Lily Doll) preset, exported from the in-game "P2-P5" layout (MapID 788). Offsets from the arena centre
// (100, 100): A-D on the cardinals about 19.5y out, 1-4 on the intercardinals about 14y out
// (1 NE, 2 SE, 3 SW, 4 NW). Used with the Lily Doll Wroth Flames strat.
public static class DsrJpWaymarks
{
    public static WaymarkLayout Layout => new("JP · Lily Doll",
    [
        new(WaymarkSlot.A,     new Vector3(  0.012f, 0f, -19.598f)),
        new(WaymarkSlot.B,     new Vector3( 19.565f, 0f,   0.014f)),
        new(WaymarkSlot.C,     new Vector3(  0.017f, 0f,  19.458f)),
        new(WaymarkSlot.D,     new Vector3(-20.044f, 0f,  -0.208f)),
        new(WaymarkSlot.One,   new Vector3( 14.053f, 0f, -13.993f)),
        new(WaymarkSlot.Two,   new Vector3( 14.131f, 0f,  13.977f)),
        new(WaymarkSlot.Three, new Vector3(-14.033f, 0f,  14.031f)),
        new(WaymarkSlot.Four,  new Vector3(-13.997f, 0f, -13.997f)),
    ]);
}
