using System;
using UnityEngine;

[System.Serializable]
public class PatternData
{
    public const int MIN_STEPS = 4;
    public const int MAX_STEPS = 64;
    public const int DEFAULT_STEPS = 16;
    // поля для логики с триолями и секстолями, чтобы не было бесконечных дробей
    public const int TICKS_PER_BEAT = 960;
    public const int TICKS_PER_STEP = TICKS_PER_BEAT / 4; // 240

    public const int MIN_SWING_PERCENT = 50;
    public const int MAX_SWING_PERCENT = 75;
    public const int DEFAULT_SWING_PERCENT = 50;

    [SerializeField] private int _swingPercent = DEFAULT_SWING_PERCENT;
    public int SwingPercent => _swingPercent;

    public string Name { get; set; }
    public int StepCount { get; private set; }

    private PatternTrackData[] _tracks;

    public int TrackCount => _tracks.Length;
    public int TotalTicks => StepCount * TICKS_PER_STEP;

    public PatternData(string name, int trackCount = 16, int defaultSteps = DEFAULT_STEPS)
    {
        Name = name;
        StepCount = Math.Clamp(defaultSteps, MIN_STEPS, MAX_STEPS);

        _tracks = new PatternTrackData[trackCount];
        for (int i = 0; i < trackCount; i++)
        {
            _tracks[i] = new PatternTrackData();
        }
    }

    public void SetStep(int trackIndex, int stepIndex, bool state)
    {
        if (!IsValidCoordinate(trackIndex, stepIndex)) return;
        _tracks[trackIndex].steps[stepIndex] = state;
    }

    public bool GetStep(int trackIndex, int stepIndex)
    {
        if (!IsValidCoordinate(trackIndex, stepIndex)) return false;
        return _tracks[trackIndex].steps[stepIndex];
    }

    public void SetStepCount(int newCount)
    {
        StepCount = Math.Clamp(newCount, MIN_STEPS, MAX_STEPS);
    }

    public void ClearTrackSteps(int trackIndex)
    {
        if (trackIndex < 0 || trackIndex >= _tracks.Length) return;

        // Очистка массива на уровне процессора моментально
        System.Array.Clear(_tracks[trackIndex].steps, 0, _tracks[trackIndex].steps.Length);
        _tracks[trackIndex].ClearAllNotes();
    }

    public void DeleteTrack(int trackIndex)
    {
        if (trackIndex < 0 || trackIndex >= _tracks.Length) return;

        for (int i = trackIndex; i < _tracks.Length - 1; i++)
        {
            _tracks[i] = _tracks[i + 1];
        }

        // На самое последнее освободившееся место кладем новую чистую дорожку
        _tracks[_tracks.Length - 1] = new PatternTrackData();
    }

    public void InsertTrack(int trackIndex)
    {
        if (trackIndex < 0 || trackIndex > _tracks.Length) return;

        // Сдвигаем все дорожки вправо (вниз), освобождая место под новую
        for (int i = _tracks.Length - 1; i > trackIndex; i--)
        {
            _tracks[i] = _tracks[i - 1];
        }

        _tracks[trackIndex] = new PatternTrackData();
    }

    private bool IsValidCoordinate(int trackIndex, int stepIndex)
    {
        // Проверяем физические границы массива шагов (0..64)
        return trackIndex >= 0 && trackIndex < _tracks.Length &&
               stepIndex >= 0 && stepIndex < MAX_STEPS;
    }

    public PatternTrackData GetTrack(int trackIndex)
    {
        if (trackIndex < 0 || trackIndex >= _tracks.Length) return null;

        else return _tracks[trackIndex];
    }

    public void SetSwingPercent(int percent)
    {
        _swingPercent = Mathf.Clamp(percent, MIN_SWING_PERCENT, MAX_SWING_PERCENT);
    }
}

