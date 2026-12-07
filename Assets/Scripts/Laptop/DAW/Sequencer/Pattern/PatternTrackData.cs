[System.Serializable]
public class PatternTrackData
{
    public bool[] steps = new bool[PatternData.MAX_STEPS];

    public const int MAX_NOTES = 256;
    private NoteData[] _notes = new NoteData[MAX_NOTES];
    private int _noteCount = 0;
    private bool _isMatrixMode = false;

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

        _notes[indexNote] = _notes[_noteCount - 1];
        _noteCount--;
    }

    public void ClearAllNotes()
    {
        _noteCount = 0;
        System.Array.Clear(_notes, 0, steps.Length);
    }

    public NoteData GetNote(int indexNote)
    {
        if (indexNote < 0 || indexNote >= _noteCount) return default;

        else return _notes[indexNote];
    }
}