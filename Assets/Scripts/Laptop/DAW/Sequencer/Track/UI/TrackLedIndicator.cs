using UnityEngine;
using UnityEngine.UI;

public class TrackLedIndicator : MonoBehaviour
{
    [SerializeField] private Image _image;
    [SerializeField] private float _fadeDuration = 0.15f;

    private float _currentTimer = 0f;
    private bool _isFlashing = false;

    private void Awake()
    {
        if (_image == null) _image = GetComponent<Image>();
        ResetVisual();
    }

    private void OnDisable()
    {
        ResetVisual();
    }

    public void Flash()
    {
        if (_image == null) return;

        _image.enabled = true;
        Color c = _image.color;
        c.a = 1.0f;
        _image.color = c;

        _currentTimer = _fadeDuration;
        _isFlashing = true;
    }

    private void Update()
    {
        if (!_isFlashing) return;

        _currentTimer -= Time.unscaledDeltaTime;

        if (_currentTimer <= 0f)
        {
            ResetVisual();
        }
        else
        {
            Color c = _image.color;
            c.a = _currentTimer / _fadeDuration;
            _image.color = c;
        }
    }

    private void ResetVisual()
    {
        _isFlashing = false;
        if (_image != null)
        {
            Color c = _image.color;
            c.a = 0f;
            _image.color = c;
            _image.enabled = false;
        }
    }
}