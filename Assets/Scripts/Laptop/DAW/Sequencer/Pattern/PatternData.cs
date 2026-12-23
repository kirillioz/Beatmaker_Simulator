using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PatternData
{
    public const int MIN_STEPS = 4;
    public const int MAX_STEPS = 64;
    public const int DEFAULT_STEPS = 16;

    public const int TICKS_PER_BEAT = 960;
    public const int TICKS_PER_STEP = TICKS_PER_BEAT / 4;

    public const int MIN_SWING_PERCENT = 50;
    public const int MAX_SWING_PERCENT = 75;
    public const int DEFAULT_SWING_PERCENT = 50;

    [SerializeField] private int _swingPercent = DEFAULT_SWING_PERCENT;

    private readonly List<PatternTrackData> _tracks;

    public int SwingPercent => _swingPercent;
    public string Name { get; set; }
    public int StepCount { get; private set; }
    public int TrackCount => _tracks.Count;
    public int TotalTicks => StepCount * TICKS_PER_STEP;

    // trackCount — количество реально существующих дорожек,
    // а не размер заранее подготовленного пула GameObject.
    public PatternData(string name, int trackCount = 0, int defaultSteps = DEFAULT_STEPS)
    {
        Name = name;
        StepCount = Mathf.Clamp(defaultSteps, MIN_STEPS, MAX_STEPS);

        int safeTrackCount = Mathf.Max(0, trackCount);
        _tracks = new List<PatternTrackData>(safeTrackCount);

        for (int i = 0; i < safeTrackCount; i++)
        {
            _tracks.Add(new PatternTrackData());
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
        StepCount = Mathf.Clamp(newCount, MIN_STEPS, MAX_STEPS);
    }

    public void ClearTrackSteps(int trackIndex)
    {
        if (!IsValidTrackIndex(trackIndex)) return;

        PatternTrackData trackData = _tracks[trackIndex];
        Array.Clear(trackData.steps, 0, trackData.steps.Length);
        trackData.ClearAllNotes();
        trackData.SetMatrixMode(false);
    }

    /// <summary>
    /// Удаляет дорожку и её данные. Индексы следующих дорожек сдвигаются влево.
    /// </summary>
    public bool DeleteTrack(int trackIndex)
    {
        if (!IsValidTrackIndex(trackIndex)) return false;

        _tracks.RemoveAt(trackIndex);
        return true;
    }

    /// <summary>
    /// Вставляет новую пустую дорожку. Индексы следующих дорожек сдвигаются вправо.
    /// Допустим индекс от 0 до TrackCount включительно.
    /// </summary>
    public bool InsertTrack(int trackIndex)
    {
        if (trackIndex < 0 || trackIndex > _tracks.Count) return false;

        _tracks.Insert(trackIndex, new PatternTrackData());
        return true;
    }

    public PatternTrackData GetTrack(int trackIndex)
    {
        if (!IsValidTrackIndex(trackIndex)) return null;

        return _tracks[trackIndex];
    }

    public void SetSwingPercent(int percent)
    {
        _swingPercent = Mathf.Clamp(percent, MIN_SWING_PERCENT, MAX_SWING_PERCENT);
    }

    private bool IsValidCoordinate(int trackIndex, int stepIndex)
    {
        return IsValidTrackIndex(trackIndex) &&
               stepIndex >= 0 && stepIndex < MAX_STEPS;
    }

    private bool IsValidTrackIndex(int trackIndex)
    {
        return trackIndex >= 0 && trackIndex < _tracks.Count;
    }
}
