using System.Collections.Generic;
using System.Threading;

public readonly struct SpectrumPitchEstimate
{
    public float Frequency { get; }
    public float Score { get; }
    public float FundamentalRatio { get; }

    public SpectrumPitchEstimate(
        float frequency,
        float score,
        float fundamentalRatio)
    {
        Frequency = frequency;
        Score = score;
        FundamentalRatio = fundamentalRatio;
    }
}

public class SpectrumPitchAggregator
{
    private const float MIN_SUPPORT_RATIO = 0.5f;
    private const float FREQUENCY_TOLERANCE_CENTS = 45f;

    public bool TryAggregate(
        List<SpectrumPitchEstimate> estimates,
        int totalWindowCount,
        out float selectedFrequency,
        out float averageScore,
        out float averageRatio,
        out int supportingWindows,
        out float supportRatio,
        CancellationToken cancellationToken = default)
    {
        selectedFrequency = 0f;
        averageScore = 0f;
        averageRatio = 0f;
        supportingWindows = 0;
        supportRatio = 0f;

        if (estimates == null ||
            estimates.Count == 0 ||
            totalWindowCount <= 0)
        {
            return false;
        }

        int bestGroupCount = 0;

        float bestAverageScore = 0f;
        float bestFrequency = 0f;
        float bestRatio = 0f;

        for (int seedIndex = 0;
             seedIndex < estimates.Count;
             seedIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            float seedFrequency = estimates[seedIndex].Frequency;

            int groupCount = 0;

            float scoreSum = 0f;
            float ratioSum = 0f;

            double weightedLogFrequency = 0.0;
            double totalWeight = 0.0;

            for (int i = 0; i < estimates.Count; i++)
            {
                SpectrumPitchEstimate current = estimates[i];

                float differenceCents = PitchMath.GetCentsDifference(
                    seedFrequency,
                    current.Frequency
                );

                if (differenceCents > FREQUENCY_TOLERANCE_CENTS)
                    continue;

                float score = PitchMath.Max(
                    0.001f,
                    current.Score
                );

                groupCount++;

                scoreSum += score;
                ratioSum += current.FundamentalRatio;

                weightedLogFrequency +=
                    PitchMath.Log(current.Frequency, 2f) * score;

                totalWeight += score;
            }

            if (groupCount == 0 || totalWeight <= 0.0)
                continue;

            float currentAverageScore =
                scoreSum / groupCount;

            float aggregatedFrequency = PitchMath.Pow(
                2f,
                (float)(weightedLogFrequency / totalWeight)
            );

            float currentRatio =
                ratioSum / groupCount;

            bool isBetter =
                groupCount > bestGroupCount ||
                (groupCount == bestGroupCount &&
                 currentAverageScore > bestAverageScore);

            if (isBetter)
            {
                bestGroupCount = groupCount;
                bestAverageScore = currentAverageScore;
                bestFrequency = aggregatedFrequency;
                bestRatio = currentRatio;
            }
        }

        if (bestGroupCount == 0)
            return false;

        int requiredSupport = PitchMath.Max(
            1,
            PitchMath.CeilToInt(
                totalWindowCount * MIN_SUPPORT_RATIO
            )
        );

        if (bestGroupCount < requiredSupport)
            return false;

        selectedFrequency = bestFrequency;
        averageScore = bestAverageScore;
        averageRatio = bestRatio;
        supportingWindows = bestGroupCount;

        supportRatio =
            bestGroupCount / (float)totalWindowCount;

        return true;
    }
}