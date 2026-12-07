using System;
[System.Serializable]
public class TrackSettings
{
    public float pitch = 0f;
    public float pan = 0f;          // От -1.0 (лево) до +1.0 (право)
    public float outVolume = 0.8f;  // От 0.0 до 1.0 (или 1.25 с бустом)
    public float start = 0f;
    public float length = 1f;
    public bool isReversed = false;

    public int mixerChannel = 0;
    public int rootNote = 60; // C5; C#5 - 61...
    public int detectedRootNote = MidiHelper.DEFAULT_NOTE;

    public void CopyFrom(TrackSettings source)
    {
        pitch = source.pitch;
        pan = source.pan;
        outVolume = source.outVolume;
        start = source.start;
        length = source.length;
        isReversed = source.isReversed;
        mixerChannel = source.mixerChannel;
        rootNote = source.rootNote;
        detectedRootNote = source.detectedRootNote;
    }
}