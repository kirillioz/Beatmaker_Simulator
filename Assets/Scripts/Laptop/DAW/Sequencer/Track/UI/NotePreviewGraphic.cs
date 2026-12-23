using UnityEngine;
using UnityEngine.UI;

// All notes in a channel preview share one mesh.
public class NotePreviewGraphic : MaskableGraphic
{
    private PatternTrackData _track;
    private int _totalSteps;

    public void SetTrack(PatternTrackData track, int totalSteps)
    {
        _track = track;
        _totalSteps = totalSteps;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (_track == null || _track.NoteCount == 0 || _totalSteps <= 0) return;

        Rect bounds = rectTransform.rect;
        int displayedSteps = Mathf.CeilToInt(_totalSteps / 16f) * 16;
        float totalTicks = displayedSteps * PatternData.TICKS_PER_STEP;
        int min = 127;
        int max = 0;
        for (int i = 0; i < _track.NoteCount; i++)
        {
            int pitch = _track.GetNote(i).midiNote;
            min = Mathf.Min(min, pitch);
            max = Mathf.Max(max, pitch);
        }

        float rowHeight = bounds.height / Mathf.Max(12, max - min + 1);
        float center = (min + max) * 0.5f;
        float lineHeight = Mathf.Clamp(rowHeight, 1.5f, 3f);
        for (int i = 0; i < _track.NoteCount; i++)
        {
            NoteData note = _track.GetNote(i);
            float start = Mathf.Clamp01(note.startTick / totalTicks);
            float end = Mathf.Clamp01((note.startTick + note.durationTicks) / totalTicks);
            if (end <= start) continue;
            float x = bounds.xMin + start * bounds.width;
            float right = bounds.xMin + end * bounds.width;
            float y = bounds.center.y + (note.midiNote - center) * rowHeight - lineHeight * 0.5f;
            int index = mesh.currentVertCount;
            UIVertex v = UIVertex.simpleVert;
            v.color = color;
            v.position = new Vector3(x, y);
            mesh.AddVert(v);
            v.position = new Vector3(x, y + lineHeight);
            mesh.AddVert(v);
            v.position = new Vector3(right, y + lineHeight);
            mesh.AddVert(v);
            v.position = new Vector3(right, y);
            mesh.AddVert(v);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
