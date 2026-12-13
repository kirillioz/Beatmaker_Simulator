public readonly struct PitchDetectionResult
{
    public bool Success { get; }
    public int Note { get; }
    public float FrequencyHz { get; }
    public string Method { get; }

    public PitchDetectionResult(
        bool success,
        int note,
        float frequencyHz,
        string method)
    {
        Success = success;
        Note = note;
        FrequencyHz = frequencyHz;
        Method = method;
    }

    public static PitchDetectionResult Failed =>
        new PitchDetectionResult(false, 60, 0f, "None");
}