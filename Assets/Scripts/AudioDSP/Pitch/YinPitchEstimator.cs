using System.Threading;
using Mathf = PitchMath;

public class YinPitchEstimator
{
    private const int COMPARISON_SIZE = 8192;

    private const int MIN_PITCH_FREQUENCY = 25;
    private const int MAX_PITCH_FREQUENCY = 1000;

    public const float YIN_THRESHOLD = 0.16f;

    private float[] _differenceBuffer = new float[8192];

    public int AnalyzeWindow(
        float[] monoSamples,
        int sampleRate,
        int windowStartSample,
        PitchCandidate[] candidates,
        CancellationToken cancellationToken = default)
    {
        if (monoSamples == null ||
            candidates == null ||
            candidates.Length == 0 ||
            sampleRate <= 0 ||
            monoSamples.Length < 4)
        {
            return 0;
        }

        cancellationToken.ThrowIfCancellationRequested();

        int comparisonSize = Mathf.Min(
            COMPARISON_SIZE,
            monoSamples.Length / 2
        );

        int minLag = Mathf.Max(
            2,
            Mathf.CeilToInt(
                sampleRate / (float)MAX_PITCH_FREQUENCY
            )
        );

        int maxLag = Mathf.Min(
            Mathf.FloorToInt(
                sampleRate / (float)MIN_PITCH_FREQUENCY
            ),
            monoSamples.Length - comparisonSize - 1
        );

        if (maxLag <= minLag + 1)
            return 0;

        if (_differenceBuffer.Length <= maxLag)
        {
            _differenceBuffer = new float[maxLag + 1];
        }

        // 1. Difference Function.

        for (int lag = 1; lag <= maxLag; lag++)
        {
            if ((lag & 15) == 0)
                cancellationToken.ThrowIfCancellationRequested();

            double difference = 0.0;

            for (int i = 0; i < comparisonSize; i++)
            {
                float delta =
                    monoSamples[i] -
                    monoSamples[i + lag];

                difference += delta * delta;
            }

            _differenceBuffer[lag] = (float)difference;
        }

        // 2. Cumulative Mean Normalized Difference.

        double cumulativeDifference = 0.0;

        for (int lag = 1; lag <= maxLag; lag++)
        {
            if ((lag & 31) == 0)
                cancellationToken.ThrowIfCancellationRequested();

            float currentDifference =
                _differenceBuffer[lag];

            cumulativeDifference += currentDifference;

            if (cumulativeDifference <= 0.000000000001)
            {
                _differenceBuffer[lag] = 1f;
                continue;
            }

            _differenceBuffer[lag] =
                (float)(
                    currentDifference * lag /
                    cumulativeDifference
                );
        }

        // 3. Поиск локальных минимумов.

        int candidateCount = 0;

        for (int lag = minLag + 1; lag < maxLag; lag++)
        {
            if ((lag & 31) == 0)
                cancellationToken.ThrowIfCancellationRequested();

            float previous = _differenceBuffer[lag - 1];
            float current = _differenceBuffer[lag];
            float next = _differenceBuffer[lag + 1];

            if (current > previous || current >= next)
                continue;

            if (current < 0f ||
                float.IsNaN(current) ||
                float.IsInfinity(current))
            {
                continue;
            }

            float refinedLag = RefineLag(
                lag,
                minLag,
                maxLag
            );

            if (refinedLag <= 0f)
                continue;

            float frequency =
                sampleRate / refinedLag;

            if (frequency <= 0f ||
                float.IsNaN(frequency) ||
                float.IsInfinity(frequency))
            {
                continue;
            }

            PitchCandidate candidate = new PitchCandidate(
                frequency,
                refinedLag,
                current,
                windowStartSample
            );

            InsertCandidate(
                candidates,
                ref candidateCount,
                candidate
            );
        }

        return candidateCount;
    }

    private float RefineLag(
        int lag,
        int minLag,
        int maxLag)
    {
        if (lag <= minLag || lag >= maxLag)
            return lag;

        float previous = _differenceBuffer[lag - 1];
        float current = _differenceBuffer[lag];
        float next = _differenceBuffer[lag + 1];

        float denominator =
            previous - 2f * current + next;

        if (Mathf.Abs(denominator) < 0.000001f)
            return lag;

        float offset =
            0.5f * (previous - next) / denominator;

        return lag + Mathf.Clamp(offset, -0.5f, 0.5f);
    }

    private void InsertCandidate(
        PitchCandidate[] candidates,
        ref int candidateCount,
        PitchCandidate candidate)
    {
        int insertIndex = 0;

        while (
            insertIndex < candidateCount &&
            candidates[insertIndex].Cmnd <= candidate.Cmnd)
        {
            insertIndex++;
        }

        if (insertIndex >= candidates.Length)
            return;

        int lastIndex = Mathf.Min(
            candidateCount,
            candidates.Length - 1
        );

        for (int i = lastIndex; i > insertIndex; i--)
        {
            candidates[i] = candidates[i - 1];
        }

        candidates[insertIndex] = candidate;

        if (candidateCount < candidates.Length)
            candidateCount++;
    }
}