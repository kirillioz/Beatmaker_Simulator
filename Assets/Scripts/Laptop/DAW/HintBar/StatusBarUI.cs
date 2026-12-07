using UnityEngine;
using TMPro;

public class StatusBarUI : MonoBehaviour
{
    [SerializeField] private HintDatabaseSO _database;
    [SerializeField] private TextMeshProUGUI _hintText;
    [SerializeField] private string _defaultText = "Ready";

    private void Start()
    {
        ResetHint(); 
    }

    private void OnEnable()
    {
        UIHintBus.OnHintIdShown += OnHintIdReseived;
        UIHintBus.OnHintShown += OnCustomHintReseived;
        UIHintBus.OnHintCleared += ResetHint;
    }

    private void OnDisable()
    {
        UIHintBus.OnHintIdShown -= OnHintIdReseived;
        UIHintBus.OnHintShown -= OnCustomHintReseived;
        UIHintBus.OnHintCleared -= ResetHint;
    }

    private void OnHintIdReseived(HintID id)
    {
        _hintText.text = _database.GetHint(id);
    }

    private void OnCustomHintReseived(string text)
    {
        _hintText.text = text;
    }

    private void ResetHint()
    {
        _hintText.text = _defaultText;
    }
}
