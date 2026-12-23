using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class NoteMatrixUI : MonoBehaviour
{
    [SerializeField] private Button _btnClose;
    private int _currentTrackIndex = -1;
    private PatternTrackData _trackData;
    private readonly PatternNoteService _noteService = new PatternNoteService();
    [SerializeField] private NoteMatrixToolbarUI _noteMatrixToolbarUI;


    [Header("Note views")]
    [SerializeField] private RectTransform _gridContent;
    [SerializeField] private RectTransform _notePrefab;

    [Header("Ruler")]
    [SerializeField] private RectTransform _rulerTrack;
    [SerializeField] private StepRulerCellUI _rulerCellPrefab;

    private const float KeyHeight = 18f;
    private const int StepsPerBar = 16;
    private readonly List<RectTransform> _noteViews = new();
    private readonly List<StepRulerCellUI> _rulerCells = new();
    private NoteMatrixScrollController _scroll;
    private NoteGridGraphic _gridGraphic;
    private float _rulerStepWidth;
    private NoteGridGraphic _ghostGraphic;
    private RectTransform _gridCursor;
    private RectTransform _rulerCursor;
    private int _playheadStep;
    private float _horizontalOffset;
    private float _zoom = 1f;
    private int _dragIndex = -1;
    private bool _resize;
    private NoteData _dragOriginal;
    private NoteData _dragPreview;
    private Vector2 _dragOrigin;
    private NotePropertyEditor _propertyEditor;
    public PatternTrackData EditingTrack => _trackData;
    public int TotalTicks => PatternManager.Instance?.CurrentPattern?.TotalTicks ?? 0;
    public float TimelineWidth => _rulerStepWidth * TotalTicks / PatternData.TICKS_PER_STEP;
    public float TimelineOffset => _horizontalOffset;

    private void Awake()
    {
        Transform velocity = transform.Find("Panel_Velocity/Velocity_Track");
        Transform corner = transform.Find("Panel_Velocity/Corner_Velocity");
        if (velocity != null && corner != null)
        {
            _propertyEditor = velocity.gameObject.AddComponent<NotePropertyEditor>();
            TMP_Text label = corner.GetComponent<TMP_Text>();
            _propertyEditor.Initialize(this, label);
            if (label != null) label.raycastTarget = true;
            corner.gameObject.AddComponent<NotePropertySelector>().Editor = _propertyEditor;
            corner.gameObject.AddComponent<UIHintTrigger>().SetText("Выбрать VELO, PAN или PITCH");
        }
        _scroll = GetComponentInChildren<NoteMatrixScrollController>(true);
        if (_scroll != null)
        {
            _scroll.OnHorizontalScrolled += HandleHorizontalScroll;
            _scroll.OnZoomRequested += Zoom;
        }
        _btnClose.onClick.AddListener(Close);
        _noteMatrixToolbarUI.OnClearClicked += HandleClearNotes;
        _noteMatrixToolbarUI.OnGhostChanged += RefreshGhost;
        DAWMetronome.OnStepTick += MovePlayhead;
    }

    private void OnDestroy()
    {
        if (_scroll != null)
        {
            _scroll.OnHorizontalScrolled -= HandleHorizontalScroll;
            _scroll.OnZoomRequested -= Zoom;
        }
        _btnClose.onClick.RemoveListener(Close);
        _noteMatrixToolbarUI.OnClearClicked -= HandleClearNotes;
        _noteMatrixToolbarUI.OnGhostChanged -= RefreshGhost;
        DAWMetronome.OnStepTick -= MovePlayhead;
    }

    public void Open(int trackIndex, int rootNote)
    {
        if (PatternManager.Instance != null)
        {
            PatternManager.Instance.OnStepCountChanged -= HandleStepCountChanged;
            PatternManager.Instance.OnStepCountChanged += HandleStepCountChanged;
        }
        _currentTrackIndex = trackIndex;
        gameObject.SetActive(true);

        var currentPattern = PatternManager.Instance.CurrentPattern;

        if (currentPattern == null) return;

        _trackData = currentPattern.GetTrack(trackIndex);

        if (_trackData == null) return;

        if (!_trackData.IsMatrixMode)
        {
            _noteService.SyncStepsToNote(_trackData, rootNote);
        }

        _scroll?.ResetHorizontal();
        RefreshNotes();
    }

    private void HandleStepCountChanged(int count)
    {
        _scroll?.ResetHorizontal();
        RefreshNotes();
    }

    private void RefreshNotes()
    {
        if (_trackData == null || _gridContent == null || _notePrefab == null)
        {
            ClearNoteViews();
            return;
        }

        PatternData pattern = PatternManager.Instance?.CurrentPattern;
        if (pattern == null) return;

        if (((RectTransform)_gridContent.parent).rect.width <= 0f)
            Canvas.ForceUpdateCanvases();
        float viewportWidth = ((RectTransform)_gridContent.parent).rect.width;
        if (viewportWidth <= 0f) return;

        int bars = Mathf.Max(1, Mathf.CeilToInt(pattern.StepCount / (float)StepsPerBar));
        float stepWidth = viewportWidth / StepsPerBar * _zoom;
        RefreshRuler(bars, stepWidth);

        // The content starts at the bottom-left of its viewport.
        float scrollY = _gridContent.anchoredPosition.y;
        _gridContent.anchorMin = Vector2.zero;
        _gridContent.anchorMax = Vector2.zero;
        _gridContent.pivot = Vector2.zero;
        _gridContent.anchoredPosition = new Vector2(_gridContent.anchoredPosition.x, scrollY);
        _gridContent.sizeDelta = new Vector2(stepWidth * StepsPerBar * bars, (MidiHelper.MAX_NOTE_INDEX + 1) * KeyHeight);
        if (_gridGraphic == null)
        {
            GameObject grid = new GameObject("Grid Lines", typeof(RectTransform), typeof(CanvasRenderer));
            RectTransform rect = (RectTransform)grid.transform;
            rect.SetParent(_gridContent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.SetAsFirstSibling();
            _gridGraphic = grid.AddComponent<NoteGridGraphic>();
            _gridGraphic.raycastTarget = false;
        }
        _gridGraphic.Configure(stepWidth, KeyHeight, bars * StepsPerBar);
        _rulerStepWidth = stepWidth;
        GameObject viewport = _gridContent.parent.gameObject;
        NoteGridInput input = viewport.GetComponent<NoteGridInput>();
        if (input == null) input = viewport.AddComponent<NoteGridInput>();
        input.Editor = this;
        if (_ghostGraphic == null)
        {
            GameObject ghost = new GameObject("Ghost Notes", typeof(RectTransform), typeof(CanvasRenderer));
            RectTransform rect = (RectTransform)ghost.transform;
            rect.SetParent(_gridContent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            _ghostGraphic = ghost.AddComponent<NoteGridGraphic>();
            _ghostGraphic.raycastTarget = false;
        }
        RefreshGhost();

        for (int i = 0; i < _trackData.NoteCount; i++)
        {
            NoteData note = _trackData.GetNote(i);
            float x = note.startTick / (float)PatternData.TICKS_PER_STEP * stepWidth;
            float y = note.midiNote * KeyHeight;
            float width = note.durationTicks / (float)PatternData.TICKS_PER_STEP * stepWidth;

            RectTransform view;
            if (i < _noteViews.Count)
            {
                view = _noteViews[i];
                if (!view.gameObject.activeSelf) view.gameObject.SetActive(true);
            }
            else
            {
                view = Instantiate(_notePrefab, _gridContent, false);
                _noteViews.Add(view);
            }
            view.anchorMin = Vector2.zero;
            view.anchorMax = Vector2.zero;
            view.pivot = Vector2.zero;
            PlaceNote(view, x, y, width);
        }
        for (int i = _trackData.NoteCount; i < _noteViews.Count; i++)
            if (_noteViews[i].gameObject.activeSelf) _noteViews[i].gameObject.SetActive(false);
        EnsurePlayhead();
        MovePlayhead(_playheadStep);
        _scroll?.RefreshScrollbars();
        _propertyEditor?.Refresh();
    }

    private static void PlaceNote(RectTransform view, float x, float y, float width)
    {
        view.anchoredPosition = new Vector2(x + 0.5f, y + 0.5f);
        view.sizeDelta = new Vector2(Mathf.Max(1f, width - 1f), KeyHeight - 1f);
    }

    private void Zoom(float factor)
    {
        if (_gridContent == null || _scroll == null || _rulerStepWidth <= 0f) return;
        float half = ((RectTransform)_gridContent.parent).rect.width * 0.5f;
        float centerStep = (_scroll.HorizontalOffset + half) / _rulerStepWidth;
        _zoom = Mathf.Clamp(_zoom * factor, 0.5f, 4f);
        RefreshNotes();
        _scroll.SetHorizontalOffset(centerStep * _rulerStepWidth - half);
    }

    private bool LocalPoint(Vector2 screen, Camera camera, out Vector2 point)
    {
        point = default;
        return _gridContent != null &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_gridContent, screen, camera, out point);
    }

    public void PanGrid(PointerEventData e)
    {
        if (_scroll == null || _gridContent == null || _gridContent.parent is not RectTransform viewport) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, e.position,
                e.pressEventCamera, out Vector2 current) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, e.position - e.delta,
                e.pressEventCamera, out Vector2 previous)) return;
        _scroll.SetHorizontalOffset(_scroll.HorizontalOffset - (current.x - previous.x));
    }

    public void BeginNoteDrag(PointerEventData e)
    {
        _dragIndex = -1;
        if (e.button != PointerEventData.InputButton.Left || _trackData == null ||
            _noteMatrixToolbarUI.CurrentTool != NoteMatrixTool.Draw || _rulerStepWidth <= 0f ||
            !LocalPoint(e.pressPosition, e.pressEventCamera, out _dragOrigin)) return;
        int tick = Mathf.FloorToInt(_dragOrigin.x / _rulerStepWidth * PatternData.TICKS_PER_STEP);
        int pitch = Mathf.FloorToInt(_dragOrigin.y / KeyHeight);
        _dragIndex = _noteService.FindNoteIndexAt(_trackData, tick, pitch);
        if (_dragIndex < 0) return;
        _dragOriginal = _dragPreview = _trackData.GetNote(_dragIndex);
        float right = (_dragOriginal.startTick + _dragOriginal.durationTicks) /
            (float)PatternData.TICKS_PER_STEP * _rulerStepWidth;
        float width = _dragOriginal.durationTicks / (float)PatternData.TICKS_PER_STEP * _rulerStepWidth;
        _resize = right - _dragOrigin.x <= Mathf.Min(8f, width * 0.25f);
        e.eligibleForClick = false;
    }

    public void DragNote(PointerEventData e)
    {
        if (_dragIndex < 0 || !LocalPoint(e.position, e.pressEventCamera, out Vector2 point)) return;
        PatternData pattern = PatternManager.Instance?.CurrentPattern;
        if (pattern == null) return;
        int snap = _noteService.GetSnapTicks(_noteMatrixToolbarUI.CurrentSnap);
        int delta = Mathf.RoundToInt((point.x - _dragOrigin.x) / _rulerStepWidth *
            PatternData.TICKS_PER_STEP / snap) * snap;
        _dragPreview = _dragOriginal;
        if (_resize)
        {
            _dragPreview.durationTicks = Mathf.Clamp(_dragOriginal.durationTicks + delta,
                1, pattern.TotalTicks - _dragOriginal.startTick);
        }
        else
        {
            _dragPreview.startTick = Mathf.Clamp(_dragOriginal.startTick + delta,
                0, pattern.TotalTicks - _dragOriginal.durationTicks);
            int pitchDelta = Mathf.FloorToInt(point.y / KeyHeight) - Mathf.FloorToInt(_dragOrigin.y / KeyHeight);
            _dragPreview.midiNote = Mathf.Clamp(_dragOriginal.midiNote + pitchDelta, 0, 127);
        }
        if (_dragIndex < _noteViews.Count)
            PlaceNote(_noteViews[_dragIndex],
                _dragPreview.startTick / (float)PatternData.TICKS_PER_STEP * _rulerStepWidth,
                _dragPreview.midiNote * KeyHeight,
                _dragPreview.durationTicks / (float)PatternData.TICKS_PER_STEP * _rulerStepWidth);
    }

    public void EndNoteDrag()
    {
        if (_dragIndex < 0) return;
        _trackData?.UpdateNote(_dragIndex, _dragPreview);
        _dragIndex = -1;
        RefreshNotes();
        TrackManager.Instance?.RefreshTrack(_currentTrackIndex);
    }

    private void RefreshGhost()
    {
        if (_ghostGraphic == null) return;
        _ghostGraphic.SetGhosts(_noteMatrixToolbarUI.GhostEnabled
            ? PatternManager.Instance?.CurrentPattern : null, _currentTrackIndex, _rulerStepWidth, KeyHeight);
    }

    public void HandleGridClick(PointerEventData pointer)
    {
        if (_trackData == null || _gridContent == null || _rulerStepWidth <= 0f) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _gridContent, pointer.position, pointer.pressEventCamera, out Vector2 point)) return;

        int tick = Mathf.FloorToInt(point.x / _rulerStepWidth * PatternData.TICKS_PER_STEP);
        int pitch = Mathf.FloorToInt(point.y / KeyHeight);
        PatternData pattern = PatternManager.Instance?.CurrentPattern;
        if (pattern == null || tick < 0 || tick >= pattern.TotalTicks || pitch < 0 || pitch > 127) return;

        bool remove = pointer.button == PointerEventData.InputButton.Right ||
            _noteMatrixToolbarUI.CurrentTool == NoteMatrixTool.Delete;
        bool changed;
        if (remove)
        {
            changed = _noteService.TryRemoveNoteAt(_trackData, tick, pitch);
        }
        else
        {
            if (pointer.button != PointerEventData.InputButton.Left) return;
            if (!ScaleHelper.IsNoteInScale(pitch, _noteMatrixToolbarUI.CurrentRoot,
                    _noteMatrixToolbarUI.CurrentScale)) return;
            int snap = _noteService.GetSnapTicks(_noteMatrixToolbarUI.CurrentSnap);
            int start = _noteService.SnapTick(tick, _noteMatrixToolbarUI.CurrentSnap);
            int duration = Mathf.Min(snap > 1 ? snap : PatternData.TICKS_PER_STEP, pattern.TotalTicks - start);
            changed = _noteService.TryAddNote(_trackData, start, pitch, duration,
                _noteMatrixToolbarUI.CurrentSnap, pattern.TotalTicks);
        }
        if (changed)
        {
            RefreshNotes();
            TrackManager.Instance?.RefreshTrack(_currentTrackIndex);
        }
    }

    private void RefreshRuler(int bars, float stepWidth)
    {
        _rulerStepWidth = stepWidth;
        if (_rulerTrack == null || _rulerCellPrefab == null) return;

        int cellCount = bars * StepsPerBar;
        while (_rulerCells.Count < cellCount)
        {
            StepRulerCellUI cell = Instantiate(_rulerCellPrefab, _rulerTrack, false);
            _rulerCells.Add(cell);
        }

        for (int i = 0; i < _rulerCells.Count; i++)
        {
            StepRulerCellUI cell = _rulerCells[i];
            cell.gameObject.SetActive(i < cellCount);
            if (i >= cellCount) continue;

            RectTransform rect = (RectTransform)cell.transform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(i * stepWidth, 0f);
            rect.sizeDelta = new Vector2(stepWidth, 0f);
            rect.SetSiblingIndex(i);
            cell.Setup(i, StepRulerUI.RequestSeek);
        }
    }

    private void EnsurePlayhead()
    {
        if (_gridCursor == null && _gridContent != null)
            _gridCursor = CreateCursor(_gridContent, false);
        if (_rulerCursor == null && _rulerTrack != null)
            _rulerCursor = CreateCursor(_rulerTrack, true);
        if (_gridCursor != null) _gridCursor.SetAsLastSibling();
        if (_rulerCursor != null) _rulerCursor.SetAsLastSibling();
    }

    private static RectTransform CreateCursor(RectTransform parent, bool ruler)
    {
        GameObject line = new GameObject(ruler ? "Matrix Ruler Playhead" : "Matrix Playhead",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rect = (RectTransform)line.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.sizeDelta = new Vector2(2f, 0f);
        Image image = line.GetComponent<Image>();
        image.color = new Color(1f, 0.72f, 0.15f, ruler ? 1f : 0.75f);
        image.raycastTarget = false;
        if (ruler)
        {
            GameObject marker = new GameObject("Marker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform tip = (RectTransform)marker.transform;
            tip.SetParent(rect, false);
            tip.anchorMin = tip.anchorMax = new Vector2(0f, 1f);
            tip.sizeDelta = new Vector2(7f, 7f);
            tip.anchoredPosition = new Vector2(1f, -4f);
            tip.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image markerImage = marker.GetComponent<Image>();
            markerImage.color = image.color;
            markerImage.raycastTarget = false;
        }
        return rect;
    }

    private void MovePlayhead(int step)
    {
        _playheadStep = step;
        float x = step * _rulerStepWidth;
        if (_gridCursor != null) _gridCursor.anchoredPosition = new Vector2(x, 0f);
        if (_rulerCursor != null) _rulerCursor.anchoredPosition = new Vector2(x - _horizontalOffset, 0f);
    }

    private void HandleHorizontalScroll(float offset)
    {
        _horizontalOffset = offset;
        _propertyEditor?.Refresh();
        MovePlayhead(_playheadStep);
        for (int i = 0; i < _rulerCells.Count; i++)
        {
            RectTransform rect = (RectTransform)_rulerCells[i].transform;
            rect.anchoredPosition = new Vector2(i * _rulerStepWidth - offset, 0f);
        }
    }

    private void ClearNoteViews()
    {
        foreach (RectTransform view in _noteViews)
        {
            if (view == null) continue;
            view.gameObject.SetActive(false);
        }
    }

    public void Close()
    {
        _dragIndex = -1;
        if (PatternManager.Instance != null)
            PatternManager.Instance.OnStepCountChanged -= HandleStepCountChanged;
        ClearNoteViews();
        TrackManager.Instance?.RefreshTrack(_currentTrackIndex);
        gameObject.SetActive(false);

        _trackData = null;
        _currentTrackIndex = -1;
    }

    private void HandleClearNotes()
    {
        if (_trackData == null) return;

        ClearNoteViews();
        _trackData.ClearAllNotes();

        var pattern = PatternManager.Instance?.CurrentPattern;
        pattern?.ClearTrackSteps(_currentTrackIndex);

        TrackManager.Instance?.RefreshTrack(_currentTrackIndex);

        Debug.Log($"[NoteMatrix] Ноты трека {_currentTrackIndex} очищены!");
    }
}
