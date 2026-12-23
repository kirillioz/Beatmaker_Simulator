using UnityEngine;
using UnityEngine.UI;

// Draws the grid in one UI mesh. Coordinates start at the bottom-left.
public class NoteGridGraphic : MaskableGraphic
{
    private float _stepWidth;
    private float _keyHeight;
    private int _steps;
    private PatternData _ghostPattern;
    private int _excludedTrack;
    private float _ghostStepWidth;
    private float _ghostKeyHeight;

    public void SetGhosts(PatternData pattern, int excludedTrack, float stepWidth, float keyHeight)
    {
        _ghostPattern = pattern;
        _excludedTrack = excludedTrack;
        _ghostStepWidth = stepWidth;
        _ghostKeyHeight = keyHeight;
        SetVerticesDirty();
    }

    public void Configure(float stepWidth, float keyHeight, int steps)
    {
        _stepWidth = stepWidth;
        _keyHeight = keyHeight;
        _steps = steps;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (_ghostPattern != null)
        {
            Rect area = rectTransform.rect;
            Color ghost = new Color(0.55f, 0.6f, 0.65f, 0.35f);
            for (int t = 0; t < _ghostPattern.TrackCount; t++)
            {
                if (t == _excludedTrack) continue;
                PatternTrackData track = _ghostPattern.GetTrack(t);
                for (int n = 0; n < track.NoteCount; n++)
                {
                    NoteData note = track.GetNote(n);
                    Quad(mesh, area.xMin + note.startTick / (float)PatternData.TICKS_PER_STEP * _ghostStepWidth,
                        area.yMin + note.midiNote * _ghostKeyHeight,
                        note.durationTicks / (float)PatternData.TICKS_PER_STEP * _ghostStepWidth,
                        _ghostKeyHeight, ghost);
                }
            }
            return;
        }
        if (_stepWidth <= 0f || _keyHeight <= 0f || _steps <= 0) return;

        Rect bounds = rectTransform.rect;
        float left = bounds.xMin;
        float bottom = bounds.yMin;
        float width = bounds.width;
        float height = bounds.height;
        Color row = new Color(0.35f, 0.4f, 0.46f, 0.24f);
        Color octave = new Color(0.65f, 0.7f, 0.76f, 0.42f);
        Color step = new Color(0.4f, 0.45f, 0.5f, 0.25f);
        Color beat = new Color(0.6f, 0.65f, 0.7f, 0.4f);
        Color bar = new Color(0.75f, 0.8f, 0.85f, 0.55f);

        for (int i = 0; i <= 128; i++)
        {
            float y = bottom + i * _keyHeight;
            if (y > bottom + height) break;
            Quad(mesh, left, y - 0.5f, width, 1f, i % 12 == 0 ? octave : row);
        }

        for (int i = 0; i <= _steps; i++)
        {
            float x = left + i * _stepWidth;
            if (x > left + width) break;
            Quad(mesh, x - 0.5f, bottom, 1f, height, i % 16 == 0 ? bar : i % 4 == 0 ? beat : step);
        }
    }

    private static void Quad(VertexHelper mesh, float x, float y, float w, float h, Color color)
    {
        int index = mesh.currentVertCount;
        UIVertex vertex = UIVertex.simpleVert;
        vertex.color = color;
        vertex.position = new Vector3(x, y);
        mesh.AddVert(vertex);
        vertex.position = new Vector3(x, y + h);
        mesh.AddVert(vertex);
        vertex.position = new Vector3(x + w, y + h);
        mesh.AddVert(vertex);
        vertex.position = new Vector3(x + w, y);
        mesh.AddVert(vertex);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index, index + 2, index + 3);
    }
}
