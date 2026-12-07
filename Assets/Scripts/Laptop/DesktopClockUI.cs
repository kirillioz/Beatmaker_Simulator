using UnityEngine;
using TMPro;

public class DesktopClockUI : MonoBehaviour
{
    private TextMeshProUGUI _clockText;

    // Кэш предыдущего значения времени
    private int _lastHour = -1;
    private int _lastMinute = -1;

    private void Awake()
    {
        _clockText = GetComponent<TextMeshProUGUI>();
    }

    private void Update()
    {
        if (GameTimeManager.Instance == null) return;

        int h = (int)GameTimeManager.Instance.currentHour;
        int m = (int)GameTimeManager.Instance.currentMinute;

        // 🛡️ Защита от мусора: если время то же самое — выходим!
        // В 99.9% кадров метод завершится прямо тут (0 байт аллокаций!)
        if (h == _lastHour && m == _lastMinute) return;

        _lastHour = h;
        _lastMinute = m;

        // 🚀 Секретное оружие TextMeshPro: SetText умеет форматировать числа без создания строк!
        _clockText.SetText("{0:00}:{1:00}", h, m);
    }
}