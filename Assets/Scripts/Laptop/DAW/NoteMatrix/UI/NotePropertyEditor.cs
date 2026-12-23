using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum NoteProperty { Velocity, Pan, FinePitch }

public class NotePropertyEditor : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    private NotePropertyGraphic _graphic;
    private NoteMatrixUI _matrix;
    private TMP_Text _label;
    private NoteProperty _property;
    private int _editing = -1;

    public void Initialize(NoteMatrixUI matrix, TMP_Text label)
    {
        _matrix = matrix;
        _label = label;
        if (GetComponent<CanvasRenderer>() == null)
            gameObject.AddComponent<CanvasRenderer>();
        _graphic = gameObject.AddComponent<NotePropertyGraphic>();
        _graphic.color = new Color(0.25f, 0.9f, 0.12f, 1f);
        _graphic.raycastTarget = true;
        gameObject.AddComponent<UIHintTrigger>().SetText("Потяни столбик, чтобы изменить параметр ноты");
        UpdateLabel();
    }

    public void NextProperty()
    {
        _property = (NoteProperty)(((int)_property + 1) % 3);
        UpdateLabel();
        Refresh();
    }

    public void SetProperty(NoteProperty property)
    {
        _property = property;
        UpdateLabel();
        Refresh();
    }

    private void UpdateLabel()
    {
        if (_label != null)
            _label.text = _property == NoteProperty.Velocity ? "VELO" :
                _property == NoteProperty.Pan ? "PAN" : "PITCH";
    }

    public void Refresh()
    {
        if (_graphic != null && _matrix != null)
            _graphic.SetData(_matrix.EditingTrack, _property, _matrix.TotalTicks,
                _matrix.TimelineWidth, _matrix.TimelineOffset);
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left) return;
        RectTransform rect = (RectTransform)transform;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out Vector2 p) &&
            p.y >= rect.rect.yMax - 3f) { _editing = -1; return; }
        _editing = FindNote(e);
        Apply(e);
    }

    public void OnDrag(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left) Apply(e);
    }

    private int FindNote(PointerEventData e)
    {
        if (_matrix == null || _matrix.EditingTrack == null || _matrix.TimelineWidth <= 0f) return -1;
        RectTransform rect = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out Vector2 p))
            return -1;
        float tick = (p.x - rect.rect.xMin + _matrix.TimelineOffset) / _matrix.TimelineWidth * _matrix.TotalTicks;
        PatternTrackData track = _matrix.EditingTrack;
        int best = -1;
        float distance = float.MaxValue;
        for (int i = 0; i < track.NoteCount; i++)
        {
            float d = Mathf.Abs(track.GetNote(i).startTick - tick);
            if (d < distance) { distance = d; best = i; }
        }
        return distance <= PatternData.TICKS_PER_STEP * 0.5f ? best : -1;
    }

    private void Apply(PointerEventData e)
    {
        PatternTrackData track = _matrix != null ? _matrix.EditingTrack : null;
        if (track == null || _editing < 0 || _editing >= track.NoteCount) return;
        RectTransform rect = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out Vector2 p)) return;
        float value = Mathf.InverseLerp(rect.rect.yMin, rect.rect.yMax, p.y);
        NoteData note = track.GetNote(_editing);
        if (_property == NoteProperty.Velocity) note.velocity = value;
        else if (_property == NoteProperty.Pan) note.pan = value * 2f - 1f;
        else note.finePitch = (value * 2f - 1f) * 100f;
        track.UpdateNote(_editing, note);
        Refresh();
    }
}

public class NotePropertySelector : MonoBehaviour, IPointerClickHandler
{
    public NotePropertyEditor Editor;
    private GameObject _popup;

    public void OnPointerClick(PointerEventData e)
    {
        if (_popup != null) { Destroy(_popup); _popup = null; return; }
        NoteMatrixUI matrix = GetComponentInParent<NoteMatrixUI>();
        if (matrix == null) return;
        _popup = new GameObject("Property Menu", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        RectTransform backdrop = (RectTransform)_popup.transform;
        backdrop.SetParent(matrix.transform, false);
        backdrop.anchorMin = Vector2.zero; backdrop.anchorMax = Vector2.one;
        backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
        _popup.GetComponent<Image>().color = Color.clear;
        _popup.GetComponent<Button>().transition = Selectable.Transition.None;
        _popup.GetComponent<Button>().onClick.AddListener(Close);

        GameObject panel = new GameObject("Options", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform panelRect = (RectTransform)panel.transform;
        panelRect.SetParent(backdrop, false);
        panelRect.anchorMin = panelRect.anchorMax = Vector2.zero;
        panelRect.pivot = Vector2.zero;
        panelRect.sizeDelta = new Vector2(90f, 66f);
        Vector3[] corners = new Vector3[4];
        ((RectTransform)transform).GetWorldCorners(corners);
        panelRect.position = corners[1];
        panel.GetComponent<Image>().color = new Color(0.055f, 0.065f, 0.065f, 1f);
        TMP_Text template = GetComponent<TMP_Text>();
        for (int i = 0; i < 3; i++)
        {
            NoteProperty property = (NoteProperty)i;
            GameObject row = new GameObject(property.ToString(), typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image), typeof(Button));
            RectTransform r = (RectTransform)row.transform;
            r.SetParent(panelRect, false);
            r.anchorMin = new Vector2(0f, 1f); r.anchorMax = Vector2.one;
            r.pivot = new Vector2(0.5f, 1f);
            r.sizeDelta = new Vector2(-4f, 20f);
            r.anchoredPosition = new Vector2(0f, -2f - i * 22f);
            row.GetComponent<Image>().color = new Color(0.12f, 0.15f, 0.15f, 1f);
            Button button = row.GetComponent<Button>();
            row.AddComponent<UIHintTrigger>().SetText(i == 0 ? "Сила удара ноты" :
                i == 1 ? "Панорама ноты" : "Точная подстройка высоты");
            button.onClick.AddListener(() => { Editor?.SetProperty(property); Close(); });
            GameObject text = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            RectTransform tr = (RectTransform)text.transform;
            tr.SetParent(r, false); tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(4f, 0f); tr.offsetMax = Vector2.zero;
            TMP_Text t = text.GetComponent<TMP_Text>();
            if (template != null) t.font = template.font;
            t.text = i == 0 ? "VELO" : i == 1 ? "PAN" : "PITCH";
            t.fontSize = template != null ? template.fontSize : 14f;
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.color = new Color(0.35f, 0.95f, 0.15f);
            t.raycastTarget = false;
        }
    }

    private void Close()
    {
        if (_popup != null) Destroy(_popup);
        _popup = null;
    }
    private void OnDisable() => Close();
}

public class NotePropertyGraphic : MaskableGraphic
{
    private PatternTrackData _track;
    private NoteProperty _property;
    private int _ticks;
    private float _width, _offset;

    public void SetData(PatternTrackData track, NoteProperty property, int ticks, float width, float offset)
    {
        _track = track; _property = property; _ticks = ticks; _width = width; _offset = offset;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        Color grid = new Color(0.27f, 0.32f, 0.34f, 0.65f);
        for (int i = 0; i <= 4; i++)
            AddRect(mesh, r.xMin, Mathf.Lerp(r.yMin, r.yMax - 1f, i / 4f), r.width, 1f, grid);
        AddRect(mesh, r.xMin, r.yMax - 2f, r.width, 2f, new Color(0.39f, 0.47f, 0.44f, 1f));
        if (_ticks <= 0 || _width <= 0f) return;
        float stepWidth = _width * PatternData.TICKS_PER_STEP / _ticks;
        if (stepWidth <= 0f) return;
        int firstStep = Mathf.Max(0, Mathf.FloorToInt(_offset / stepWidth));
        int lastStep = Mathf.CeilToInt((_offset + r.width) / stepWidth);
        for (int step = firstStep; step <= lastStep; step++)
        {
            float x = r.xMin + step * stepWidth - _offset;
            if (x >= r.xMin && x < r.xMax) AddRect(mesh, x, r.yMin, 1f, r.height, grid);
        }
        if (_track == null) return;
        for (int i = 0; i < _track.NoteCount; i++)
        {
            NoteData n = _track.GetNote(i);
            float x = r.xMin + n.startTick / (float)_ticks * _width - _offset;
            if (x < r.xMin || x >= r.xMax) continue;
            float v = _property == NoteProperty.Velocity ? n.velocity :
                _property == NoteProperty.Pan ? (n.pan + 1f) * 0.5f : (n.finePitch / 100f + 1f) * 0.5f;
            float top = Mathf.Lerp(r.yMin + 2f, r.yMax, Mathf.Clamp01(v));
            int k = mesh.currentVertCount;
            UIVertex p = UIVertex.simpleVert; p.color = color;
            p.position = new Vector3(x, r.yMin); mesh.AddVert(p);
            p.position = new Vector3(x + 3f, r.yMin); mesh.AddVert(p);
            p.position = new Vector3(x + 3f, top); mesh.AddVert(p);
            p.position = new Vector3(x, top); mesh.AddVert(p);
            mesh.AddTriangle(k, k + 1, k + 2); mesh.AddTriangle(k, k + 2, k + 3);
        }
    }

    private static void AddRect(VertexHelper mesh, float x, float y, float w, float h, Color c)
    {
        int k = mesh.currentVertCount;
        UIVertex p = UIVertex.simpleVert; p.color = c;
        p.position = new Vector3(x, y); mesh.AddVert(p);
        p.position = new Vector3(x + w, y); mesh.AddVert(p);
        p.position = new Vector3(x + w, y + h); mesh.AddVert(p);
        p.position = new Vector3(x, y + h); mesh.AddVert(p);
        mesh.AddTriangle(k, k + 1, k + 2); mesh.AddTriangle(k, k + 2, k + 3);
    }
}
