using System;

public static class PitchMath
{
    public const float PI = 3.14159265358979323846f;

    public static int Min(int a, int b) => Math.Min(a, b);
    public static float Min(float a, float b) => Math.Min(a, b);

    public static int Max(int a, int b) => Math.Max(a, b);
    public static float Max(float a, float b) => Math.Max(a, b);

    public static float Abs(float value) => Math.Abs(value);

    public static int CeilToInt(float value) =>
        (int)Math.Ceiling(value);

    public static int FloorToInt(float value) =>
        (int)Math.Floor(value);

    public static int RoundToInt(float value) =>
        (int)Math.Round(value, MidpointRounding.ToEven);

    public static float Clamp(float value, float min, float max)
    {
        if (value < min) return min;
        if (value > max) return max;

        return value;
    }

    public static float Cos(float value) =>
        (float)Math.Cos(value);

    public static float Sin(float value) =>
        (float)Math.Sin(value);

    public static float Sqrt(float value) =>
        (float)Math.Sqrt(value);

    public static float Log(float value) =>
        (float)Math.Log(value);

    public static float Log(float value, float baseValue) =>
        (float)(Math.Log(value) / Math.Log(baseValue));

    public static float Pow(float value, float power) =>
        (float)Math.Pow(value, power);

    public static bool Approximately(float a, float b)
    {
        return Abs(b - a) <
               Max(0.000001f * Max(Abs(a), Abs(b)), float.Epsilon * 8f);
    }

    public static float GetCentsDifference(float frequencyA, float frequencyB)
    {
        if (frequencyA <= 0f || frequencyB <= 0f)
            return float.MaxValue;

        return Abs(
            1200f * Log(frequencyA / frequencyB, 2f)
        );
    }
}