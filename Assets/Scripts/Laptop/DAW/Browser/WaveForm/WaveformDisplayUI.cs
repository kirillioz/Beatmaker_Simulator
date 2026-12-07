using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WaveformDisplayUI : MonoBehaviour
{
    [SerializeField] private BrowserPlayingSample _playingSample;
    [SerializeField] private TextMeshProUGUI _WaveformText;
    [SerializeField] private RawImage _waveformImage;
    private Texture2D _waveformTexture;
    private float[] _audioData;

    private void Awake()
    {
        _waveformTexture = new Texture2D(256, 64);
        _waveformTexture.filterMode = FilterMode.Point;
        _waveformImage.texture = _waveformTexture;
        _WaveformText.text = "NO SAMPLE LOADED [--kHz / --BIT]";
        ClearWaveform();
    }

    private void OnEnable()
    {
        _playingSample.onClipLoaded += HandleClipLoaded;
    }

    private void OnDisable()
    {
        _playingSample.onClipLoaded -= HandleClipLoaded;
    }

    // Обрабатывать загруженный сигнал
    private void HandleClipLoaded(AudioClip clip)
    {
        if (clip == null)
        {
            _WaveformText.text = "NO SAMPLE LOADED \r\n[--kHz / --BIT]";
            ClearWaveform();
            return;
        }

        float frequency = clip.frequency / 1000f;
        string channels = clip.channels == 1 ? "MONO" : "STEREO";
        _WaveformText.text = $"[ {frequency:F1} kHz | {channels} | {clip.length:F2} s ]";

        int totalSamples = clip.samples * clip.channels;

        // Выделяем память под буфер
        if (_audioData == null || _audioData.Length != totalSamples)
        {
            _audioData = new float[totalSamples];
        }

        // Всегда проигрывать свежий звук в буфер
        clip.GetData(_audioData, 0);
        RenderWaveform(totalSamples);
    }

    private void RenderWaveform(int totalSamples)
    {
        Color bgColor = new Color(0.05f, 0.08f, 0.05f);
        Color waveColor = new Color(0.2f, 1f, 0.2f);

        for (int x = 0; x < 256; x++)
        {
            for (int y = 0; y < 64; y++)
            {
                _waveformTexture.SetPixel(x, y, bgColor);
            }
        }

        int step = totalSamples / 256;
        if (step <= 0) step = 1; // защита от деления на ноль, если звук супер-короткий

        int midY = 32; // середина по высоте

        for (int x = 0; x < 256; x++)
        {
            // Находим максимальную громкость в этой пачке чисел
            float maxVolume = 0f;
            for (int i = 0; i < step; i++)
            {
                int sampleIndex = (x * step) + i;
                if (sampleIndex < totalSamples)
                {
                    // Берем модуль громкости (Mathf.Abs), чтобы и +0.8 и -0.8 были одинаково высокими пиками
                    float volume = Mathf.Abs(_audioData[sampleIndex]);
                    if (volume > maxVolume) maxVolume = volume;
                }
            }

            // Считаем высоту столбика в пикселях (от 0 до 31)
            int height = (int)(maxVolume * 31);

            // Рисуем вертикальный столбик от середины вверх и вниз
            for (int y = midY - height; y <= midY + height; y++)
            {
                _waveformTexture.SetPixel(x, y, waveColor);
            }
        }

        // ПРИМЕНЯЕМ РИСУНОК (отправляем картинку на видеокарту)
        _waveformTexture.Apply();
    }

    private void ClearWaveform()
    {
        Color bgColor = new Color(0.05f, 0.08f, 0.05f); // темный CRT фон
        Color waveColor = new Color(0.2f, 1f, 0.2f);     // зеленый фосфор

        // 1. Заливаем весь экран темным
        for (int x = 0; x < 256; x++)
        {
            for (int y = 0; y < 64; y++)
            {
                _waveformTexture.SetPixel(x, y, bgColor);
            }

            // 2. Включаем атмосферу: рисуем тонкую зеленую линию тишины по центру (y = 32)
            _waveformTexture.SetPixel(x, 32, waveColor);
        }

        _waveformTexture.Apply();
    }
}
