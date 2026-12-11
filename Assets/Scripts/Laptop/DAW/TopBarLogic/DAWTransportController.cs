using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class DAWTransportController : MonoBehaviour
{
    [SerializeField] private Button _playButton;
    [SerializeField] private Button _stopButton;

    [SerializeField] private Sprite _playActiveSprite;
    [SerializeField] private Sprite _playUnactiveSprite;
    [SerializeField] private Sprite _stopActiveSprite;
    [SerializeField] private Sprite _stopUnactiveSprite;

    [SerializeField] private Image _playButtonImage;
    [SerializeField] private Image _stopButtonImage;

    private PlaybackState _currentState = PlaybackState.Stopped;

    public static event Action OnPlayStarted;
    public static event Action OnPlayStopped;
    // public static event Action OnPlayPaused;

    private void Start()
    {
        _playButton.onClick.AddListener(Play);
        _stopButton.onClick.AddListener(Stop);
        UpdateVisuals();
    }

    private void Update()
    {
        // Не обрабатываем горячие клавиши во время ввода текста.
        if (UIInputFocusGuard.IsTextInputFocused())
            return;

        if (Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            Play();
        }
    }

    private void OnDestroy()
    {
        _playButton.onClick.RemoveListener(Play);
        _stopButton.onClick.RemoveListener(Stop);
    }

    public enum PlaybackState
    {
        Stopped,
        Playing,
        Paused
    }

    public void Play()
    {
        _currentState = (_currentState == PlaybackState.Playing) ? PlaybackState.Stopped : PlaybackState.Playing;

        UpdateVisuals();

        if (_currentState == PlaybackState.Playing) 
            OnPlayStarted?.Invoke(); 
        else 
            OnPlayStopped?.Invoke();
    }

    public void Stop()
    {
        _currentState = PlaybackState.Stopped;
        UpdateVisuals();
        OnPlayStopped?.Invoke();
    }

    private void UpdateVisuals()
    {
        _playButtonImage.sprite = (_currentState == PlaybackState.Playing) ? _playActiveSprite : _playUnactiveSprite;
        _stopButtonImage.sprite = (_currentState == PlaybackState.Stopped) ? _stopActiveSprite : _stopUnactiveSprite;
    }
}
