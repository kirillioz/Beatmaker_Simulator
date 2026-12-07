using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class UIRetroNeonElement : MonoBehaviour
{
    [SerializeField] private Color _neonColor = new Color(1f, 0.55f, 0f);

    [SerializeField] private Image _bgImage;
    [SerializeField] private TextMeshProUGUI _label;
    [SerializeField] private Outline _outline;

    private Coroutine _flickerRoutine;

    private void Awake()
    {
        AutoFindComponents();
    }

    private void AutoFindComponents()
    {
        if (_bgImage == null) _bgImage = GetComponentInChildren<Image>();
        if (_label == null) _label = GetComponentInChildren<TextMeshProUGUI>();
        if (_outline == null) _outline = GetComponentInChildren<Outline>();

        if (_label != null) _neonColor = _label.color;
    }

    private void Reset()
    {
        AutoFindComponents();
    }

    private void ApplyColors(Color outlineColor, Color bgColor, Color textColor)
    {
        if (_outline != null) _outline.effectColor = outlineColor;
        if (_bgImage != null) _bgImage.color = bgColor;
        if (_label != null) _label.color = textColor;
    }

    private Color GetActiveBgColor()
    {
        return new Color(_neonColor.r * 0.2f, _neonColor.g * 0.2f, _neonColor.b * 0.2f, 1f);
    }

    private Color GetSparkColor()
    {
        return Color.Lerp(_neonColor, Color.white, 0.65f);
    }

    private Color GetInactiveColor()
    {
        Color darkPlastic = new Color(0.25f, 0.28f, 0.32f, 1f);
        return Color.Lerp(darkPlastic, _neonColor, 0.12f);
    }

    public void SetState(bool isActive, bool animate = true)
    {
        if (_flickerRoutine != null)
        {
            StopCoroutine(_flickerRoutine);
            _flickerRoutine = null;
        }

        if (!isActive)
        {
            if (animate)
            {
                // Запускаем красивое остывание лампы
                _flickerRoutine = StartCoroutine(ExtinctionRoutine());
            }
            else
            {
                ApplyColors(GetInactiveColor(), new Color(0.12f, 0.12f, 0.12f, 1f), GetInactiveColor());
            }
        }
        else
        {
            if (animate)
            {
                _flickerRoutine = StartCoroutine(IgnitionRoutine());
            }
            else
            {
                ApplyColors(_neonColor, GetActiveBgColor(), _neonColor);
            }
        }
    }

    private IEnumerator IgnitionRoutine()
    {
        // 1. Первая мощная вспышка (белая искра)
        ApplyColors(GetSparkColor(), GetActiveBgColor(), GetSparkColor());
        yield return new WaitForSeconds(0.08f);

        // 2. Глубокая просадка напряжения (почти погасла)
        ApplyColors(GetInactiveColor(), new Color(0.12f, 0.12f, 0.12f, 1f), GetInactiveColor());
        yield return new WaitForSeconds(0.06f);

        // 3. Вторая вспышка тока
        ApplyColors(GetSparkColor(), GetActiveBgColor(), GetSparkColor());
        yield return new WaitForSeconds(0.05f);

        // 4. Микро-падение перед стабилизацией
        ApplyColors(GetInactiveColor(), new Color(0.12f, 0.12f, 0.12f, 1f), GetInactiveColor());
        yield return new WaitForSeconds(0.03f);

        // 5. Ровный уверенный неон
        ApplyColors(_neonColor, GetActiveBgColor(), _neonColor);
        _flickerRoutine = null;
    }

    private IEnumerator ExtinctionRoutine()
    {
        // 1. Ток отключился: лампа резко падает до тусклого оранжевого тления
        Color dyingEmber = Color.Lerp(GetInactiveColor(), _neonColor, 0.35f);
        ApplyColors(dyingEmber, GetActiveBgColor(), dyingEmber);
        yield return new WaitForSeconds(0.07f);

        // 2. Предсмертный разряд конденсатора (короткая слабая вспышка)
        Color lastSpark = Color.Lerp(_neonColor, Color.white, 0.3f);
        ApplyColors(lastSpark, GetActiveBgColor(), lastSpark);
        yield return new WaitForSeconds(0.04f);

        // 3. Лампа окончательно погасла и остыла в серый пластик
        ApplyColors(GetInactiveColor(), new Color(0.12f, 0.12f, 0.12f, 1f), GetInactiveColor());
        _flickerRoutine = null;
    }

    private void OnDisable()
    {
        if (_flickerRoutine != null)
        {
            StopCoroutine(_flickerRoutine);
            _flickerRoutine = null;
        }
    }

    private bool _testIsLit;

    [ContextMenu("Тест: Переключить свет")]
    public void Toggle()
    {
        _testIsLit = !_testIsLit;
        SetState(_testIsLit);
    }
}
