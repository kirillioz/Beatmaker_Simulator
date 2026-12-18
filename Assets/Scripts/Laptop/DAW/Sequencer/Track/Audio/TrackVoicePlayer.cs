using UnityEngine;
using UnityEngine.Audio;

public class TrackVoicePlayer : MonoBehaviour
{
    [SerializeField] private int _voiceCount = 4;
    private AudioSource[] _voicesSources;
    private AudioSource _previewSource;
    private int _currentVoiceIndex = 0;
    private float _start = 0f;
    private float _length = 1f;


    private void Awake()
    {
        _voiceCount = Mathf.Max(1, _voiceCount);
        _voicesSources = new AudioSource[_voiceCount];

        for (int i = 0; i < _voiceCount; i++)
        {
            _voicesSources[i] = gameObject.AddComponent<AudioSource>();
            _voicesSources[i].playOnAwake = false;
        }

        _previewSource = gameObject.AddComponent<AudioSource>();
        _previewSource.playOnAwake = false;
    }

    public void SetPlaybackSounds(float start, float length)
    {
        _start = Mathf.Clamp01(start);
        _length = Mathf.Clamp01(length);
    }

    public void PlayScheduled(AudioClip clip, double dspTime)
    {
        AudioSource source = GetAvailableVoice();
        if (!TryCalculatePlaybackBounds(clip, source.pitch, out int startSample, out double realDuration)) return;

        source.Stop();
        source.clip = clip;
        source.timeSamples = startSample;
        source.PlayScheduled(dspTime);
        source.SetScheduledEndTime(dspTime + realDuration);
    }

    public void PlayImmediate(AudioClip clip)
    {
        if (_previewSource == null) return;
        if (!TryCalculatePlaybackBounds(clip, _previewSource.pitch, out int startSample, out double realDuration)) return;

        _previewSource.Stop();
        _previewSource.clip = clip;
        _previewSource.timeSamples = startSample;

        double dspStart = AudioSettings.dspTime;
        _previewSource.PlayScheduled(dspStart);
        _previewSource.SetScheduledEndTime(dspStart + realDuration);
    }

    private bool TryCalculatePlaybackBounds(AudioClip clip, float pitch, out int startSample, out double realDuration)
    {
        startSample = 0;
        realDuration = 0;

        if (clip == null) return false;

        float startNorm = Mathf.Clamp01(_start);
        float endNorm = Mathf.Clamp01(_length);

        if (startNorm > endNorm)
        {
            startNorm = endNorm;
        }

        startSample = Mathf.FloorToInt(startNorm * clip.samples);
        int endSample = Mathf.FloorToInt(endNorm * clip.samples);

        startSample = Mathf.Clamp(startSample, 0, clip.samples - 1);
        endSample = Mathf.Clamp(endSample, startSample, clip.samples);

        int samplesToPlay = endSample - startSample;
        if (samplesToPlay <= 0) return false;

        float durationSeconds = (float)samplesToPlay / clip.frequency;

        // Защита от деления на 0, если питч вдруг нулевой
        float safePitch = Mathf.Max(0.0001f, pitch);
        realDuration = durationSeconds / safePitch;

        return true;
    }

    private AudioSource GetAvailableVoice()
    {
        // 1. Ищем неиграющий источник
        for (int i = 0; i < _voicesSources.Length; i++)
        {
            if (!_voicesSources[i].isPlaying)
            {
                return _voicesSources[i];
            }
        }

        // 2. Если все заняты — берем по очереди (Voice Stealing)
        AudioSource stolenSource = _voicesSources[_currentVoiceIndex];
        _currentVoiceIndex = (_currentVoiceIndex + 1) % _voicesSources.Length;
        return stolenSource;
    }

    public void SetVolume(float volume)
    {
        for (int i = 0; i < _voicesSources.Length; i++)
            _voicesSources[i].volume = volume;

        if (_previewSource != null) _previewSource.volume = volume;
    }

    public void SetPan(float pan)
    {
        for (int i = 0; i < _voicesSources.Length; i++)
            _voicesSources[i].panStereo = pan;

        if (_previewSource != null) _previewSource.panStereo = pan;
    }

    public void SetPitch(float semitones)
    {
        float pitchMultiplier = Mathf.Pow(2f, semitones / 12f);
        for (int i = 0; i < _voicesSources.Length; i++)
            _voicesSources[i].pitch = pitchMultiplier;

        if (_previewSource != null) _previewSource.pitch = pitchMultiplier;
    }

    public void StopAll()
    {
        for (int i = 0; i < _voicesSources.Length; i++)
            _voicesSources[i].Stop();

        if (_previewSource != null) _previewSource.Stop();
    }

    public void SetMixerChannel(int channelIndex)
    {
        // Пока физического микшера с эффектами в проекте нет,
        // мы просто логируем переключение или передаем null (Мастер):
        // В будущем тут будет одна строчка:
        // AudioMixerGroup group = MixerManager.Instance.GetGroup(channelIndex);
        // SetOutputMixerGroup(group);

        // Debug.Log($"[Аудио-роутинг] Трек подключен к каналу микшера: {channelIndex}");
    }

    public void SetOutputMixerGroup(AudioMixerGroup group)
    {
        for (int i = 0; i < _voicesSources.Length; i++)
            _voicesSources[i].outputAudioMixerGroup = group;

        if (_previewSource != null) _previewSource.outputAudioMixerGroup = group;
    }
}