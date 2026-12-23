using UnityEngine;
using UnityEngine.Audio;

public class TrackVoicePlayer : MonoBehaviour
{
    [SerializeField] private int _voiceCount = 4;
    private AudioSource[] _voicesSources;
    private double[] _voiceEndTimes;
    private AudioSource _previewSource;
    private int _currentVoiceIndex = 0;
    private float _start = 0f;
    private float _length = 1f;
    private float _pitchSemitones;
    private float _volume = 1f;
    private float _pan;
    private TrackSettings _settings;
    private struct VoiceEnvelope
    {
        public bool active;
        public double start, end;
        public float noteOffset, velocity, pan;
    }
    private VoiceEnvelope[] _envelopes;
    private VoiceEnvelope _previewEnvelope;
    private bool _animateEnvelopes;


    private void Awake()
    {
        _voiceCount = Mathf.Max(1, _voiceCount);
        _voicesSources = new AudioSource[_voiceCount];
        _voiceEndTimes = new double[_voiceCount];
        _envelopes = new VoiceEnvelope[_voiceCount];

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
        PlayScheduled(clip, dspTime, 0f, double.PositiveInfinity);
    }

    public void PlayScheduled(AudioClip clip, double dspTime, float noteOffset, double maxDuration,
        float velocity = 1f, float pan = 0f)
    {
        AudioSource source = GetAvailableVoice();
        source.Stop();
        source.pitch = Mathf.Pow(2f, (_pitchSemitones + noteOffset) / 12f);
        source.volume = Mathf.Clamp01(_volume * velocity);
        source.panStereo = Mathf.Clamp(_pan + pan, -1f, 1f);
        if (!TryCalculatePlaybackBounds(clip, source.pitch, out int startSample, out double realDuration)) return;

        source.clip = clip;
        source.timeSamples = startSample;
        source.PlayScheduled(dspTime);
        double end = dspTime + System.Math.Min(realDuration, maxDuration);
        source.SetScheduledEndTime(end);
        for (int i = 0; i < _voicesSources.Length; i++)
            if (_voicesSources[i] == source)
            {
                _voiceEndTimes[i] = end;
                _envelopes[i] = new VoiceEnvelope { active = true, start = dspTime,
                    end = end, noteOffset = noteOffset, velocity = velocity, pan = pan };
                if (_animateEnvelopes)
                {
                    ApplyEnvelope(i, dspTime);
                    enabled = true;
                }
                break;
            }
    }

    public void SetEnvelopes(TrackSettings settings)
    {
        _settings = settings;
        _animateEnvelopes = settings != null &&
            (settings.GetEnvelope(SampleEnvelopeTarget.Volume).enabled ||
             settings.GetEnvelope(SampleEnvelopeTarget.Pan).enabled ||
             settings.GetEnvelope(SampleEnvelopeTarget.Pitch).enabled);
        if (_envelopes == null) return;
        double now = AudioSettings.dspTime;
        for (int i = 0; i < _envelopes.Length; i++)
            if (_envelopes[i].active && now < _envelopes[i].end) ApplyEnvelope(i, now);
        if (_previewEnvelope.active && now < _previewEnvelope.end)
            ApplyEnvelope(_previewSource, _previewEnvelope, now);
        // Wake the component only when there is an envelope to update.
        bool busy = _previewEnvelope.active && now < _previewEnvelope.end;
        for (int i = 0; i < _envelopes.Length && !busy; i++)
            busy = _envelopes[i].active && now < _envelopes[i].end;
        enabled = _animateEnvelopes && busy;
    }

    private void Update()
    {
        if (_envelopes == null) return;
        double now = AudioSettings.dspTime;
        for (int i = 0; i < _envelopes.Length; i++)
        {
            VoiceEnvelope voice = _envelopes[i];
            if (!voice.active) continue;
            if (now >= voice.end) { _envelopes[i].active = false; continue; }
            if (_animateEnvelopes && now >= voice.start) ApplyEnvelope(i, now);
        }
        if (_previewEnvelope.active)
        {
            if (now >= _previewEnvelope.end) _previewEnvelope.active = false;
            else if (_animateEnvelopes && now >= _previewEnvelope.start)
                ApplyEnvelope(_previewSource, _previewEnvelope, now);
        }
        bool busy = _previewEnvelope.active;
        for (int i = 0; i < _envelopes.Length && !busy; i++)
            busy = _envelopes[i].active;
        if (!busy) enabled = false;
    }

    private void ApplyEnvelope(int index, double now)
    {
        ApplyEnvelope(_voicesSources[index], _envelopes[index], now);
    }

    private void ApplyEnvelope(AudioSource source, VoiceEnvelope voice, double now)
    {
        if (source == null) return;
        float elapsed = (float)System.Math.Max(0, now - voice.start);
        float duration = (float)(voice.end - voice.start);
        SampleEnvelope vol = _settings?.GetEnvelope(SampleEnvelopeTarget.Volume);
        SampleEnvelope pan = _settings?.GetEnvelope(SampleEnvelopeTarget.Pan);
        SampleEnvelope pitch = _settings?.GetEnvelope(SampleEnvelopeTarget.Pitch);
        float level = vol != null && vol.enabled ? vol.Evaluate(elapsed, duration) : 1f;
        float panMod = pan != null && pan.enabled ? 2f * pan.Evaluate(elapsed, duration) - 1f : 0f;
        float pitchMod = pitch != null && pitch.enabled ? (2f * pitch.Evaluate(elapsed, duration) - 1f) * 12f : 0f;
        source.volume = Mathf.Clamp01(_volume * voice.velocity * level);
        source.panStereo = Mathf.Clamp(_pan + voice.pan + panMod, -1f, 1f);
        source.pitch = Mathf.Pow(2f, (_pitchSemitones + voice.noteOffset + pitchMod) / 12f);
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
        _previewEnvelope = new VoiceEnvelope { active = true, start = dspStart,
            end = dspStart + realDuration, velocity = 1f };
        if (_animateEnvelopes)
        {
            ApplyEnvelope(_previewSource, _previewEnvelope, dspStart);
            enabled = true;
        }
    }

    private bool TryCalculatePlaybackBounds(AudioClip clip, float pitch, out int startSample, out double realDuration)
    {
        startSample = 0;
        realDuration = 0;

        if (clip == null || clip.samples <= 0 || clip.frequency <= 0) return false;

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
            if (_voiceEndTimes[i] <= AudioSettings.dspTime && !_voicesSources[i].isPlaying)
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
        _volume = volume;
        for (int i = 0; i < _voicesSources.Length; i++)
            _voicesSources[i].volume = volume;

        if (_previewSource != null) _previewSource.volume = volume;
    }

    public void SetPan(float pan)
    {
        _pan = pan;
        for (int i = 0; i < _voicesSources.Length; i++)
            _voicesSources[i].panStereo = pan;

        if (_previewSource != null) _previewSource.panStereo = pan;
    }

    public void SetPitch(float semitones)
    {
        _pitchSemitones = semitones;
        float pitchMultiplier = Mathf.Pow(2f, semitones / 12f);
        for (int i = 0; i < _voicesSources.Length; i++)
            _voicesSources[i].pitch = pitchMultiplier;

        if (_previewSource != null) _previewSource.pitch = pitchMultiplier;
    }

    public void StopAll()
    {
        for (int i = 0; i < _voicesSources.Length; i++)
        {
            _voicesSources[i].Stop();
            _voiceEndTimes[i] = 0;
            if (_envelopes != null) _envelopes[i].active = false;
        }

        _previewEnvelope.active = false;
        if (_previewSource != null) _previewSource.Stop();
        enabled = false;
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
