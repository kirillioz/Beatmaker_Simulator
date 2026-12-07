using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SnapMenuUI : MonoBehaviour, ICloseable
{
    [Header("Backdrop")]
    [SerializeField] private UIBackdrop _backdrop;

    [Header("Выбор режима сетки")]
    [SerializeField] private Button _btnNoneMode;
    [SerializeField] private Button _btnBarMode;
    [SerializeField] private Button _btnQuarterMode;
    [SerializeField] private Button _btnEighthMode;
    [SerializeField] private Button _btnSixteenthMode;
    [SerializeField] private Button _btnTripletMode;
    [SerializeField] private Button _btnSextupletMode;

    [Header("Тексты кнопок для подсветки")]
    [SerializeField] private TextMeshProUGUI _txtNone;
    [SerializeField] private TextMeshProUGUI _txtBar;
    [SerializeField] private TextMeshProUGUI _txtQuarter;
    [SerializeField] private TextMeshProUGUI _txtEighth;
    [SerializeField] private TextMeshProUGUI _txtSixteenth;
    [SerializeField] private TextMeshProUGUI _txtTriplet;
    [SerializeField] private TextMeshProUGUI _txtSextuplet;

    [Header("Цвета")]
    [SerializeField] private Color _activeColor = Color.green;
    [SerializeField] private Color _inactiveColor = Color.gray;

    public event Action<GridSnapMode> OnSnapSelected;

    private void Awake()
    {
        _btnNoneMode.onClick.AddListener(OnNoneClicked);
        _btnBarMode.onClick.AddListener(OnBarClicked);
        _btnQuarterMode.onClick.AddListener(OnQuarterClicked);
        _btnEighthMode.onClick.AddListener(OnEighthClicked);
        _btnSixteenthMode.onClick.AddListener(OnSixteenthClicked);
        _btnTripletMode.onClick.AddListener(OnTripletClicked);
        _btnSextupletMode.onClick.AddListener(OnSextupletClicked);
    }

    private void OnDestroy()
    {
        _btnNoneMode.onClick.RemoveListener(OnNoneClicked);
        _btnBarMode.onClick.RemoveListener(OnBarClicked);
        _btnQuarterMode.onClick.RemoveListener(OnQuarterClicked);
        _btnEighthMode.onClick.RemoveListener(OnEighthClicked);
        _btnSixteenthMode.onClick.RemoveListener(OnSixteenthClicked);
        _btnTripletMode.onClick.RemoveListener(OnTripletClicked);
        _btnSextupletMode.onClick.RemoveListener(OnSextupletClicked);
    }

    private void OnNoneClicked() => SelectMode(GridSnapMode.None);
    private void OnBarClicked() => SelectMode(GridSnapMode.Bar);
    private void OnQuarterClicked() => SelectMode(GridSnapMode.Quarter);
    private void OnEighthClicked() => SelectMode(GridSnapMode.Eighth);
    private void OnSixteenthClicked() => SelectMode(GridSnapMode.Sixteenth);
    private void OnTripletClicked() => SelectMode(GridSnapMode.Triplet);
    private void OnSextupletClicked() => SelectMode(GridSnapMode.Sextuplet);

    private void Start()
    {
        HighlightActive(GridSnapMode.Sixteenth);
    }

    public void Open()
    {
        gameObject.SetActive(true);
        _backdrop.Show(this);
    }

    public void Close()
    {
        gameObject.SetActive(false);
        _backdrop.Hide();
    }

    public void Toggle()
    {
        if (gameObject.activeSelf)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    private void SelectMode(GridSnapMode mode)
    {
        HighlightActive(mode);
        OnSnapSelected?.Invoke(mode);
        Close();
    }

    public void HighlightActive(GridSnapMode activeMode)
    {
        _txtNone.color = (activeMode == GridSnapMode.None) ? _activeColor : _inactiveColor;
        _txtBar.color = (activeMode == GridSnapMode.Bar) ? _activeColor : _inactiveColor;
        _txtQuarter.color = (activeMode == GridSnapMode.Quarter) ? _activeColor : _inactiveColor;
        _txtEighth.color = (activeMode == GridSnapMode.Eighth) ? _activeColor : _inactiveColor;
        _txtSixteenth.color = (activeMode == GridSnapMode.Sixteenth) ? _activeColor : _inactiveColor;
        _txtTriplet.color = (activeMode == GridSnapMode.Triplet) ? _activeColor : _inactiveColor;
        _txtSextuplet.color = (activeMode == GridSnapMode.Sextuplet) ? _activeColor : _inactiveColor;
    }
}
