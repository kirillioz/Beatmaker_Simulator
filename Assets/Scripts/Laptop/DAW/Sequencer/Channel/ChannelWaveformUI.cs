using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;


public class ChannelWaveformUI : MonoBehaviour, IPointerClickHandler
{
    private const int Height = 154;
    private const int Width = 488;
    private AudioClip _cachedClip;
    private float[] _columnPeaks = new float[Width];

    [SerializeField] private RawImage _waveformImage;
    private float[] _audioData;
    private Texture2D _texture;

    private Color32 activeWaveColor = new Color32(51, 255, 51, 255); // Яркий зеленый фосфор
    private Color32 unactiveWaveColor = new Color32(20, 70, 20, 180);   // Тусклый зеленый (для отрезанного звука)

    // размеры окна
    private Color32[] _pixels;

    public event Action OnWaveformClicked;

    private void Awake()
    {
        _pixels = new Color32[Height * Width];
        _texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
        _texture.filterMode = FilterMode.Point;
        _texture.wrapMode = TextureWrapMode.Clamp;

        if (_waveformImage != null)
        {
            _waveformImage.texture = _texture;
        }
    }

    public void Clear()
    {
        _cachedClip = null;

        if (_pixels == null)
        {
            _pixels = new Color32[Height * Width];
        }

        if (_texture == null)
        {
            _texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            _texture.filterMode = FilterMode.Point;
            _texture.wrapMode = TextureWrapMode.Clamp;
            if (_waveformImage != null)
            {
                _waveformImage.texture = _texture;
            }
        }

        System.Array.Clear(_pixels, 0, _pixels.Length);
        _texture.SetPixels32(_pixels);
        _texture.Apply(false);
    }

    public void RenderWaveForm(AudioClip clip, float start, float length, bool isReversed)
    {
        if (clip == null)
        {
            Clear();
            return;
        }

        // =========================================================================
        // ЭТАП 1: ТЯЖЕЛЫЙ АНАЛИЗ АУДИО (Срабатывает ТОЛЬКО 1 раз при смене сэмпла)
        // =========================================================================
        if (_cachedClip != clip)
        {
            _cachedClip = clip;
            int totalSamples = clip.samples * clip.channels;

            if (_audioData == null || _audioData.Length != totalSamples)
            {
                _audioData = new float[totalSamples];
            }
            clip.GetData(_audioData, 0);

            int step = totalSamples / Width;
            if (step <= 0) step = 1;

            // Считаем и запоминаем пики всех 488 столбиков один раз в жизни
            for (int x = 0; x < Width; x++)
            {
                float maxVolume = 0f;
                int startSampleIndex = x * step;

                for (int i = 0; i < step; i++)
                {
                    int sampleIndex = startSampleIndex + i;
                    if (sampleIndex < totalSamples)
                    {
                        float volume = Mathf.Abs(_audioData[sampleIndex]);
                        if (volume > maxVolume)
                            maxVolume = volume;
                    }
                }

                _columnPeaks[x] = maxVolume; // Сохранили пик в кэш!
            }
        }

        // =========================================================================
        // ЭТАП 2: МОЛНИЕНОСНЫЙ РЕНДЕР (Выполняется при каждом повороте ручек)
        // =========================================================================
        // 1. Очищаем экран мгновенно
        System.Array.Clear(_pixels, 0, _pixels.Length);

        int midY = Height / 2;
        int startX = Mathf.RoundToInt(Mathf.Clamp01(start) * Width);
        int endX = Mathf.RoundToInt(Mathf.Clamp01(length) * Width);

        if (startX > endX) startX = endX;

        for (int x = 0; x < Width; x++)
        {
            // Активна ли текущая колонка?
            bool isActive = (x >= startX && x < endX);
            Color32 currentColumnColor = isActive ? activeWaveColor : unactiveWaveColor;

            // Если реверс — читаем массив с конца
            int sourceX = isReversed ? (Width - 1 - x) : x;

            // ВНИМАНИЕ: берем высоту прямо из готового массива, без циклов!
            float maxVolume = _columnPeaks[sourceX];
            int columnHeight = (int)(maxVolume * (midY - 1));

            // Закрашиваем вертикальную линию
            for (int y = midY - columnHeight; y <= midY + columnHeight; y++)
            {
                if (y >= 0 && y < Height)
                {
                    _pixels[y * Width + x] = currentColumnColor;
                }
            }
        }

        _texture.SetPixels32(_pixels);
        _texture.Apply(false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        OnWaveformClicked?.Invoke();
    }
}
