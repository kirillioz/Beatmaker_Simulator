using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class UINoteScroller : MonoBehaviour,
    IPointerDownHandler,
    IScrollHandler,
    IDragHandler
{
    public static string _defaultTextRoot = "ROOT: ";

    [SerializeField] private TextMeshProUGUI _noteText;
    [SerializeField] private float _dragSensitivity = 16f;

    private float _dragAccumulator;
    private int _currentNote = MidiHelper.DEFAULT_NOTE;
    private int _originalNote = MidiHelper.DEFAULT_NOTE;

    private bool _showingStatus;
    private bool _blockInput;

    public event Action<int> OnRootNoteChanged;

    public void OnDrag(PointerEventData eventData)
    {
        if (_blockInput ||
            eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        _dragAccumulator += eventData.delta.y;

        if (_dragAccumulator >= _dragSensitivity)
        {
            SetNote(_currentNote + 1);
            _dragAccumulator -= _dragSensitivity;
        }
        else if (_dragAccumulator <= -_dragSensitivity)
        {
            SetNote(_currentNote - 1);
            _dragAccumulator += _dragSensitivity;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_blockInput ||
            eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        _dragAccumulator = 0f;
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (_blockInput)
            return;

        if (eventData.scrollDelta.y > 0)
            SetNote(_currentNote + 1);
        else if (eventData.scrollDelta.y < 0)
            SetNote(_currentNote - 1);
    }

    public void SetNote(int newNote, bool notify = true)
    {
        newNote = Mathf.Clamp(
            newNote,
            MidiHelper.MIN_NOTE_INDEX,
            MidiHelper.MAX_NOTE_INDEX
        );

        bool changed = newNote != _currentNote;
        bool wasShowingStatus = _showingStatus;

        _currentNote = newNote;
        _showingStatus = false;
        _blockInput = false;

        if (changed || wasShowingStatus)
            UpdateVisualText();

        if (notify && changed)
            OnRootNoteChanged?.Invoke(newNote);
    }

    public void SetOriginalNote(int originalNote)
    {
        _originalNote = Mathf.Clamp(
            originalNote,
            MidiHelper.MIN_NOTE_INDEX,
            MidiHelper.MAX_NOTE_INDEX
        );

        if (!_showingStatus)
            UpdateVisualText();
    }

    public void ShowStatus(string status, bool blockInput)
    {
        _showingStatus = true;
        _blockInput = blockInput;

        if (_noteText != null)
            _noteText.text = status;
    }

    public void UpdateVisualText()
    {
        if (_noteText == null || _showingStatus)
            return;

        bool isSameNote =
            (_currentNote % MidiHelper.SEMITONES_PER_OCTAVE) ==
            (_originalNote % MidiHelper.SEMITONES_PER_OCTAVE);

        _noteText.text = isSameNote
            ? MidiHelper.GetRootNoteNameGreen(_currentNote)
            : MidiHelper.GetRootNoteName(_currentNote);
    }
}
