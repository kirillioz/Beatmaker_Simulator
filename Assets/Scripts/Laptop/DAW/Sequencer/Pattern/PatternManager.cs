using System;
using System.Collections.Generic;
using UnityEngine;

public class PatternManager : MonoBehaviour
{
    // Безопасный синглтон: защитит тебя от случайных дубликатов на сцене
    public static PatternManager Instance { get; private set; }

    // Событие: сменился АКТИВНЫЙ паттерн (UI должен переключить экран)
    public event Action<PatternData> OnPatternSelected;

    // Событие: список паттернов пополнился (нужно добавить плашку в список паттернов)
    public event Action<PatternData> OnPatternCreated;

    public event Action<int> OnStepCountChanged;

    private readonly List<PatternData> _patterns = new List<PatternData>();
    private int _currentPatternIndex = -1;

    // Свойство: быстрый доступ к текущему активному паттерну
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
        // Если такой менеджер уже есть на сцене - уничтожаем дубликат
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Создаем стартовый паттерн по умолчанию
        CreatePattern("PATTERN 1");
    }

    // Получить список всех существующих паттернов (только для чтения, чтобы никто случайно не очистил список)
    public IReadOnlyList<PatternData> GetAllPatterns() => _patterns;

    // Выбрать конкретный паттерн по индексу
    public void SelectPattern(int index)
    {
        if (index < 0 || index >= _patterns.Count) return;
        if (_currentPatternIndex == index) return; // Он уже и так выбран! Зачем тратить ресурсы на перерисовку?

        _currentPatternIndex = index;
        OnPatternSelected?.Invoke(CurrentPattern);
    }

    // Создать новый пустой паттерн и сразу переключиться на него
    public PatternData CreatePattern(string name)
    {
        PatternData newPattern = new PatternData(name);
        _patterns.Add(newPattern);

        OnPatternCreated?.Invoke(newPattern);

        // Автоматически выбираем только что созданный паттерн
        SelectPattern(_patterns.Count - 1);

        return newPattern;
    }

    public void ChangeCurrentPatternStepCount(int delta)
    {
        PatternData pattern = CurrentPattern;

        if (pattern == null || delta == 0)
            return;

        int previousCount = pattern.StepCount;

        pattern.SetStepCount(previousCount + delta);

        if (pattern.StepCount == previousCount)
            return;

        OnStepCountChanged?.Invoke(pattern.StepCount);
    }
}