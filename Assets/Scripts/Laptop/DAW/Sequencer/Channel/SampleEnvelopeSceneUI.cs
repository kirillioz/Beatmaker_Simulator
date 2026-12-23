using System;
using UnityEngine;
using UnityEngine.UI;

public class SampleEnvelopeSceneUI : MonoBehaviour
{
    [SerializeField] private Button _back, _volume, _pan, _pitch, _toggle, _full, _gate;
    [SerializeField] private BaseKnob _attack, _decay, _sustain, _release;
    [SerializeField] private SampleEnvelopeGraph _graph;
    [SerializeField] private TMPro.TMP_Text _status;
    [SerializeField] private UINumberScroller _mixerChannelScroller;
    private TrackRow _track;
    private Action _return;
    private Action<int> _setMixerChannel;
    private SampleEnvelopeTarget _target;
    private SampleEnvelope Current => _track.Settings.GetEnvelope(_target);

    public void Open(TrackRow track, Action back, Action<int> setMixerChannel)
    {
        _track = track;
        _return = back;
        _setMixerChannel = setMixerChannel;
        _target = SampleEnvelopeTarget.Volume;
        gameObject.SetActive(true);
        SetMixerChannelNumber(track.Settings.mixerChannel);
        Refresh();
    }

    public void SetMixerChannelNumber(int channel)
    {
        _mixerChannelScroller?.SetChannelNumber(channel, notify: false);
    }

    private void HandleMixerChannelChanged(int channel) => _setMixerChannel?.Invoke(channel);

    private void OnEnable()
    {
        if (_mixerChannelScroller != null)
            _mixerChannelScroller.OnChannelSwitched += HandleMixerChannelChanged;

        _back.onClick.AddListener(Back);
        _volume.onClick.AddListener(Volume);
        _pan.onClick.AddListener(Pan);
        _pitch.onClick.AddListener(Pitch);
        _toggle.onClick.AddListener(Toggle);
        _full.onClick.AddListener(Full);
        _gate.onClick.AddListener(Gate);
        _attack.OnValueChanged += Attack;
        _decay.OnValueChanged += Decay;
        _sustain.OnValueChanged += Sustain;
        _release.OnValueChanged += Release;
    }

    private void OnDisable()
    {
        if (_mixerChannelScroller != null)
            _mixerChannelScroller.OnChannelSwitched -= HandleMixerChannelChanged;

        _back.onClick.RemoveListener(Back);
        _volume.onClick.RemoveListener(Volume);
        _pan.onClick.RemoveListener(Pan);
        _pitch.onClick.RemoveListener(Pitch);
        _toggle.onClick.RemoveListener(Toggle);
        _full.onClick.RemoveListener(Full);
        _gate.onClick.RemoveListener(Gate);
        _attack.OnValueChanged -= Attack;
        _decay.OnValueChanged -= Decay;
        _sustain.OnValueChanged -= Sustain;
        _release.OnValueChanged -= Release;
    }

    private void Back() => _return?.Invoke();
    private void Volume() { _target = SampleEnvelopeTarget.Volume; Refresh(); }
    private void Pan() { _target = SampleEnvelopeTarget.Pan; Refresh(); }
    private void Pitch() { _target = SampleEnvelopeTarget.Pitch; Refresh(); }
    private void Toggle() { if (_track != null) { Current.enabled = !Current.enabled; Changed(); } }
    private void Full() { if (_track != null) { _track.Settings.samplePlaybackMode = SamplePlaybackMode.FullSample; Changed(); } }
    private void Gate() { if (_track != null) { _track.Settings.samplePlaybackMode = SamplePlaybackMode.NoteLength; Changed(); } }
    private void Attack(float v) { if (_track != null) { Current.attack = v; UpdateCurve(); } }
    private void Decay(float v) { if (_track != null) { Current.decay = v; UpdateCurve(); } }
    private void Sustain(float v) { if (_track != null) { Current.sustain = v; UpdateCurve(); } }
    private void Release(float v) { if (_track != null) { Current.release = v; UpdateCurve(); } }
    private void Changed() { _track.ApplyEnvelopeSettings(); Refresh(); }

    private void UpdateCurve()
    {
        _track.ApplyEnvelopeSettings();
        _graph.SetEnvelope(Current);
    }

    private void Refresh()
    {
        if (_track == null) return;
        SampleEnvelope e = Current;
        _attack.SetValueWithoutNotify(e.attack);
        _decay.SetValueWithoutNotify(e.decay);
        _sustain.SetValueWithoutNotify(e.sustain);
        _release.SetValueWithoutNotify(e.release);
        _status.text = e.enabled ? "ON" : "OFF";
        _status.color = e.enabled ? ActiveColor : InactiveColor;
        Highlight(_volume, _target == SampleEnvelopeTarget.Volume);
        Highlight(_pan, _target == SampleEnvelopeTarget.Pan);
        Highlight(_pitch, _target == SampleEnvelopeTarget.Pitch);
        bool full = _track.Settings.samplePlaybackMode == SamplePlaybackMode.FullSample;
        Highlight(_full, full);
        Highlight(_gate, !full);
        _graph.SetEnvelope(e);
    }

    private static void Highlight(Button button, bool active)
    {
        TMPro.TMP_Text label = button.GetComponentInChildren<TMPro.TMP_Text>();
        if (label != null) label.color = active ? ActiveColor : InactiveColor;
    }

    private static readonly Color32 ActiveColor = new Color32(16, 237, 75, 255);
    private static readonly Color32 InactiveColor = new Color32(193, 205, 213, 255);
}
