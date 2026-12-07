using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class UINumberScroller : MonoBehaviour, IPointerDownHandler, IDragHandler, IScrollHandler
{
    [Header("Настройки иконки посыла в микшер")]
    [SerializeField] private TextMeshProUGUI _textMixerNumber;
    [SerializeField] private float _dragThreshold = 15f;
    private const int MIN_MIXER_CHANNEL = 0;
    private const int MAX_MIXER_CHANNEL = 64;
    private const int STEP_UP = 1;
    private const int STEP_DOWN = -1;
    private int _currentChannel;
    private float _dragAccumulatorY;
    private static string[] _channelNamesCache;

    public event Action<int> OnChannelSwitched;

    private void Awake()
    {
        CacheInitialized();
        UpdateText();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        _dragAccumulatorY += eventData.delta.y;

        while (_dragAccumulatorY >= _dragThreshold)
        {
            ChangeChannel(STEP_UP);
            _dragAccumulatorY -= _dragThreshold;
        }

        while (_dragAccumulatorY <= -_dragThreshold)
        {
            ChangeChannel(STEP_DOWN);
            _dragAccumulatorY += _dragThreshold;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        _dragAccumulatorY = 0;
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (eventData.scrollDelta.y > 0)
        {
            ChangeChannel(STEP_UP);
        }
        else if (eventData.scrollDelta.y < 0)
        {
            ChangeChannel(STEP_DOWN);
        }
    }

    public void SetChannelNumber(int newChannel, bool notify = true)
    {
        newChannel = Mathf.Clamp(newChannel, MIN_MIXER_CHANNEL, MAX_MIXER_CHANNEL);

        if (_currentChannel == newChannel) return;

        _currentChannel = newChannel;

        UpdateText();

        if (notify) OnChannelSwitched?.Invoke(_currentChannel);
    }

    private void ChangeChannel(int delta)
    {
        // я передаю значение true конкретно notify!
        SetChannelNumber(_currentChannel + delta, notify: true);
    }

    private static void CacheInitialized()
    {
        if (_channelNamesCache != null) return;

        _channelNamesCache = new string[MAX_MIXER_CHANNEL + 1];
        _channelNamesCache[0] = "--";

        for (int i = 1; i< MAX_MIXER_CHANNEL + 1; i++)
        {
            _channelNamesCache[i] = i.ToString("D2"); // D2 превратит 2 в 02
        }
    }

    private void UpdateText()
    {
        if (_textMixerNumber != null) _textMixerNumber.text = _channelNamesCache[_currentChannel];
    }
}
