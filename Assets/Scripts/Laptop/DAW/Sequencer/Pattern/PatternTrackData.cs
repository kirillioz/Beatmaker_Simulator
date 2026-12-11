using System;

[Serializable]
public class PatternTrackData
{
    public bool[] steps = new bool[PatternData.MAX_STEPS];

    public const int MAX_NOTES = 256;

    private readonly NoteData[] _notes = new NoteData[MAX_NOTES];
    private int _noteCount;
    private bool _isMatrixMode;

    public int NoteCount => _noteCount;
    public bool IsMatrixMode => _isMatrixMode;

    public void SetMatrixMode(bool matrixMode)
    {
        _isMatrixMode = matrixMode;
    }

    public bool AddNote(NoteData note)
    {
        if (_noteCount >= MAX_NOTES) return false;

        _notes[_noteCount] = note;
        _noteCount++;
        return true;
    }

    public void UpdateNote(int indexNote, NoteData note)
    {
        if (indexNote < 0 || indexNote >= _noteCount) return;

        _notes[indexNote] = note;
    }

    public void RemoveNote(int indexNote)
    {
        if (indexNote < 0 || indexNote >= _noteCount) return;

        int lastIndex = _noteCount - 1;
        _notes[indexNote] = _notes[lastIndex];
        _notes[lastIndex] = default;
        _noteCount--;
    }

    public void ClearAllNotes()
    {
        Array.Clear(_notes, 0, _notes.Length);
        _noteCount = 0;
    }

    public NoteData GetNote(int indexNote)
    {
        if (indexNote < 0 || indexNote >= _noteCount) return default;

        return _notes[indexNote];
    }
}
