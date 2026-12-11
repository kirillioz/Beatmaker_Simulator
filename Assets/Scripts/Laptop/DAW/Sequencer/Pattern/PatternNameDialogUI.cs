using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PatternNameDialogUI : MonoBehaviour
{
    [SerializeField] private TMP_InputField _inputField;
    [SerializeField] private Button _okButton;
    [SerializeField] private Button _cancelButton;

    // Сюда мы сохраняем метод, который надо вызвать при подтверждении
    private Action<string> _onConfirmCallback;

    private void OnEnable()
    {
        if (_okButton != null) _okButton.onClick.AddListener(OnConfirmClicked);
        if (_cancelButton != null) _cancelButton.onClick.AddListener(OnCanceledClicked);
    }

    private void OnDisable()
    {
        if (_okButton != null) _okButton.onClick.RemoveListener(OnConfirmClicked);
        if (_cancelButton != null) _cancelButton.onClick.RemoveListener(OnCanceledClicked);
    }

    /// <summary>
    /// Открыть диалог. 
    /// Параметр onConfirm — это инструкция (метод), что делать с введенным текстом.
    /// </summary>
    public void OpenDialog(Action<string> onConfirm, string defaultText = "")
    {
        _onConfirmCallback = onConfirm;

        gameObject.SetActive(true);

        if (_inputField != null)
        {
            _inputField.text = defaultText;
            _inputField.Select();
            _inputField.ActivateInputField();
        }
    }

    public void CloseDialog()
    {
        _onConfirmCallback = null;
        gameObject.SetActive(false);
    }

    private void OnConfirmClicked()
    {
        string enteredText = _inputField != null ? _inputField.text.Trim() : "";

        // Если поле оставили пустым — подставляем дефолтное имя
        if (string.IsNullOrWhiteSpace(enteredText))
        {
            enteredText = "NEW PATTERN";
        }

        // Вызываем переданную инструкцию и отдаем введенное имя
        _onConfirmCallback?.Invoke(enteredText);

        CloseDialog();
    }

    private void OnCanceledClicked()
    {
        CloseDialog();
    }
}