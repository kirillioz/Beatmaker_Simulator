using UnityEngine;

public static class MidiHelper
{
    public const int MIN_NOTE_INDEX = 0;
    public const int MAX_NOTE_INDEX = 127;
    public const int DEFAULT_NOTE = 60; // c5
    public const int SEMITONES_PER_OCTAVE = 12;
    public const string SWAMP_GREEN_HEX = "#00FF44";

    // для констант не пишем readonly, для массивов пишем, чтобы никто не удалял их, но мог менять значение _notes[60] = "C5";
    private static readonly string[] _notes = new string[MAX_NOTE_INDEX + 1];
    private static readonly string[] _rootNotes = new string[MAX_NOTE_INDEX + 1];
    private static readonly string[] _rootNotesGreen = new string[MAX_NOTE_INDEX + 1];

    private static readonly string[] _NotesInOctave = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };

    static MidiHelper()
    {
        for (int i = MIN_NOTE_INDEX; i <= MAX_NOTE_INDEX; i++)
        {
            string noteName = _NotesInOctave[i % SEMITONES_PER_OCTAVE];
            int octave = i / SEMITONES_PER_OCTAVE;
            _notes[i] = noteName + octave;
            _rootNotes[i] = "ROOT: " + noteName + octave;
            _rootNotesGreen[i] = $"ROOT: <color={SWAMP_GREEN_HEX}>{noteName}</color>{octave}";
        }
    }

    public static string GetNoteName(int noteIndex)
    {
        int safeIndex = Mathf.Clamp(noteIndex, MIN_NOTE_INDEX, MAX_NOTE_INDEX);

        return _notes[safeIndex];
    }

    public static string GetRootNoteName(int noteIndex)
    {
        int safeIndex = Mathf.Clamp(noteIndex, MIN_NOTE_INDEX, MAX_NOTE_INDEX);
        return _rootNotes[safeIndex];
    }

    public static string GetRootNoteNameGreen(int noteIndex)
    {
        int safeIndex = Mathf.Clamp(noteIndex, MIN_NOTE_INDEX, MAX_NOTE_INDEX);
        return _rootNotesGreen[safeIndex];
    }

    public static float PitchFromNotes(int targetNote, int rootNote)
    {
        int difference = targetNote - rootNote;

        return Mathf.Pow(2f, difference / (float)SEMITONES_PER_OCTAVE);
    }
}
