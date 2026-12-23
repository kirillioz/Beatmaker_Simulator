using UnityEngine;

[RequireComponent(typeof(TrackVoicePlayer))]
public class TrackAudioPlayer : MonoBehaviour
{
    private TrackVoicePlayer _voicePlayer;
    private AudioClip _currentAudioClip;
    private string _currentSampleName = string.Empty;
    private bool _isAudible = true;

    private AudioClip _reversedClip;
    private bool _isReversed = false;

    private int _rootNote = MidiHelper.DEFAULT_NOTE;
    private float _pitchKnob = 0f;

    public AudioClip CurrentClip => _currentAudioClip;
    public string CurrentSampleName => _currentSampleName;

    private AudioClip ActiveClip =>
        (_reversedClip != null && _isReversed)
            ? _reversedClip
            : _currentAudioClip;

    private void Awake()
    {
        _voicePlayer = GetComponent<TrackVoicePlayer>();
    }

    private void OnDestroy()
    {
        StopAll();
        ReleaseCurrentClip();
        DeleteReversedClip();
    }

    public void SetAudibleState(bool isAudible) => _isAudible = isAudible;

    public void SetClip(AudioClip clip, string sampleName, bool isOwnedInstance = false)
    {
        // Повторная установка того же AudioClip не должна увеличивать счётчик ссылок.
        if (_currentAudioClip == clip)
        {
            _currentSampleName = sampleName ?? string.Empty;

            // Если этот runtime-клип ранее считался внешним, но теперь передан
            // как принадлежащий системе, фиксируем владение в реестре.
            if (clip != null && isOwnedInstance)
                AudioClipReferenceRegistry.MarkDestroyWhenUnused(clip);

            return;
        }

        // Нельзя продолжать воспроизведение клипа, который сейчас освобождаем.
        StopAll();
        ReleaseCurrentClip();
        DeleteReversedClip();

        _currentAudioClip = clip;
        _currentSampleName = sampleName ?? string.Empty;

        if (_currentAudioClip != null)
        {
            AudioClipReferenceRegistry.Acquire(_currentAudioClip, isOwnedInstance);
            if (_isReversed)
                _reversedClip = GenerateReversedClip(_currentAudioClip);
        }
    }

    private void ReleaseCurrentClip()
    {
        if (_currentAudioClip == null)
            return;

        AudioClip clipToRelease = _currentAudioClip;
        _currentAudioClip = null;

        AudioClipReferenceRegistry.Release(clipToRelease);
    }

    public void PlayScheduled(double dspTime)
    {
        if (!_isAudible || _currentAudioClip == null) return;
        _voicePlayer.PlayScheduled(ActiveClip, dspTime);
    }

    public void PlayStepScheduled(double dspTime, double duration)
    {
        if (!_isAudible || _currentAudioClip == null) return;
        _voicePlayer.PlayScheduled(ActiveClip, dspTime, 0f, duration);
    }

    public void PlayNoteScheduled(NoteData note, double dspTime, double duration, SamplePlaybackMode mode)
    {
        if (!_isAudible || _currentAudioClip == null) return;
        _voicePlayer.PlayScheduled(ActiveClip, dspTime,
            note.midiNote - _rootNote + note.finePitch / 100f,
            mode == SamplePlaybackMode.FullSample ? double.PositiveInfinity : duration, note.velocity, note.pan);
    }

    public void PlayImmediate()
    {
        if (!_isAudible || _currentAudioClip == null) return;
        _voicePlayer.PlayImmediate(ActiveClip);
    }

    public void StopAll()
    {
        if (_voicePlayer != null)
            _voicePlayer.StopAll();
    }

    public void ApplySettings(TrackSettings settings)
    {
        if (settings == null) return;
        _voicePlayer.SetEnvelopes(settings);
        _voicePlayer.SetVolume(settings.outVolume);
        _voicePlayer.SetPan(settings.pan);

        _rootNote = settings.rootNote;
        _pitchKnob = settings.pitch;
        UpdateVoicePitch();

        SetMixerChannel(settings.mixerChannel);

        _isReversed = settings.isReversed;

        if (_isReversed && _reversedClip == null && _currentAudioClip != null)
            _reversedClip = GenerateReversedClip(_currentAudioClip);

        _voicePlayer.SetPlaybackSounds(settings.start, settings.length);
    }

    public void SetVolume(float volume) => _voicePlayer.SetVolume(volume);
    public void SetPan(float pan) => _voicePlayer.SetPan(pan);
    public void SetEnvelopes(TrackSettings settings) => _voicePlayer.SetEnvelopes(settings);

    public void SetPitch(float pitch)
    {
        _pitchKnob = pitch;
        UpdateVoicePitch();
    }

    public void SetMixerChannel(int channelIndex)
    {
        if (_voicePlayer != null)
            _voicePlayer.SetMixerChannel(channelIndex);
    }

    public void SetRootNote(int newNote)
    {
        _rootNote = newNote;
        UpdateVoicePitch();
    }

    private void UpdateVoicePitch()
    {
        // Root Note пока хранится отдельно; текущая реализация Pitch не изменена.
        _voicePlayer.SetPitch(_pitchKnob);
    }

    private AudioClip GenerateReversedClip(AudioClip source)
    {
        if (source == null) return null;

        int channels = source.channels;
        int frames = source.samples;
        int totalSamples = channels * frames;

        float[] originalData = new float[totalSamples];
        if (!source.GetData(originalData, 0))
        {
            Debug.LogWarning($"[TrackAudioPlayer] Не удалось прочитать AudioClip '{source.name}' для реверса.");
            return null;
        }

        float[] reversedData = new float[totalSamples];

        for (int frame = 0; frame < frames; frame++)
        {
            int sourceIndex = (frames - 1 - frame) * channels;
            int destinationIndex = frame * channels;

            for (int channel = 0; channel < channels; channel++)
                reversedData[destinationIndex + channel] = originalData[sourceIndex + channel];
        }

        AudioClip reversedClip = AudioClip.Create(
            source.name + "_REV",
            frames,
            channels,
            source.frequency,
            false
        );

        if (!reversedClip.SetData(reversedData, 0))
        {
            Destroy(reversedClip);
            Debug.LogWarning($"[TrackAudioPlayer] Не удалось записать reversed AudioClip для '{source.name}'.");
            return null;
        }

        return reversedClip;
    }

    private void DeleteReversedClip()
    {
        if (_reversedClip == null) return;

        Destroy(_reversedClip);
        _reversedClip = null;
    }
}
