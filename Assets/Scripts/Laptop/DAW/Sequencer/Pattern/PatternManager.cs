using System;
using System.Collections.Generic;
using UnityEngine;

public class PatternManager : MonoBehaviour
{
    public static PatternManager Instance { get; private set; }

    public event Action<PatternData> OnPatternSelected;
    public event Action<PatternData> OnPatternCreated;
    public event Action<int> OnStepCountChanged;

    private readonly List<PatternData> _patterns = new List<PatternData>();
    private int _currentPatternIndex = -1;

    public PatternData CurrentPattern
    {
        get
        {
            if (_currentPatternIndex >= 0 && _currentPatternIndex < _patterns.Count)
                return _patterns[_currentPatternIndex];

            return null;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        CreatePattern("PATTERN 1");
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public IReadOnlyList<PatternData> GetAllPatterns() => _patterns;

    public void SelectPattern(int index)
    {
        if (index < 0 || index >= _patterns.Count) return;
        if (_currentPatternIndex == index) return;

        _currentPatternIndex = index;
        OnPatternSelected?.Invoke(CurrentPattern);
    }

    public PatternData CreatePattern(string name)
    {
        // Новый паттерн сразу получает структуру всех уже существующих дорожек.
        int currentTrackCount = TrackManager.Instance != null
            ? TrackManager.Instance.Tracks.Count
            : 0;

        PatternData newPattern = new PatternData(name, currentTrackCount);
        _patterns.Add(newPattern);

        OnPatternCreated?.Invoke(newPattern);
        SelectPattern(_patterns.Count - 1);

        return newPattern;
    }

    /// <summary>
    /// Вставляет пустую запись дорожки во все паттерны.
    /// Так структура дорожек остаётся одинаковой при переключении паттернов.
    /// </summary>
    public bool InsertTrackAt(int trackIndex)
    {
        if (_patterns.Count == 0 || trackIndex < 0) return false;

        // Сначала проверяем все паттерны, чтобы не изменить только часть списка.
        for (int i = 0; i < _patterns.Count; i++)
        {
            if (trackIndex > _patterns[i].TrackCount)
                return false;
        }

        for (int i = 0; i < _patterns.Count; i++)
        {
            if (!_patterns[i].InsertTrack(trackIndex))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Удаляет запись дорожки из всех паттернов.
    /// </summary>
    public bool DeleteTrackAt(int trackIndex)
    {
        if (_patterns.Count == 0 || trackIndex < 0) return false;

        // Сначала проверяем все паттерны, чтобы не получить разные структуры.
        for (int i = 0; i < _patterns.Count; i++)
        {
            if (trackIndex >= _patterns[i].TrackCount)
                return false;
        }

        for (int i = 0; i < _patterns.Count; i++)
        {
            if (!_patterns[i].DeleteTrack(trackIndex))
                return false;
        }

        return true;
    }

    public void ChangeCurrentPatternStepCount(int delta)
    {
        PatternData pattern = CurrentPattern;
        if (pattern == null || delta == 0) return;

        int previousCount = pattern.StepCount;
        pattern.SetStepCount(previousCount + delta);

        if (pattern.StepCount == previousCount) return;

        OnStepCountChanged?.Invoke(pattern.StepCount);
    }
}
