public static class PitchResultSelector
{
    private const float METHOD_AGREEMENT_TOLERANCE_CENTS = 50f;
    private const float OCTAVE_TOLERANCE_CENTS = 50f;
    private const float MIN_YIN_SUPPORT_RATIO = 0.5f;

    public static PitchDetectionResult Select(
        bool yinSuccess,
        float yinFrequency,
        float yinAverageCmnd,
        int yinSupportingWindows,

        bool spectrumSuccess,
        float spectrumFrequency,

        int analyzedWindowCount)
    {
        if (analyzedWindowCount <= 0)
            return PitchDetectionResult.Failed;

        if (!yinSuccess && !spectrumSuccess)
            return PitchDetectionResult.Failed;

        float selectedFrequency;
        string method;

        // Оба алгоритма нашли частоту.

        if (yinSuccess && spectrumSuccess)
        {
            float differenceCents =
                PitchMath.GetCentsDifference(
                    yinFrequency,
                    spectrumFrequency
                );

            // Согласие алгоритмов.

            if (differenceCents <= METHOD_AGREEMENT_TOLERANCE_CENTS)
            {
                selectedFrequency = PitchMath.Sqrt(
                    yinFrequency * spectrumFrequency
                );

                method = "YIN + FFT";
            }
            else
            {
                // Проверяем ошибку FFT на одну октаву вверх.

                float octaveError = PitchMath.GetCentsDifference(
                    spectrumFrequency,
                    yinFrequency * 2f
                );

                bool fftIsOneOctaveAboveYin =
                    spectrumFrequency > yinFrequency &&
                    octaveError <= OCTAVE_TOLERANCE_CENTS;

                int requiredYinSupport = PitchMath.Max(
                    1,
                    PitchMath.CeilToInt(
                        analyzedWindowCount * MIN_YIN_SUPPORT_RATIO
                    )
                );

                bool yinHasStrongSupport =
                    yinAverageCmnd <= YinPitchEstimator.YIN_THRESHOLD &&
                    yinSupportingWindows >= requiredYinSupport;

                if (fftIsOneOctaveAboveYin && yinHasStrongSupport)
                {
                    selectedFrequency = yinFrequency;

                    method = "YIN (Octave Ambiguity Resolved)";
                }
                else
                {
                    // Не угадываем при необъяснимом конфликте.

                    return PitchDetectionResult.Failed;
                }
            }
        }
        else if (yinSuccess)
        {
            selectedFrequency = yinFrequency;
            method = "YIN";
        }
        else
        {
            selectedFrequency = spectrumFrequency;
            method = "FFT fallback";
        }

        if (selectedFrequency <= 0f ||
            float.IsNaN(selectedFrequency) ||
            float.IsInfinity(selectedFrequency))
        {
            return PitchDetectionResult.Failed;
        }

        // Частота -> MIDI.

        float midiNoteValue =
            69f + 12f * PitchMath.Log(
                selectedFrequency / 440f,
                2f
            );

        int note = (int)System.Math.Round(
            midiNoteValue,
            System.MidpointRounding.ToEven
        );

        note = System.Math.Max(
            0,
            System.Math.Min(127, note)
        );

        return new PitchDetectionResult(
            true,
            note,
            selectedFrequency,
            method
        );
    }
}