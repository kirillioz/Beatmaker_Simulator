using System;
using UnityEngine;
using UnityEngine.UI;

public enum DAWMode { Pattern, Song }

public class DAWTransportModeToggle : MonoBehaviour
{
    [Header("Визуал кнопок")]
    [SerializeField] private Image _patButtonImage;
    [SerializeField] private Image _songButtonImage;
    [SerializeField] private Sprite _activePattern;
    [SerializeField] private Sprite _unactivePattern;
    [SerializeField] private Sprite _activeSong;
    [SerializeField] private Sprite _unactiveSong;

    [Header("Экраны")]
    [SerializeField] private GameObject _viewSequencer;
    [SerializeField] private GameObject _viewSongTimeline;

    [Header("Текущий режим")]
    [SerializeField] private DAWMode _currentMode = DAWMode.Pattern;

    [Header("Связь с табами")]
    [SerializeField] private DAWTabController _tabController;

    public static DAWMode CurrentMode { get; private set; } = DAWMode.Pattern;

    public static event Action<DAWMode> OnModeChanged;

    private void Start()
    {
        UpdateButtonVisuals();
    }

    public void SelectPatternMode()
    {
        Debug.Log("нажал на паттерн");
        SetMode(DAWMode.Pattern);
    }
    public void SelectSongMode() 
    {
        Debug.Log("нажал на сонг");
        SetMode(DAWMode.Song);
    }

    private void UpdateButtonVisuals()
    {
        bool isPat = _currentMode == DAWMode.Pattern;
        _patButtonImage.sprite = isPat ? _activePattern : _unactivePattern;
        _songButtonImage.sprite = isPat ? _unactiveSong : _activeSong;
    }

    public void UpdateScreens(bool isSequencerButtonActive)
    {
        bool isPat = _currentMode == DAWMode.Pattern;
        _viewSequencer.SetActive(isSequencerButtonActive && isPat);
        _viewSongTimeline.SetActive(isSequencerButtonActive && !isPat);
    }

    public void SetMode(DAWMode newMode)
    {
        if (_currentMode == newMode) return;
        _currentMode = newMode;
        
        UpdateButtonVisuals();

        if (_tabController != null)
            _tabController.SelectSequencer();
        else
            UpdateScreens(true);

        OnModeChanged?.Invoke(_currentMode);
    }
}
