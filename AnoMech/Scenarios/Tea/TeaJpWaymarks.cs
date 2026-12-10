using System.Numerics;
using AnoMech.Core.Game;

namespace AnoMech.Scenarios.Tea;

// The Mana DC (JP PF) preset, exported from the in-game "Mana" layout (MapID 694). Offsets from the
// arena centre (100, 100): A-D on the cardinals about 6y out, 2-4 on E, S and W about 13.7y out, and 1
// north-north-west about 18y out.
public static class TeaJpWaymarks
{
    public static WaymarkLayout Layout => new("JP · Mana",
    [
        new(WaymarkSlot.A,     new Vector3( -0.029f, 0f,  -5.929f)),
        new(WaymarkSlot.B,     new Vector3(  5.766f, 0f,   0.073f)),
        new(WaymarkSlot.C,     new Vector3(  0.014f, 0f,   5.950f)),
        new(WaymarkSlot.D,     new Vector3( -5.915f, 0f,   0.011f)),
        new(WaymarkSlot.One,   new Vector3( -6.944f, 0f, -16.778f)),
        new(WaymarkSlot.Two,   new Vector3( 13.700f, 0f,   0.128f)),
        new(WaymarkSlot.Three, new Vector3(  0.011f, 0f,  13.743f)),
        new(WaymarkSlot.Four,  new Vector3(-13.726f, 0f,  -0.005f)),
    ]);
}
