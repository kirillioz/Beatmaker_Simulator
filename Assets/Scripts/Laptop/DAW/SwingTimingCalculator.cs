
using System;

public static class SwingTimingCalculator
{
    public static double GetIntervalToNextStep(
        int currentGridStep,
        int totalGridSteps,
        double straightStepDuration,
        int swingPercent)
    {
        if (totalGridSteps <= 0)
            throw new ArgumentOutOfRangeException(nameof(totalGridSteps));

        if (currentGridStep < 0 || currentGridStep >= totalGridSteps)
            throw new ArgumentOutOfRangeException(nameof(currentGridStep));

        if (straightStepDuration <= 0)
            throw new ArgumentOutOfRangeException(nameof(straightStepDuration));

        if (swingPercent < 50 || swingPercent > 75)
            throw new ArgumentOutOfRangeException(nameof(swingPercent));

        // Обычные интервалы между шестнадцатыми
        double straightDuration = straightStepDuration;

        // Swing применяется к паре интервалов
        // перед второй восьмой и после неё
        bool isLongInterval = currentGridStep % 4 == 1;
        bool isShortInterval = currentGridStep % 4 == 2;

        if (isLongInterval)
            return straightDuration * 2.0 * (swingPercent / 100.0);

        if (isShortInterval)
            return straightDuration * 2.0 * (1.0 - swingPercent / 100.0);

        return straightDuration;
    }
}
