using UnityEngine;

[RequireComponent(typeof(TrackVoicePlayer))]
public class TrackAudioPlayer : MonoBehaviour
{
    private TrackVoicePlayer _voicePlayer;
    private AudioClip _currentAudioClip;
    private bool _isAudible = true;
    private bool _ownsClipInstance = false;

    private AudioClip _reversedClip;
    private bool _isReversed = false;

    private int _rootNote = MidiHelper.DEFAULT_NOTE;
    private float _pitchKnob = 0f;

    public AudioClip CurrentClip => _currentAudioClip;

    private AudioClip ActiveClip => (_reversedClip != null && _isReversed) ? _reversedClip : _currentAudioClip;

    private void Awake()
    {
        _voicePlayer = GetComponent<TrackVoicePlayer>() ?? gameObject.AddComponent<TrackVoicePlayer>();
    }

    private void OnDestroy()
    {
        ReleaseCurrentClip();
        DeleteReversedClip();
    }

    public void SetAudibleState(bool isAudible) => _isAudible = isAudible;

    public void SetClip(AudioClip clip, string sampleName, bool isOwnedInstance = false)
    {
        if (_currentAudioClip != clip)
        {
            ReleaseCurrentClip();
            DeleteReversedClip();
        }

        _currentAudioClip = clip;
        _ownsClipInstance = isOwnedInstance;

        if (_currentAudioClip != null)
            _currentAudioClip.name = sampleName;
    }

    private void ReleaseCurrentClip()
    {
        if (_ownsClipInstance && _currentAudioClip != null)
        {
            Destroy(_currentAudioClip);
            _currentAudioClip = null;
        }
    }

    public void PlayScheduled(double dspTime)
    {
        if (!_isAudible || _currentAudioClip == null) return;
        _voicePlayer.PlayScheduled(ActiveClip, dspTime);
    }

    public void PlayImmediate()
    {
        if (!_isAudible || _currentAudioClip == null) return;
        _voicePlayer.PlayImmediate(ActiveClip);
    }

    /// Мгновенная остановка всех играющих и запланированных голосов
    public void StopAll()
    {
        if (_voicePlayer != null)
        {
            _voicePlayer.StopAll();
        }
    }

    public void ApplySettings(TrackSettings settings)
    {
        if (settings == null) return;
        _voicePlayer.SetVolume(settings.outVolume);
        _voicePlayer.SetPan(settings.pan);

        // _voicePlayer.SetPitch(settings.pitch);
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
    public void SetPitch(float pitch)
    {
        _pitchKnob = pitch;
        UpdateVoicePitch();
    }

    public void SetMixerChannel(int channelIndex)
    {
        if (_voicePlayer != null)
        {
            _voicePlayer.SetMixerChannel(channelIndex);
        }
    }

    public void SetRootNote(int newNote)
    {
        _rootNote = newNote;
        UpdateVoicePitch();
    }

    private void UpdateVoicePitch()
    {
        // float semitonesFromRoot = MidiHelper.DEFAULT_NOTE - _rootNote;
        // float totalSemitones = semitonesFromRoot + _pitchKnob;
        _voicePlayer.SetPitch(_pitchKnob);
    }

    private AudioClip GenerateReversedClip(AudioClip source)
    {
        if (source == null) return null;

        int channels = source.channels;
        int frames = source.samples;
        int totalSamples = channels * frames;

        float[] originalData = new float[totalSamples];
        source.GetData(originalData, 0);
        float[] reversedData = new float[totalSamples];

        for (int f = 0; f < frames; f++)
        {
            int srcIndex = (frames - 1 - f) * channels;
            int dstIndex = f * channels;
            for (int ch = 0; ch < channels; ch++)
            {
                reversedData[dstIndex + ch] = originalData[srcIndex + ch];
            }
        }

        AudioClip revClip = AudioClip.Create(source.name + "_REV", frames, channels, source.frequency, false);
        revClip.SetData(reversedData, 0);

        return revClip;
    }

    private void DeleteReversedClip()
    {
        if (_reversedClip != null)
        {
            Destroy(_reversedClip);
            _reversedClip = null;
        }
    }
}