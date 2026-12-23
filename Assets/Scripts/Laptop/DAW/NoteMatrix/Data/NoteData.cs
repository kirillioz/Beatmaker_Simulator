
[System.Serializable]
public struct NoteData
{
    public int startTick; // начало ноты
    public int durationTicks; // длина ноты
    public int midiNote; // номер клавиши 0..127
    public float velocity;
    public float pan;
    public float finePitch;

    public NoteData(int startTick, int durationTicks, int midiNote, float velocity = 0.8f, float pan = 0f)
    {
        this.startTick = startTick; // положили в поле конкретного экземпляра startTick временную переменную из конструктора startTick
        this.durationTicks = durationTicks;
        this.midiNote = midiNote;
        this.velocity = velocity;
        this.pan = pan;
        finePitch = 0f;
    }
}
