
using UnityEngine;

public class PatternNoteService
{
    public void SyncStepsToNote(PatternTrackData track, int rootNote)
    {
        if (track == null || track.IsMatrixMode == true) return;

        track.ClearAllNotes();

        for (int i = 0; i < track.steps.Length; i++)
        {
            if (track.steps[i]) // активный шаг в сетке
            {
                int startTick = i * PatternData.TICKS_PER_STEP;
                NoteData newNote = new NoteData(startTick, PatternData.TICKS_PER_STEP, rootNote);

                track.AddNote(newNote);
            }
        }
    }

    public int GetSnapTicks(GridSnapMode snapMode)
    {
        switch (snapMode)
        {
            case GridSnapMode.Bar:
                return PatternData.TICKS_PER_BEAT * 4;

            case GridSnapMode.Quarter:
                return PatternData.TICKS_PER_BEAT;

            case GridSnapMode.Eighth:
                return PatternData.TICKS_PER_BEAT / 2;

            case GridSnapMode.Sixteenth:
                return PatternData.TICKS_PER_STEP;

            case GridSnapMode.Triplet:
                return PatternData.TICKS_PER_BEAT / 3;

            case GridSnapMode.Sextuplet:
                return PatternData.TICKS_PER_BEAT / 6;

            case GridSnapMode.None:
                default:
                    return 1;
                
        }
    }

    // Магнит шагов, принимает сырой тик и преобразует их в математически верные для других методов,
    // исключая бесконечные дроби.
    // Отвечает за перетаскивание, растягивание длины и клик ноты в нужное место
    public int SnapTick(int rawTick, GridSnapMode snapMode)
    {
        if (rawTick <= 0) return 0;
        int snapTicks = GetSnapTicks(snapMode);

        if (snapTicks <= 1) return rawTick;

        // Ближайший индекс чтобы примагнитить
        return rawTick / snapTicks * snapTicks;
    }


    // Метод для нахождения ноты в точке, если нота найдена, вернуть ее номер
    public int FindNoteIndexAt(PatternTrackData track, int tick, int midiNote)
    {
        if (track == null) return -1;

        for (int i = 0; i < track.NoteCount; i++)
        {
            NoteData note = track.GetNote(i);
            if (note.midiNote == midiNote && tick >= note.startTick && tick < note.startTick + note.durationTicks)
            {
                return i;
            }
        }

        return -1;
    }

    public bool TryAddNote(PatternTrackData track, int rawTick, int midiNote, int durationTicks, GridSnapMode snapMode, int totalTicks)
    {
        if (track == null) return false;

        int startTick = SnapTick(rawTick, snapMode);

        if (startTick >= totalTicks || durationTicks <= 0 || midiNote < 0 || midiNote > 127) return false;
        durationTicks = Mathf.Min(durationTicks, totalTicks - startTick);

        if (FindNoteIndexAt(track, startTick, midiNote) != -1) return false;

        NoteData note = new NoteData(startTick, durationTicks, midiNote);
        bool added = track.AddNote(note);

        if (added)
        {
            track.SetMatrixMode(true);
            return true;
        }

        return false;
    }

    public bool TryRemoveNoteAt(PatternTrackData track, int tick, int midiNote)
    {
        if (track == null) return false;

        int index = FindNoteIndexAt(track, tick, midiNote);
        if (index == -1) return false;

        track.RemoveNote(index);

        track.SetMatrixMode(true);

        return true;

    }
}
