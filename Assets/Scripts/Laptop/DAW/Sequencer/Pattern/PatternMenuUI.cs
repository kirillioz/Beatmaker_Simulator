using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PatternMenuUI : MonoBehaviour
{
    [Header("Ссылки на компоненты")]
    [SerializeField] private Button _btnNewPattern;
    [SerializeField] private PatternNameDialogUI _nameDialog;
    [SerializeField] private PatternManager _manager;

    [Header("Настройки списка")]
    [SerializeField] private PatternMenuItemUI _itemPrefab; // Префаб одной строчки
    [SerializeField] private Transform _container;          // Папка (Content), куда спавнить строчки
    [SerializeField] private ScrollRect _scrollRect;        // Скролл
    [SerializeField] private LayoutElement _layoutElement;  // Ограничитель высоты окна

    [Header("Параметры верстки (крути в Инспекторе)")]
    [Tooltip("Сколько кнопок влезает в меню до того, как включится скролл")]
    [SerializeField] private int _maxVisibleItems = 4;
    [Tooltip("Высота одной кнопки в пикселях")]
    [SerializeField] private float _itemHeight = 22f;
    [Tooltip("Зазор между кнопками (должен совпадать со Spacing в VerticalLayoutGroup)")]
    [SerializeField] private float _itemSpacing = 2f;

    // Список созданных сейчас строчек
    private readonly List<PatternMenuItemUI> _spawnedItems = new();

    private void OnEnable()
    {
        if (_btnNewPattern != null)
            _btnNewPattern.onClick.AddListener(OnNewPatternClicked);
    }

    private void OnDisable()
    {
        if (_btnNewPattern != null)
            _btnNewPattern.onClick.RemoveListener(OnNewPatternClicked);
    }

    // 1. Открыть / Закрыть меню
    public void OpenMenu()
    {
        RebuildMenu();
        gameObject.SetActive(true);
    }

    public void CloseMenu()
    {
        gameObject.SetActive(false);
    }

    public void ToggleMenu()
    {
        if (gameObject.activeSelf) CloseMenu();
        else OpenMenu();
    }

    // 2. Кликнули «Создать новый паттерн»
    private void OnNewPatternClicked()
    {
        CloseMenu();

        _nameDialog.OpenDialog(newName =>
        {
            _manager.CreatePattern(newName);
        });
    }

    // 3. Кликнули на один из паттернов в списке
    private void OnPatternSelected(int index)
    {
        _manager.SelectPattern(index);
        CloseMenu();
    }

    // 4. Отрисовка списка кнопок
    private void RebuildMenu()
    {
        // А. Удаляем старые кнопки из списка
        foreach (var item in _spawnedItems)
        {
            Destroy(item.gameObject);
        }
        _spawnedItems.Clear();

        // Б. Берем все паттерны и создаем под каждый новую плашку
        var patterns = _manager.GetAllPatterns();
        for (int i = 0; i < patterns.Count; i++)
        {
            var item = Instantiate(_itemPrefab, _container);
            item.Setup(i, patterns[i].Name, OnPatternSelected);
            _spawnedItems.Add(item);
        }

        // В. Динамический расчет высоты по настройкам из Инспектора
        int visibleCount = Mathf.Min(patterns.Count, _maxVisibleItems);
        if (_layoutElement != null)
        {
            // Количество зазоров строго на 1 меньше количества видимых кнопок
            int gapsCount = Mathf.Max(0, visibleCount - 1);
            _layoutElement.preferredHeight = (visibleCount * _itemHeight) + (gapsCount * _itemSpacing);
        }

        // Включаем скролл, только когда паттернов строго БОЛЬШЕ, чем лимит
        if (_scrollRect != null)
        {
            _scrollRect.vertical = patterns.Count > _maxVisibleItems;
        }
    }
}