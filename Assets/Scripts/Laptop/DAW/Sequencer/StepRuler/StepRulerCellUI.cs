using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Представляет одно деление (ячейку) на таймлайн-линейке секвенсора.
/// Отвечает исключительно за отображение засечки и номера долей (SRP).
/// </summary>
public class StepRulerCellUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("UI Elements")]
    [SerializeField] private TextMeshProUGUI _text;
    [SerializeField] private RectTransform _tickRect;

    [Header("Visual Settings")]
    [SerializeField] private float _beatTickHeight = 8f; // Засечка на сильную долю (1, 2, 3...)
    [SerializeField] private float _stepTickHeight = 4f; // Обычная засечка между долями

    private int _index;
    private Action<int> _onClickedCallback;

    /// <summary>
    /// Инициализация ячейки деления линейки.
    /// </summary>
    /// <param name="index">Индекс шага (0, 1, 2...)</param>
    /// <param name="onClickedCallback">Действие при клике (перемотка)</param>
    public void Setup(int index, Action<int> onClickedCallback = null)
    {
        _index = index;
        _onClickedCallback = onClickedCallback;

        // Является ли шаг началом доли (каждые 4 шага: 0, 4, 8, 12...)
        bool isBeat = (_index % 4 == 0);

        if (isBeat)
        {
            int beatNumber = (_index / 4) + 1;

            if (_text != null)
            {
                _text.gameObject.SetActive(true); // ОБЯЗАТЕЛЬНО включаем обратно!
                _text.text = beatNumber.ToString();
            }

            SetTickHeight(_beatTickHeight);
        }
        else
        {
            if (_text != null)
            {
                _text.gameObject.SetActive(false);
            }

            SetTickHeight(_stepTickHeight);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            _onClickedCallback?.Invoke(_index);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_onClickedCallback != null)
            UIHintBus.ShowHint(this, "Клик — перейти к этому шагу");
    }

    public void OnPointerExit(PointerEventData eventData) => UIHintBus.ClearHint(this);
    private void OnDisable() => UIHintBus.ClearHint(this);

    private void SetTickHeight(float height)
    {
        if (_tickRect != null)
        {
            _tickRect.sizeDelta = new Vector2(_tickRect.sizeDelta.x, height);
        }
    }
}
