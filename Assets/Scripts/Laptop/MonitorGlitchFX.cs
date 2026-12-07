using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class MonitorGlitchFX : MonoBehaviour
{
    [Header("Слои экрана")]
    [SerializeField] private RawImage _noiseLayer;
    [SerializeField] private RectTransform _glitchScanline;
    [SerializeField] private RectTransform _screenContainer;
    [SerializeField] private SplashScreenController _splash;

    [SerializeField] private float _noiseSpeed = 0.05f;
    private float _splashGlitchDuration = 0.5f;
    private float _splashGlitchForce = 8f;

    private WaitForSeconds _noiseWait;

    private Vector2 _defaultScreenPos;
    private GameObject _scanlineObj; // Закешированный объект полоски
    private bool _isGlitching = false;

    private void Start()
    {
        if (_screenContainer != null)
            _defaultScreenPos = _screenContainer.anchoredPosition;

        if (_glitchScanline != null)
        {
            _scanlineObj = _glitchScanline.gameObject; // Кешируем один раз на старте
            _scanlineObj.SetActive(false);
        }

        _noiseWait = new WaitForSeconds(_noiseSpeed);

        StartCoroutine(NoiseRoutine());
    }

    private void OnEnable()
    {
        if (_splash != null)
        {
            _splash.OnSplashStarted += OnSplashStarted;
        }
    }

    private void OnDisable()
    {
        if (_splash != null)
        {
            _splash.OnSplashStarted -= OnSplashStarted;
        }
    }

    private void OnSplashStarted()
    {
        TriggerGlitch(_splashGlitchDuration, _splashGlitchForce);
    }

    public void TriggerGlitch(float duration, float force)
    {
        if (!_isGlitching)
        {
            _isGlitching = true;
            StartCoroutine(HeavyGlitchRoutine(duration, force));
        }
    }

    private IEnumerator NoiseRoutine()
    {
        while (true)
        {
            if (_noiseLayer != null)
            {
                float randomX = Random.Range(0f, 100f);
                float randomY = Random.Range(0f, 100f);
                _noiseLayer.uvRect = new Rect(randomX, randomY, 1, 1);
                yield return _noiseWait;
            }
            else
            {
                yield return null;
            }
        }
    }

    private IEnumerator HeavyGlitchRoutine(float duration, float force)
    {
        float timer = 0f;
        float scanlineY = 300f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            float progress = timer / duration;
            float currentForce = Mathf.Lerp(force, 0, progress);

            float randomX = Random.Range(-currentForce * 0.5f, currentForce * 0.5f);
            float randomY = Random.Range(-currentForce * 0.3f, currentForce * 0.3f); // По Y трясем чуть слабее, чтобы не укачивало

            // 1. Трясем относительно БАЗОВОЙ позиции:
            if (_screenContainer != null)
                _screenContainer.anchoredPosition = _defaultScreenPos + new Vector2(randomX, randomY);

            // 2. Импульсно включаем/выключаем полоску через закешированную переменную:
            if (_scanlineObj != null)
            {
                // Полоса видна почти всегда во время удара (шанс 75%)
                bool showBar = Random.value < 0.75f;
                _scanlineObj.SetActive(showBar);

                if (showBar)
                {
                    // Смещаем полосу вниз на каждом шаге
                    scanlineY -= Random.Range(180f, 320f);

                    // Если улетела за нижний край экрана (-300) — кидаем снова наверх (+300)
                    if (scanlineY < -300f)
                        scanlineY = 300f;

                    _glitchScanline.anchoredPosition = new Vector2(0, scanlineY);
                }
            }

            yield return new WaitForSeconds(Random.Range(0.01f, 0.025f));
        }

        // Финал: возвращаем все в состояние покоя
        if (_screenContainer != null)
            _screenContainer.anchoredPosition = _defaultScreenPos;

        if (_scanlineObj != null)
            _scanlineObj.SetActive(false);

        _isGlitching = false;
    }
}