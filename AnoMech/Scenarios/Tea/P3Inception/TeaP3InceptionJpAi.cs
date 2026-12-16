using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Tea.TeaConstants;

namespace AnoMech.Scenarios.Tea.P3Inception;

public sealed class TeaP3InceptionJpAi : IScenarioAi<TeaP3InceptionState>
{
    public string Name => "JP · Lily Doll";
    public string? Group => "JP";

    private const float Exact = 0f;
    private const float GatherOut = 8f;
    private const float SideOfHeart = 18f;
    private const float HeartReach = 3f;

    private TeaP3InceptionState state = null!;

    public void Run(TeaP3InceptionState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);

        ai.Move(0.3f, () => AiMove.All(PrimeSide(0f, GatherOut)));
        ai.Move(TeaP3InceptionScenario.Spheres + 0.3f, () => Tethered(), Exact);
        ai.Move(TeaP3InceptionScenario.CrystalMarkers + 0.2f, () => Crystals(), Exact,
            arrivalTime: TeaP3InceptionScenario.CrystalsDrop - 0.4f);
        ai.Move(TeaP3InceptionScenario.CrystalsDrop + 0.4f, () => Droppers(PrimeSide(0f, GatherOut)), Exact,
            arrivalTime: TeaP3InceptionScenario.Shatter - 0.4f);
        ai.Move(TeaP3InceptionScenario.Shatter + 0.5f, Flarethrowers, Exact,
            arrivalTime: TeaP3InceptionScenario.Flarethrowers[0] - 0.5f);
        ai.Move(TeaP3InceptionScenario.Flarethrowers[2] + 0.6f, AroundTheHeart, Exact);
        ai.Move(TeaP3InceptionScenario.HeartFlies + 0.2f, BesideTheHeart, Exact,
            arrivalTime: TeaP3InceptionScenario.Resolve - 0.4f);
        ai.Move(TeaP3InceptionScenario.Sacrament + 0.7f, ChaserBaits, Exact,
            arrivalTime: TeaP3InceptionScenario.AlphaSwords[0] - 0.4f);
    }

    private Vector2 PrimeSide(float x, float distance) => new(x, state.PrimeSide * distance);

    private Vector2 HeartSide(float x, float distance) => new(x, -state.PrimeSide * distance);

    private IAiMove Tethered()
    {
        Vector2[] crossed = [PrimeSide(16.7f, 7f), PrimeSide(7f, 17f), PrimeSide(-16.9f, 7f), PrimeSide(-7f, 17f)];
        var spots = new Vector2?[8];
        for (var i = 0; i < state.Tethered.Count; i++) spots[(int)state.Tethered[i]] = crossed[i];
        return AiMove.Create(spots).NaturalOrder();
    }

    private IAiMove Crystals()
    {
        Vector2[] seams = [HeartSide(-4.9f, 5.7f), HeartSide(4.9f, 5.7f), HeartSide(-4.9f, 16f), HeartSide(4.9f, 16f)];
        var spots = new Vector2?[8];
        for (var i = 0; i < state.CrystalDroppers.Count; i++) spots[(int)state.CrystalDroppers[i]] = seams[i];
        return AiMove.Create(spots).NaturalOrder();
    }

    private IAiMove Droppers(Vector2 to)
    {
        var spots = new Vector2?[8];
        foreach (var role in state.CrystalDroppers) spots[(int)role] = to;
        return AiMove.Create(spots).NaturalOrder();
    }

    private IAiMove Flarethrowers()
    {
        var justice = -TeaP3InceptionState.RobotX;
        var spots = new Vector2?[8];
        foreach (var role in PerRole.All)
            spots[(int)role] = role switch
            {
                PartyRole.MainTank => new Vector2(justice + 5.7f, 0f),
                PartyRole.OffTank => HeartSide(justice + 1.2f, 4f),
                _ => PrimeSide(justice + 7.4f, 14.5f),
            };
        return AiMove.Create(spots).NaturalOrder();
    }

    // The True Heart stops short of the centre on its own side.
    private IAiMove AroundTheHeart() =>
        AiMove.Create(Enumerable.Range(0, 8)
                .Select(i => (Vector2?)(HeartSide(0f, TeaP3InceptionScenario.HeartStopRadius) + Flat(Geometry.OnCompass(45f * i, HeartReach))))
                .ToArray())
            .NaturalOrder();

    private IAiMove BesideTheHeart()
    {
        var west = Flat(Geometry.OnCompass(state.HeartHeading - 90f, SideOfHeart));
        var east = Flat(Geometry.OnCompass(state.HeartHeading + 90f, SideOfHeart));
        var spots = new Vector2?[8];
        foreach (var role in PerRole.All)
            spots[(int)role] = role is PartyRole.MainTank or PartyRole.OffTank || state.DebuffOf(role) == InceptionDebuff.SharedSentence
                ? west
                : east;
        return AiMove.Create(spots).NaturalOrder();
    }

    private IAiMove ChaserBaits()
    {
        Vector2[] waymarkB = [new(4.9f, 0f), new(5.8f, -1.3f), new(5.8f, 1.3f), new(7.0f, 0f)];
        var atB = 0;
        var spots = new Vector2?[8];
        foreach (var role in PerRole.All)
            spots[(int)role] = role switch
            {
                PartyRole.MainTank => new Vector2(18.5f, 0f),
                PartyRole.RegenHealer => new Vector2(-2.4f, 0f),
                PartyRole.ShieldHealer => new Vector2(0f, 2.3f),
                _ when (int)role >= 4 && state.DebuffOf(role) == InceptionDebuff.RestrainingOrder => new Vector2(0f, -2.3f),
                _ => waymarkB[atB++ % waymarkB.Length],
            };
        return AiMove.Create(spots).NaturalOrder();
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);
}
