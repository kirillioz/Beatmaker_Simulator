using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class UINoteScroller : MonoBehaviour, IPointerDownHandler, IScrollHandler, IDragHandler
{

    public static string _defaultTextRoot = "ROOT: ";
    [SerializeField] private TextMeshProUGUI _noteText;
    [SerializeField] private float _dragSensitivity = 16f; // сенса
    private float _dragAccumulator; // Накопитель пикселей
    private int _currentNote = MidiHelper.DEFAULT_NOTE;
    private int _originalNote = MidiHelper.DEFAULT_NOTE;

    public event Action<int> OnRootNoteChanged;


    // зажал мышь и возить по коврику
    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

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


    // нажал кнопку мыши 
    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        _dragAccumulator = 0f;
    }


    // навести курсор и вверх/вниз крутить
    public void OnScroll(PointerEventData eventData)
    {
        if (eventData.scrollDelta.y > 0) 
            SetNote(_currentNote + 1);

        else if (eventData.scrollDelta.y < 0) 
            SetNote(_currentNote - 1);
    }

    public void SetNote(int newNote, bool notify = true)
    {
        newNote = Mathf.Clamp(newNote, MidiHelper.MIN_NOTE_INDEX, MidiHelper.MAX_NOTE_INDEX);

        if (newNote == _currentNote) return;

        _currentNote = newNote;
        UpdateVisualText();

        if (notify) OnRootNoteChanged?.Invoke(newNote);
    }

    public void SetOriginalNote(int originalNote)
    {
        _originalNote = originalNote;
        UpdateVisualText();
    }

    public void UpdateVisualText()
    {
        bool isSameNote = (_currentNote % MidiHelper.SEMITONES_PER_OCTAVE) == (_originalNote % MidiHelper.SEMITONES_PER_OCTAVE);
        _noteText.text = isSameNote ? MidiHelper.GetRootNoteNameGreen(_currentNote) : MidiHelper.GetRootNoteName(_currentNote);
    }
}
