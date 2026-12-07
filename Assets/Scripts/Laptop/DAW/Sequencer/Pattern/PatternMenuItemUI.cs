using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PatternMenuItemUI : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _text;

    public void Setup(int patternIndex, string patternName, Action<int> onSelect)
    {
        if (_text != null)
        {
            _text.text = $"{(patternIndex + 1):D2}: {patternName}";
        }

        if (_button != null)
        {
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(() => onSelect?.Invoke(patternIndex));
        }
    }
}
