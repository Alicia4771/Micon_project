using UnityEngine;

public enum AirplaneType
{
    Standard,
    Lightweight,
    Heavyweight
}

public readonly struct AirplanePerformance
{
    public int MaxHp { get; }
    public float MovementMultiplier { get; }

    public AirplanePerformance(int maxHp, float movementMultiplier)
    {
        MaxHp = maxHp;
        MovementMultiplier = movementMultiplier;
    }
}

/// <summary>選択した機体と性能をシーン間で保持する。</summary>
public static class AirplaneSelection
{
    public static AirplaneType SelectedType { get; private set; } =
        AirplaneType.Standard;

    // Domain Reloadを無効にしていても再生開始時に初期化する。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSelection()
    {
        SelectedType = AirplaneType.Standard;
    }

    public static void Select(AirplaneType type)
    {
        SelectedType = type;
    }

    public static AirplanePerformance GetSelectedPerformance()
    {
        return GetPerformance(SelectedType);
    }

    public static AirplanePerformance GetPerformance(AirplaneType type)
    {
        switch (type)
        {
            case AirplaneType.Lightweight:
                return new AirplanePerformance(700, 1.3f);
            case AirplaneType.Heavyweight:
                return new AirplanePerformance(1400, 0.8f);
            default:
                return new AirplanePerformance(1000, 1.0f);
        }
    }
}
