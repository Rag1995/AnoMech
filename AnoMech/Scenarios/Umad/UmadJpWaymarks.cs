using System.Numerics;
using AnoMech.Core.Game;

namespace AnoMech.Scenarios.Umad;

// The JP (yan) preset, exported from the in-game "DMU" layout (MapID 1094). Offsets from the arena centre
// (100, 100): A-D on the cardinals about 14y out, 1-4 on the intercardinals about 13y out
// (1 NW, 2 NE, 3 SE, 4 SW). Used with the yan Black Hole strat.
public static class UmadJpWaymarks
{
    public static WaymarkLayout Layout => new("JP · yan",
    [
        new(WaymarkSlot.A,     new Vector3( -0.164f, 0f, -14.398f)),
        new(WaymarkSlot.B,     new Vector3( 14.364f, 0f,   0.144f)),
        new(WaymarkSlot.C,     new Vector3( -0.035f, 0f,  13.947f)),
        new(WaymarkSlot.D,     new Vector3(-14.032f, 0f,  -0.037f)),
        new(WaymarkSlot.One,   new Vector3( -9.312f, 0f,  -8.808f)),
        new(WaymarkSlot.Two,   new Vector3(  9.139f, 0f,  -8.635f)),
        new(WaymarkSlot.Three, new Vector3(  9.322f, 0f,   9.200f)),
        new(WaymarkSlot.Four,  new Vector3( -8.973f, 0f,   9.332f)),
    ]);
}
