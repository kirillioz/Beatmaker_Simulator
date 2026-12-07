public static class ScaleHelper
{
    public const int NOTES_IN_OCTAVE = 12;

    public static bool IsNoteInScale(int midiNote, MidiRootNote root, MusicalScale scale)
    {
        if (scale == MusicalScale.Off) return true;

        int semitone = (midiNote - (int)root) % NOTES_IN_OCTAVE;
        if (semitone < 0) semitone += NOTES_IN_OCTAVE;

        int mask = GetScaleMask(scale);
        return (mask & (1 << semitone)) != 0;
    }

    private static int GetScaleMask(MusicalScale scale)
    {
        switch (scale)
        {
            case MusicalScale.Major:
                return (1 << 0) | (1 << 2) | (1 << 4) | (1 << 5) | (1 << 7) | (1 << 9) | (1 << 11);

            case MusicalScale.NaturalMinor:
                return (1 << 0) | (1 << 2) | (1 << 3) | (1 << 5) | (1 << 7) | (1 << 8) | (1 << 10);

            case MusicalScale.HarmonicMinor:
                return (1 << 0) | (1 << 2) | (1 << 3) | (1 << 5) | (1 << 7) | (1 << 8) | (1 << 11);

            case MusicalScale.PentatonicMinor:
                return (1 << 0) | (1 << 3) | (1 << 5) | (1 << 7) | (1 << 10);

            case MusicalScale.PentatonicMajor:
                return (1 << 0) | (1 << 2) | (1 << 4) | (1 << 7) | (1 << 9);

            case MusicalScale.Blues:
                return (1 << 0) | (1 << 3) | (1 << 5) | (1 << 6) | (1 << 7) | (1 << 10);

            case MusicalScale.Dorian:
                return (1 << 0) | (1 << 2) | (1 << 3) | (1 << 5) | (1 << 7) | (1 << 9) | (1 << 10);

            case MusicalScale.Phrygian:
                return (1 << 0) | (1 << 1) | (1 << 3) | (1 << 5) | (1 << 7) | (1 << 8) | (1 << 10);

            default:
                return ~0; // Все биты включены (все ноты подходят)
        }
    }
}
