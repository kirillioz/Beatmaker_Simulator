using UnityEngine;
using TMPro;

public class StatusBarUI : MonoBehaviour
{
    [SerializeField] private HintDatabaseSO _database;
    [SerializeField] private TextMeshProUGUI _hintText;
    [SerializeField] private string _defaultText = "Ready";

    private void OnEnable()
    {
        UIHintBus.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        UIHintBus.Changed -= Refresh;
    }

    private void Refresh()
    {
        if (_hintText == null) return;
        string text = UIHintBus.CurrentText;
        if (UIHintBus.CurrentId != HintID.None && _database != null)
            text = _database.GetHint(UIHintBus.CurrentId);
        if (string.IsNullOrEmpty(text)) text = _defaultText;
        if (_hintText.text != text) _hintText.text = text;
    }
}
