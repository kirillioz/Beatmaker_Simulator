public readonly struct PitchCandidate
{
    public float FrequencyHz { get; }
    public float Lag { get; }
    public float Cmnd { get; }
    public int WindowStartSample { get; }

    public PitchCandidate(
        float frequencyHz,
        float lag,
        float cmnd,
        int windowStartSample)
    {
        FrequencyHz = frequencyHz;
        Lag = lag;
        Cmnd = cmnd;
        WindowStartSample = windowStartSample;
    }
}