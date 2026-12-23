using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WaveformDisplayUI : MonoBehaviour
{
    private const int Width = 256;
    private const int Height = 64;
    private const int ChunkFrames = 4096;

    [SerializeField] private BrowserPlayingSample _playingSample;
    [SerializeField] private TextMeshProUGUI _WaveformText;
    [SerializeField] private RawImage _waveformImage;
    private Texture2D _waveformTexture;
    private readonly Color32[] _pixels = new Color32[Width * Height];
    private readonly float[] _peaks = new float[Width];
    private float[] _chunk;

    private void Awake()
    {
        _waveformTexture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
        _waveformTexture.filterMode = FilterMode.Point;
        if (_waveformImage != null) _waveformImage.texture = _waveformTexture;
        if (_WaveformText != null) _WaveformText.text = "NO SAMPLE LOADED [--kHz / --BIT]";
        DrawPeaks();
    }

    private void OnEnable()
    {
        if (_playingSample != null) _playingSample.onClipLoaded += HandleClipLoaded;
    }

    private void OnDisable()
    {
        if (_playingSample != null) _playingSample.onClipLoaded -= HandleClipLoaded;
    }

    private void OnDestroy()
    {
        if (_waveformTexture != null) Destroy(_waveformTexture);
    }

    private void HandleClipLoaded(AudioClip clip)
    {
        System.Array.Clear(_peaks, 0, _peaks.Length);
        if (clip == null || clip.samples <= 0 || clip.channels <= 0)
        {
            if (_WaveformText != null) _WaveformText.text = "NO SAMPLE LOADED [--kHz / --BIT]";
            DrawPeaks();
            return;
        }

        string channelsLabel = clip.channels == 1 ? "MONO" :
            clip.channels == 2 ? "STEREO" : $"{clip.channels} CH";
        if (_WaveformText != null)
            _WaveformText.text = $"[ {clip.frequency / 1000f:F1} kHz | {channelsLabel} | {clip.length:F2} s ]";

        int channels = clip.channels;
        int framesPerColumn = (int)(((long)clip.samples + Width - 1) / Width);
        int bufferLength = Mathf.Min(ChunkFrames, framesPerColumn) * channels;
        if (_chunk == null || _chunk.Length != bufferLength) _chunk = new float[bufferLength];

        // Bound main-thread work for long clips. Sample both ends of large bins.
        for (int column = 0; column < Width; column++)
        {
            int start = (int)((long)column * clip.samples / Width);
            int end = (int)((long)(column + 1) * clip.samples / Width);
            end = Mathf.Max(start + 1, end);
            int frames = Mathf.Min(ChunkFrames, end - start);
            if (!ReadPeak(clip, start, frames, channels, column)) break;
            if (end - start > ChunkFrames &&
                !ReadPeak(clip, end - frames, frames, channels, column)) break;
        }
        DrawPeaks();
    }

    private bool ReadPeak(AudioClip clip, int offset, int frames, int channels, int column)
    {
        if (!clip.GetData(_chunk, offset)) return false;
        for (int frame = 0; frame < frames; frame++)
        {
            for (int channel = 0; channel < channels; channel++)
            {
                float value = Mathf.Abs(_chunk[frame * channels + channel]);
                if (value > _peaks[column]) _peaks[column] = value;
            }
        }
        return true;
    }

    private void DrawPeaks()
    {
        if (_waveformTexture == null) return;
        Color32 background = new Color32(13, 20, 13, 255);
        Color32 foreground = new Color32(51, 255, 51, 255);
        for (int i = 0; i < _pixels.Length; i++) _pixels[i] = background;
        int middle = Height / 2;
        for (int x = 0; x < Width; x++)
        {
            int height = Mathf.FloorToInt(Mathf.Clamp01(_peaks[x]) * (middle - 1));
            for (int y = middle - height; y <= middle + height; y++)
                _pixels[y * Width + x] = foreground;
        }
        _waveformTexture.SetPixels32(_pixels);
        _waveformTexture.Apply(false);
    }
}
