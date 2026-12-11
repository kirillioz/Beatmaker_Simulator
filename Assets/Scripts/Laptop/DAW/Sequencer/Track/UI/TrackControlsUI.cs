using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TrackControlsUI : MonoBehaviour
{
    [Header("Кнопка MUTE")]
    [SerializeField] private Button _btnMute;
    [SerializeField] private Image _muteBtnImage;
    [SerializeField] private Sprite _muteOffSprite;
    [SerializeField] private Sprite _muteOnSprite;

    [Header("Кнопка SOLO")]
    [SerializeField] private Button _btnSolo;
    [SerializeField] private Image _soloBtnImage;
    [SerializeField] private Sprite _soloOffSprite;
    [SerializeField] private Sprite _soloOnSprite;

    [Header("Крутилки")]
    [SerializeField] private TrackPanKnob _knobPan;
    [SerializeField] private TrackVolumeKnob _knobVol;

    [Header("Имя сэмпла и Индикатор")]
    [SerializeField] private Button _btnSampleName;
    [SerializeField] private TextMeshProUGUI _sampleNameText;
    [SerializeField] private TrackLedIndicator _ledIndicator;
    [SerializeField] private Button _btnOptions;

    // Сигналы пользовательского ввода
    public event Action OnMuteClicked;
    public event Action OnSoloClicked;
    public event Action OnSampleNameClicked;
    public event Action<float> OnPanChanged;
    public event Action<float> OnVolumeChanged;
    public event Action<RectTransform> OnOptionsClicked;

    private void OnEnable()
    {
        if (_btnMute != null) _btnMute.onClick.AddListener(HandleMuteClicked);
        if (_btnSolo != null) _btnSolo.onClick.AddListener(HandleSoloClicked);
        if (_btnSampleName != null) _btnSampleName.onClick.AddListener(HandleSampleNameClicked);

        if (_knobPan != null) _knobPan.OnValueChanged += HandlePanChanged;
        if (_knobVol != null) _knobVol.OnValueChanged += HandleVolumeChanged;

        if (_btnOptions != null) _btnOptions.onClick.AddListener(HandleOptionsButtonClick);
    }

    private void OnDisable()
    {
        if (_btnMute != null) _btnMute.onClick.RemoveListener(HandleMuteClicked);
        if (_btnSolo != null) _btnSolo.onClick.RemoveListener(HandleSoloClicked);
        if (_btnSampleName != null) _btnSampleName.onClick.RemoveListener(HandleSampleNameClicked);

        if (_knobPan != null) _knobPan.OnValueChanged -= HandlePanChanged;
        if (_knobVol != null) _knobVol.OnValueChanged -= HandleVolumeChanged;

        if (_btnOptions != null) _btnOptions.onClick.RemoveListener(HandleOptionsButtonClick);
    }

    private void HandleMuteClicked() => OnMuteClicked?.Invoke();
    private void HandleSoloClicked() => OnSoloClicked?.Invoke();
    private void HandleSampleNameClicked() => OnSampleNameClicked?.Invoke();
    private void HandlePanChanged(float val) => OnPanChanged?.Invoke(val);
    private void HandleVolumeChanged(float val) => OnVolumeChanged?.Invoke(val);

    private void HandleOptionsButtonClick()
    {
        if (_btnOptions != null)
            OnOptionsClicked?.Invoke(_btnOptions.GetComponent<RectTransform>());
    }

    // Методы отображения состояния (View)
    public void SetMuteVisual(bool isMuted)
    {
        if (_muteBtnImage != null)
            _muteBtnImage.sprite = isMuted ? _muteOnSprite : _muteOffSprite;
    }

    public void SetSoloVisual(bool isSolo)
    {
        if (_soloBtnImage != null)
            _soloBtnImage.sprite = isSolo ? _soloOnSprite : _soloOffSprite;
    }

    public void SetSampleName(string name)
    {
        if (_sampleNameText != null) _sampleNameText.text = name;
    }

    public void FlashLed()
    {
        if (_ledIndicator != null) _ledIndicator.Flash();
    }

    public void SetVolumeKnob(float volume)
    {
        if (_knobVol != null)
        {
            _knobVol.SetValue(volume, notify: false);
        }
    }

    public void SetPanKnob(float pan)
    {
        if (_knobPan != null) _knobPan.SetValue(pan, notify: false);
    }
}