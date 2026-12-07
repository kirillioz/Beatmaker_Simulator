using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ScaleMenuUI : MonoBehaviour, ICloseable
{
    [SerializeField] private UIBackdrop _backdrop;
    [SerializeField] private GameObject _panelScale;
    [SerializeField] private Color _activeColor;
    [SerializeField] private Color _inactiveColor;

    [Header("Кнопка отключения лада")]
    [Tooltip("Кнопка полного отключения лада (хроматика)")]
    [SerializeField] private Button _btnOff;
    [SerializeField] private TextMeshProUGUI _txtOff;

    [Header("Кнопки тоник (12 нот)")]
    [SerializeField] private Button _btnC;
    [SerializeField] private TextMeshProUGUI _txtC;

    [SerializeField] private Button _btnCSharp;
    [SerializeField] private TextMeshProUGUI _txtCSharp;

    [SerializeField] private Button _btnD;
    [SerializeField] private TextMeshProUGUI _txtD;

    [SerializeField] private Button _btnDSharp;
    [SerializeField] private TextMeshProUGUI _txtDSharp;

    [SerializeField] private Button _btnE;
    [SerializeField] private TextMeshProUGUI _txtE;

    [SerializeField] private Button _btnF;
    [SerializeField] private TextMeshProUGUI _txtF;

    [SerializeField] private Button _btnFSharp;
    [SerializeField] private TextMeshProUGUI _txtFSharp;

    [SerializeField] private Button _btnG;
    [SerializeField] private TextMeshProUGUI _txtG;

    [SerializeField] private Button _btnGSharp;
    [SerializeField] private TextMeshProUGUI _txtGSharp;

    [SerializeField] private Button _btnA;
    [SerializeField] private TextMeshProUGUI _txtA;

    [SerializeField] private Button _btnASharp;
    [SerializeField] private TextMeshProUGUI _txtASharp;

    [SerializeField] private Button _btnB;
    [SerializeField] private TextMeshProUGUI _txtB;

    [Header("Кнопки ладов (8 ладов)")]
    [SerializeField] private Button _btnMajor;
    [SerializeField] private TextMeshProUGUI _txtMajor;

    [SerializeField] private Button _btnNaturalMinor;
    [SerializeField] private TextMeshProUGUI _txtNaturalMinor;

    [SerializeField] private Button _btnHarmonicMinor;
    [SerializeField] private TextMeshProUGUI _txtHarmonicMinor;

    [SerializeField] private Button _btnPentatonicMinor;
    [SerializeField] private TextMeshProUGUI _txtPentatonicMinor;

    [SerializeField] private Button _btnPentatonicMajor;
    [SerializeField] private TextMeshProUGUI _txtPentatonicMajor;

    [SerializeField] private Button _btnBlues;
    [SerializeField] private TextMeshProUGUI _txtBlues;

    [SerializeField] private Button _btnDorian;
    [SerializeField] private TextMeshProUGUI _txtDorian;

    [SerializeField] private Button _btnPhrygian;
    [SerializeField] private TextMeshProUGUI _txtPhrygian;

    private MidiRootNote _pendingNote = MidiRootNote.C;

    public event Action<MidiRootNote, MusicalScale> OnScaleSelected;

    public MidiRootNote CurrentNote { get; private set; } = MidiRootNote.C;
    public MusicalScale CurrentScale { get; private set; } = MusicalScale.Off;


    private void Awake()
    {
        // Кнопка OFF
        _btnOff.onClick.AddListener(HandleOffClicked);

        // 12 нот
        _btnC.onClick.AddListener(OnCClicked);
        _btnCSharp.onClick.AddListener(OnCSharpClicked);
        _btnD.onClick.AddListener(OnDClicked);
        _btnDSharp.onClick.AddListener(OnDSharpClicked);
        _btnE.onClick.AddListener(OnEClicked);
        _btnF.onClick.AddListener(OnFClicked);
        _btnFSharp.onClick.AddListener(OnFSharpClicked);
        _btnG.onClick.AddListener(OnGClicked);
        _btnGSharp.onClick.AddListener(OnGSharpClicked);
        _btnA.onClick.AddListener(OnAClicked);
        _btnASharp.onClick.AddListener(OnASharpClicked);
        _btnB.onClick.AddListener(OnBClicked);

        // 8 ладов
        _btnMajor.onClick.AddListener(OnMajorClicked);
        _btnNaturalMinor.onClick.AddListener(OnNaturalMinorClicked);
        _btnHarmonicMinor.onClick.AddListener(OnHarmonicMinorClicked);
        _btnPentatonicMinor.onClick.AddListener(OnPentatonicMinorClicked);
        _btnPentatonicMajor.onClick.AddListener(OnPentatonicMajorClicked);
        _btnBlues.onClick.AddListener(OnBluesClicked);
        _btnDorian.onClick.AddListener(OnDorianClicked);
        _btnPhrygian.onClick.AddListener(OnPhrygianClicked);
    }

    private void OnDestroy()
    {
        // Отписка OFF
        _btnOff.onClick.RemoveListener(HandleOffClicked);

        // Отписка 12 нот
        _btnC.onClick.RemoveListener(OnCClicked);
        _btnCSharp.onClick.RemoveListener(OnCSharpClicked);
        _btnD.onClick.RemoveListener(OnDClicked);
        _btnDSharp.onClick.RemoveListener(OnDSharpClicked);
        _btnE.onClick.RemoveListener(OnEClicked);
        _btnF.onClick.RemoveListener(OnFClicked);
        _btnFSharp.onClick.RemoveListener(OnFSharpClicked);
        _btnG.onClick.RemoveListener(OnGClicked);
        _btnGSharp.onClick.RemoveListener(OnGSharpClicked);
        _btnA.onClick.RemoveListener(OnAClicked);
        _btnASharp.onClick.RemoveListener(OnASharpClicked);
        _btnB.onClick.RemoveListener(OnBClicked);

        // Отписка 8 ладов
        _btnMajor.onClick.RemoveListener(OnMajorClicked);
        _btnNaturalMinor.onClick.RemoveListener(OnNaturalMinorClicked);
        _btnHarmonicMinor.onClick.RemoveListener(OnHarmonicMinorClicked);
        _btnPentatonicMinor.onClick.RemoveListener(OnPentatonicMinorClicked);
        _btnPentatonicMajor.onClick.RemoveListener(OnPentatonicMajorClicked);
        _btnBlues.onClick.RemoveListener(OnBluesClicked);
        _btnDorian.onClick.RemoveListener(OnDorianClicked);
        _btnPhrygian.onClick.RemoveListener(OnPhrygianClicked);
    }

    // Обработчики 12 нот
    private void OnCClicked() => SelectRootNote(MidiRootNote.C);
    private void OnCSharpClicked() => SelectRootNote(MidiRootNote.CSharp);
    private void OnDClicked() => SelectRootNote(MidiRootNote.D);
    private void OnDSharpClicked() => SelectRootNote(MidiRootNote.DSharp);
    private void OnEClicked() => SelectRootNote(MidiRootNote.E);
    private void OnFClicked() => SelectRootNote(MidiRootNote.F);
    private void OnFSharpClicked() => SelectRootNote(MidiRootNote.FSharp);
    private void OnGClicked() => SelectRootNote(MidiRootNote.G);
    private void OnGSharpClicked() => SelectRootNote(MidiRootNote.GSharp);
    private void OnAClicked() => SelectRootNote(MidiRootNote.A);
    private void OnASharpClicked() => SelectRootNote(MidiRootNote.ASharp);
    private void OnBClicked() => SelectRootNote(MidiRootNote.B);

    // Обработчики 8 ладов
    private void OnMajorClicked() => SelectScale(MusicalScale.Major);
    private void OnNaturalMinorClicked() => SelectScale(MusicalScale.NaturalMinor);
    private void OnHarmonicMinorClicked() => SelectScale(MusicalScale.HarmonicMinor);
    private void OnPentatonicMinorClicked() => SelectScale(MusicalScale.PentatonicMinor);
    private void OnPentatonicMajorClicked() => SelectScale(MusicalScale.PentatonicMajor);
    private void OnBluesClicked() => SelectScale(MusicalScale.Blues);
    private void OnDorianClicked() => SelectScale(MusicalScale.Dorian);
    private void OnPhrygianClicked() => SelectScale(MusicalScale.Phrygian);

    private void Start()
    {
        HighlightRoots(CurrentNote, CurrentScale == MusicalScale.Off);
        HighlightScales(CurrentScale);
    }


    public void Open()
    {
        gameObject.SetActive(true);
        _panelScale.SetActive(false);
        if (_backdrop != null) _backdrop.Show(this);

        HighlightRoots(CurrentNote, CurrentScale == MusicalScale.Off);
        HighlightScales(CurrentScale);
    }

    public void Close()
    {
        gameObject.SetActive(false);
        _panelScale.SetActive(false);
        if (_backdrop != null) _backdrop.Hide();
    }

    public void Toggle()
    {
        if (gameObject.activeSelf) Close();
        else Open();
    }

    private void HandleOffClicked()
    {
        CurrentScale = MusicalScale.Off;
        OnScaleSelected?.Invoke(CurrentNote, MusicalScale.Off);
        HighlightRoots(CurrentNote, isOff: true);

        Close();
    }


    private void SelectRootNote(MidiRootNote note)
    {
        _pendingNote = note;
        _panelScale.SetActive(true);
        HighlightRoots(note, isOff: false);
    }

    private void SelectScale(MusicalScale scale)
    {
        CurrentNote = _pendingNote;
        CurrentScale = scale;

        HighlightScales(scale);

        OnScaleSelected?.Invoke(CurrentNote, CurrentScale);
        Close();
    }

    private void HighlightRoots(MidiRootNote activeNote, bool isOff)
    {
        _txtOff.color = isOff ? _activeColor : _inactiveColor;

        _txtC.color = (!isOff && activeNote == MidiRootNote.C) ? _activeColor : _inactiveColor;
        _txtCSharp.color = (!isOff && activeNote == MidiRootNote.CSharp) ? _activeColor : _inactiveColor;
        _txtD.color = (!isOff && activeNote == MidiRootNote.D) ? _activeColor : _inactiveColor;
        _txtDSharp.color = (!isOff && activeNote == MidiRootNote.DSharp) ? _activeColor : _inactiveColor;
        _txtE.color = (!isOff && activeNote == MidiRootNote.E) ? _activeColor : _inactiveColor;
        _txtF.color = (!isOff && activeNote == MidiRootNote.F) ? _activeColor : _inactiveColor;
        _txtFSharp.color = (!isOff && activeNote == MidiRootNote.FSharp) ? _activeColor : _inactiveColor;
        _txtG.color = (!isOff && activeNote == MidiRootNote.G) ? _activeColor : _inactiveColor;
        _txtGSharp.color = (!isOff && activeNote == MidiRootNote.GSharp) ? _activeColor : _inactiveColor;
        _txtA.color = (!isOff && activeNote == MidiRootNote.A) ? _activeColor : _inactiveColor;
        _txtASharp.color = (!isOff && activeNote == MidiRootNote.ASharp) ? _activeColor : _inactiveColor;
        _txtB.color = (!isOff && activeNote == MidiRootNote.B) ? _activeColor : _inactiveColor;
    }

    private void HighlightScales(MusicalScale activeScale)
    {
        _txtMajor.color = (activeScale == MusicalScale.Major) ? _activeColor : _inactiveColor;
        _txtNaturalMinor.color = (activeScale == MusicalScale.NaturalMinor) ? _activeColor : _inactiveColor;
        _txtHarmonicMinor.color = (activeScale == MusicalScale.HarmonicMinor) ? _activeColor : _inactiveColor;
        _txtPentatonicMinor.color = (activeScale == MusicalScale.PentatonicMinor) ? _activeColor : _inactiveColor;
        _txtPentatonicMajor.color = (activeScale == MusicalScale.PentatonicMajor) ? _activeColor : _inactiveColor;
        _txtBlues.color = (activeScale == MusicalScale.Blues) ? _activeColor : _inactiveColor;
        _txtDorian.color = (activeScale == MusicalScale.Dorian) ? _activeColor : _inactiveColor;
        _txtPhrygian.color = (activeScale == MusicalScale.Phrygian) ? _activeColor : _inactiveColor;
    }
}
