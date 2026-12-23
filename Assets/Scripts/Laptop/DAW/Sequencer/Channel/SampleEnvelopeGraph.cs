using UnityEngine;
using UnityEngine.UI;

public class SampleEnvelopeGraph : MaskableGraphic
{
    private SampleEnvelope _envelope;

    public void SetEnvelope(SampleEnvelope envelope)
    {
        _envelope = envelope;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_envelope == null) return;
        // A fixed sustain span keeps the graph readable for very short envelopes.
        float a = Mathf.Max(0.015f, _envelope.attack);
        float d = Mathf.Max(0.015f, _envelope.decay);
        float r = Mathf.Max(0.015f, _envelope.release);
        float total = a + d + r + 0.65f;
        const float left = 28f, right = 489f, top = 153f, bottom = 265f;
        const float width = right - left;
        float x1 = left + width * a / total;
        float x2 = x1 + width * d / total;
        float x3 = x2 + width * 0.65f / total;
        float y = Mathf.Lerp(bottom, top, Mathf.Clamp01(_envelope.sustain));
        Vector2 p0 = Point(left, bottom), p1 = Point(x1, top), p2 = Point(x2, y);
        Vector2 p3 = Point(x3, y), p4 = Point(right, bottom);
        Color ink = _envelope.enabled ? new Color32(16, 237, 75, 255) : new Color32(80, 148, 77, 255);
        Segment(vh, p0, p1, ink);
        Segment(vh, p1, p2, ink);
        Segment(vh, p2, p3, ink);
        Segment(vh, p3, p4, ink);
        Square(vh, p1, ink);
        Square(vh, p2, ink);
        Square(vh, p3, ink);
    }

    private Vector2 Point(float x, float y)
    {
        Rect rect = rectTransform.rect;
        return new Vector2(rect.xMin + (Mathf.Round(x) - 16f) / 488f * rect.width,
            rect.yMax - (Mathf.Round(y) - 126f) / 155f * rect.height);
    }

    private void Segment(VertexHelper vh, Vector2 a, Vector2 b, Color ink)
    {
        Vector2 direction = b - a;
        if (direction.sqrMagnitude < 0.001f) return;
        Vector2 n = new Vector2(-direction.y, direction.x).normalized * (rectTransform.rect.width / 520f);
        Quad(vh, a - n, a + n, b + n, b - n, ink);
    }

    private void Square(VertexHelper vh, Vector2 p, Color ink)
    {
        float s = rectTransform.rect.width * 2.5f / 520f;
        Quad(vh, p + new Vector2(-s, -s), p + new Vector2(-s, s),
            p + new Vector2(s, s), p + new Vector2(s, -s), ink);
    }

    private static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ink)
    {
        int i = vh.currentVertCount;
        UIVertex v = UIVertex.simpleVert;
        v.color = ink;
        v.position = a; vh.AddVert(v);
        v.position = b; vh.AddVert(v);
        v.position = c; vh.AddVert(v);
        v.position = d; vh.AddVert(v);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i, i + 2, i + 3);
    }
}
