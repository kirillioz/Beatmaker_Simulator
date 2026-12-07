using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Измеритель пиковой громкости мастера (Stereo VU Meter).
/// Считывает звук напрямую из AudioListener и анимирует полоски L и R.
/// </summary>
[DisallowMultipleComponent]
public class MasterVUMeters : MonoBehaviour
{
    private readonly float[] _audioBuffer = new float[64];

    [Header("Полоски каналов (Image Type = Filled)")]
    [SerializeField] private Image _leftMeter;
    [SerializeField] private Image _rightMeter;

    [Header("Настройки движения")]
    [Tooltip("Чувствительность индикатора")]
    [SerializeField] private float _sensitivity = 1.3f;
    [Tooltip("Скорость плавного падения полоски вниз")]
    [SerializeField] private float _fallSpeed = 2.5f;

    private float _currentLeftLevel = 0f;
    private float _currentRightLevel = 0f;

    private void Update()
    {
        // 1. Считываем звук: 0 = Левый канал, 1 = Правый канал
        float targetLeft = CalculateChannelPeak(0);
        float targetRight = CalculateChannelPeak(1);

        // 2. Левая полоска: мгновенный удар вверх, плавный спуск вниз
        if (targetLeft > _currentLeftLevel)
            _currentLeftLevel = targetLeft;
        else
            _currentLeftLevel = Mathf.MoveTowards(_currentLeftLevel, 0f, _fallSpeed * Time.unscaledDeltaTime);

        // 3. Правая полоска: мгновенный удар вверх, плавный спуск вниз
        if (targetRight > _currentRightLevel)
            _currentRightLevel = targetRight;
        else
            _currentRightLevel = Mathf.MoveTowards(_currentRightLevel, 0f, _fallSpeed * Time.unscaledDeltaTime);

        // 4. Применяем к UI (значение от 0 до 1)
        if (_leftMeter != null) _leftMeter.fillAmount = _currentLeftLevel;
        if (_rightMeter != null) _rightMeter.fillAmount = _currentRightLevel;
    }

    private float CalculateChannelPeak(int channel)
    {
        AudioListener.GetOutputData(_audioBuffer, channel);

        float maxSample = 0f;
        for (int i = 0; i < _audioBuffer.Length; i++)
        {
            float abs = Mathf.Abs(_audioBuffer[i]);
            if (abs > maxSample)
            {
                maxSample = abs;
            }
        }

        return Mathf.Clamp01(maxSample * _sensitivity);
    }

    private void OnDisable()
    {
        _currentLeftLevel = 0f;
        _currentRightLevel = 0f;
        if (_leftMeter != null) _leftMeter.fillAmount = 0f;
        if (_rightMeter != null) _rightMeter.fillAmount = 0f;
    }
}