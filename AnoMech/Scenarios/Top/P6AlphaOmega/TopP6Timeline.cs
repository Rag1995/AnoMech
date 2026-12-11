namespace AnoMech.Scenarios.Top.P6AlphaOmega;

public enum TopP6Start
{
    Full,
    FirstUnlimited,
    SecondUnlimited,
    CosmoMeteor,
}

// When each P6 block starts, for a run from `start`. Offsets follow Knucklesssss/AnoMech-TW's
// recording (20260919-151921) and cactbot's TOP timeline, through Run: ****mi*.
public sealed class TopP6Timeline
{
    // Unlimited Wave Cannon: the puddles under everyone, from its cast.
    public const float FirstPuddle = 10.033f;
    public const float PuddleInterval = 2.002f;
    public const int Puddles = 6;
    public const float LastPuddle = FirstPuddle + (Puddles - 1) * PuddleInterval;
    public const float CannonAfterUnlimited = LastPuddle + 2.990f;
    public static readonly float[] ExaflareLaneOffsets = [0f, 1.033f, 2.006f, 3.033f];
    public const float ExaflareFirstRelease = 12.001f;
    public const float ExaflareStepGap = 1.004f;
    public const float ExaflareFirstStep = 1.105f;

    // Wave Cannon: the proteans and the Wild Charge, from its cast.
    public const float FirstProtean = 3.04f;
    public const float SecondProtean = 5.04f;
    public const float WildCharge = 11.37f;
    // Cosmo Arrow, from its sequence's start; the strips go out 11.91s in, 2s apart.
    public const float SecondArrowDelay = 6.5f;
    public const float SecondCannonAfterCharge = SecondArrowDelay + 16.03f;

    public const float CosmoDiveHit = 8f;

    public TopP6Start Start { get; }
    public float CosmoMemory { get; } = float.NaN;
    public float FirstArrow { get; } = float.NaN;
    public float FirstDive { get; } = float.NaN;
    public float FirstUnlimited { get; } = float.NaN;
    public float FirstCannon { get; } = float.NaN;
    public float FirstCharge { get; } = float.NaN;
    public float SecondArrow { get; } = float.NaN;
    public float SecondCannon { get; } = float.NaN;
    public float SecondCharge { get; } = float.NaN;
    public float SecondUnlimited { get; } = float.NaN;
    public float SecondDive { get; } = float.NaN;
    public float CosmoMeteor { get; }
    public float FirstMagicNumber => CosmoMeteor + 35.349f;
    public float FirstMagicNumberStatus => CosmoMeteor + 42.283f;
    public float SecondMagicNumber => CosmoMeteor + 51.5f;
    public float SecondMagicNumberStatus => CosmoMeteor + 58.426f;
    public float RunMi => CosmoMeteor + 65.625f;
    public float End => CosmoMeteor + 82.5f;

    public bool HasOpening => Start == TopP6Start.Full;
    public bool HasFirstUnlimited => Start <= TopP6Start.FirstUnlimited;
    public bool HasSecondUnlimited => Start <= TopP6Start.SecondUnlimited;

    public TopP6Timeline(TopP6Start start)
    {
        Start = start;
        if (start == TopP6Start.Full)
        {
            CosmoMemory = 2f;
            FirstArrow = CosmoMemory + 12.5f;
            FirstDive = CosmoMemory + 29.592f;
            FirstUnlimited = CosmoMemory + 48.562f;
        }
        else if (start == TopP6Start.FirstUnlimited) FirstUnlimited = 1f;
        if (HasFirstUnlimited)
        {
            FirstCannon = FirstUnlimited + CannonAfterUnlimited;
            FirstCharge = FirstCannon + WildCharge;
            SecondArrow = FirstCharge + SecondArrowDelay;
            SecondCannon = FirstCharge + SecondCannonAfterCharge;
            SecondCharge = SecondCannon + WildCharge;
            SecondUnlimited = SecondCharge + 8.370f;
        }
        else if (start == TopP6Start.SecondUnlimited) SecondUnlimited = 1f;
        if (HasSecondUnlimited)
        {
            SecondDive = SecondUnlimited + 18.123f;
            CosmoMeteor = SecondUnlimited + 40.316f;
        }
        else CosmoMeteor = 1f;
    }

    // The autos after each block: (swing, hit).
    public static readonly (float Swing, float Hit)[] OpeningAutos = [(10.143f, 10.951f), (13.281f, 14.089f), (44.327f, 45.128f), (47.451f, 48.253f)];
    public static readonly (float Swing, float Hit)[] AfterChargeAutos = [(4.1f, 5.0f), (7.3f, 8.2f)];
    public static readonly (float Swing, float Hit)[] AfterSecondChargeAutos = [(4.116f, 4.923f), (7.251f, 8.057f)];
    public static readonly (float Swing, float Hit)[] AfterSecondDiveAutos = [(14.810f, 15.615f), (17.942f, 18.748f)];

    // Cosmo Meteor, from its cast.
    public const float MeteorAddsAppear = 4.969f;
    public const float MeteorPuddles = 5.014f;
    public static readonly float[] MeteorSpreads = [10.119f, 11.147f, 16.155f, 17.182f];
    public const float CasterLimitBreak = 7.746f;
    public const float RangedLimitBreak = 18.164f;
    public const float FlareMarkers = 20.087f;
    public const float FlaresGoOff = 28.186f;
    public const float MeteorVisual = 29.216f;
}
