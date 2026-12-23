using UnityEngine;

public class WaveformCursorUI : MonoBehaviour
{
    [SerializeField] private RectTransform _cursorRect;
    [SerializeField] private RectTransform _trackArea;
    [SerializeField] private AudioSource _audioSource;

    private void Update()
    {
        if (_audioSource != null && _audioSource.isPlaying && _audioSource.clip != null)
        {
            // ЗВУК ИГРАЕТ: если полоска еще выключена — включаем ее
            if (!_cursorRect.gameObject.activeSelf)
            {
                _cursorRect.gameObject.SetActive(true);
            }

            if (_audioSource.clip.samples <= 0) return;
            float progress = (float)_audioSource.timeSamples / _audioSource.clip.samples;
            float x = progress * _trackArea.rect.width;
            _cursorRect.anchoredPosition = new Vector2(x, _cursorRect.anchoredPosition.y);
        }
        else
        {
            // ЗВУК НЕ ИГРАЕТ: если полоска все еще включена — прячем ее
            if (_cursorRect.gameObject.activeSelf)
            {
                _cursorRect.gameObject.SetActive(false);
            }
        }
    }

    private void Awake()
    {
        _cursorRect.gameObject.SetActive(false);
    }
}
