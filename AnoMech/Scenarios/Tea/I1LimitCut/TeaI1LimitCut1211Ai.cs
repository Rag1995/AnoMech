using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea.I1LimitCut;

// 1211式, as Mana DC runs it: everyone follows the Hawk Blasters clockwise from the first one on
// the party's side, and each pair waits on a spent blaster spot: 1/2 one step (45°) on, 3/4 two
// more, 5/6 one more, 7/8 one more. Each pair stands on one radius, at right angles to the way the
// party runs: the odd number on the outside facing straight out, so Cruise Chaser warps in between
// and Alpha Sword goes off the edge; the even number inside, facing him, so the charge goes
// straight through the centre. The rest pass behind (inside) his Alpha Sword, wait out the even
// number's charge, and gather south-west of the 5/6 line before the last pair.
public sealed class TeaI1LimitCut1211Ai : IScenarioAi<TeaI1LimitCutState>
{
    public string Name => "1211";

    private const float Exact = 0f;
    private const float OddRadius = 18.5f;
    // Clear of the blasters a step either side (10.4y off), and of the centre ones.
    private const float EvenRadius = 13f;
    private const float RunRadius = 15f;
    private const float RunUpRadius = 15.5f;
    private const float StepAsideRadius = 16.5f;
    private const float GatherRadius = 17.5f;

    // Degrees clockwise of the party's first blaster. A blaster and Cruise Chaser's hits take who is
    // under them as they start, so each move leaves just after the one it waits for.
    private const float OneTwo = 45f;
    private const float ThreeFour = 135f;
    private const float FiveSix = 180f;
    private const float SevenEight = 225f;
    private const float OneTwoWaitOutThreeFour = 112f;
    private const float Gather = 202f;

    private TeaI1LimitCutState state = null!;
    private SimWorld world = null!;

    public void Run(TeaI1LimitCutState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => AiMove.All(Vector2.Zero));
        // Onto the first blaster's spot as it goes off, just short of the second.
        ai.Move(6.30f, () => Numbers(n => At(-5f, RunUpRadius)), Exact);

        ai.Move(8.52f, () => Numbers(n => n switch { 1 => At(OneTwo, OddRadius), 2 => At(OneTwo, EvenRadius), _ => At(OneTwo, RunRadius) }), Exact);
        FaceOut(8.52f, 1, OneTwo);
        ai.Kbi(10.64f, [Number(1)]);
        ai.Move(10.72f, () => Numbers(n => n >= 3 ? At(90f, RunRadius) : null), Exact);
        ai.Kbi(12.14f, [Number(2)]);

        ai.Move(12.93f, () => Numbers(n => n switch { 3 => At(ThreeFour, OddRadius), 4 => At(ThreeFour, EvenRadius), >= 5 => At(ThreeFour, RunRadius), _ => null }), Exact);
        FaceOut(12.93f, 3, ThreeFour);
        world.Events.Add(14.10f, () => FaceCruiseChaser(2));

        // 1 and 2 stop short of 3's Alpha Sword and clear of 4's charge.
        ai.Move(15.17f, () => Numbers(n => n <= 2 ? At(OneTwoWaitOutThreeFour, StepAsideRadius) : null), Exact);
        ai.Kbi(15.31f, [Number(3)]);
        ai.Kbi(16.80f, [Number(4)]);

        // The second blasters reach the 5/6 spot; on as soon as it's spent.
        ai.Move(17.28f, () => Numbers(n => n switch { 5 => At(FiveSix, OddRadius), 6 => At(FiveSix, EvenRadius), >= 7 => At(FiveSix, RunUpRadius), _ => null }), Exact);
        FaceOut(17.28f, 5, FiveSix);
        world.Events.Add(19.10f, () => FaceCruiseChaser(4));
        ai.Kbi(19.95f, [Number(5)]);

        ai.Move(19.52f, () => Numbers(n => n switch { 7 => At(SevenEight, OddRadius), 8 => At(SevenEight, EvenRadius), _ => null }), Exact);
        FaceOut(19.52f, 7, SevenEight);
        // After 4's charge: 1-4 behind 5's Alpha Sword to the gathering spot.
        ai.Move(19.83f, () => Numbers(n => n <= 4 ? At(Gather, GatherRadius) : null), Exact);
        ai.Kbi(21.42f, [Number(6)]);

        world.Events.Add(23.60f, () => FaceCruiseChaser(6));
        ai.Kbi(24.58f, [Number(7)]);
        ai.Move(24.45f, () => Numbers(n => n is 5 or 6 ? At(Gather, GatherRadius) : null), Exact);
        ai.Kbi(26.05f, [Number(8)]);
        world.Events.Add(28.20f, () => FaceCruiseChaser(8));

        ai.Move(29.10f, () => AiMove.All(Vector2.Zero));
    }

    // Lily Doll's TEA macro: 東西スタートの場合、東側優先. Otherwise the northern blaster.
    private float FirstBlaster() => state.FirstBlasterAxis switch { 0 => 0f, 1 => 45f, 2 => 90f, _ => 315f };

    private Vector2 At(float clockwiseOfFirst, float radius)
    {
        var p = Geometry.OnCompass(FirstBlaster() + clockwiseOfFirst, radius);
        return new Vector2(p.X, p.Z);
    }

    // Faces straight out on arrival: rotation r faces (sin r, cos r), and out along compass θ is
    // (sin θ, -cos θ).
    private void FaceOut(float at, int number, float clockwiseOfFirst)
    {
        var compass = float.DegreesToRadians(FirstBlaster() + clockwiseOfFirst);
        var spot = At(clockwiseOfFirst, OddRadius);
        new AiManager(world).Move(at, () => AiMove.Single(Number(number), spot), Exact, facing: MathF.PI - compass);
    }

    private IAiMove Numbers(Func<int, Vector2?> at) =>
        AiMove.Create(Enumerable.Range(1, 8).Select(at).ToArray()).Assignments(state.Numbers);

    private PartyRole Number(int number) => state.Numbers[number - 1];

    private void FaceCruiseChaser(int number)
    {
        if (world.Party.Get(Number(number)) is { } member && member.IsAlive() && world.Party.IsBotDriven(member)
            && state.Objects.CruiseChaser is { } cruiseChaser)
            member.Face(cruiseChaser.Position);
    }
}
