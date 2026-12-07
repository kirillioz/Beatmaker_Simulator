using UnityEngine;
using UnityEngine.UI;

public class NoteMatrixUI : MonoBehaviour
{
    [SerializeField] private Button _btnClose;
    private int _currentTrackIndex = -1;
    private PatternTrackData _trackData;
    private readonly PatternNoteService _noteService = new PatternNoteService();
    [SerializeField] private NoteMatrixToolbarUI _noteMatrixToolbarUI;


    private void Awake()
    {
        _btnClose.onClick.AddListener(Close);
        _noteMatrixToolbarUI.OnClearClicked += HandleClearNotes;
    }

    private void OnDestroy()
    {
        _btnClose.onClick.RemoveListener(Close);
        _noteMatrixToolbarUI.OnClearClicked -= HandleClearNotes;
    }

    public void Open(int trackIndex)
    {
        _currentTrackIndex = trackIndex;
        gameObject.SetActive(true);

        var currentPattern =  PatternManager.Instance.CurrentPattern;

        if (currentPattern == null) return;

        _trackData = currentPattern.GetTrack(trackIndex);

        if (_trackData == null) return;

        if (!_trackData.IsMatrixMode)
        {
            _noteService.SyncStepsToNote(_trackData, MidiHelper.DEFAULT_NOTE);
            _trackData.SetMatrixMode(true);
        }
    }

    public void Close()
    {
        gameObject.SetActive(false);

        _trackData = null;
        _currentTrackIndex = -1;
    }

    private void HandleClearNotes()
    {
        if (_trackData == null) return;

        _trackData.ClearAllNotes();

        var pattern = PatternManager.Instance?.CurrentPattern;
        pattern?.ClearTrackSteps(_currentTrackIndex);

        TrackManager.Instance?.RefreshTrack(_currentTrackIndex);

        Debug.Log($"[NoteMatrix] Ноты трека {_currentTrackIndex} очищены!");
    }
}
