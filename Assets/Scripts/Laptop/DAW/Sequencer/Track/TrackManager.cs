using System.Collections.Generic;
using UnityEngine;

public class TrackManager : MonoBehaviour
{
    public static TrackManager Instance { get; private set; }

    [SerializeField] private TrackFactory _trackFactory;

    private readonly List<TrackRow> _tracks = new List<TrackRow>();
    public IReadOnlyList<TrackRow> Tracks => _tracks;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (_trackFactory != null && _trackFactory.TracksContainer != null)
        {
            TrackRow[] existingTracks = _trackFactory.TracksContainer.GetComponentsInChildren<TrackRow>(true);
            foreach (var track in existingTracks)
            {
                RegisterTrack(track);
            }
        }
    }

    public void RegisterTrack(TrackRow track)
    {
        if (track == null || _tracks.Contains(track)) return;

        _tracks.Add(track);
        track.SetTrackIndex(_tracks.Count - 1);

        // Инициализируем сетку при добавлении в студию
        if (PatternManager.Instance != null && PatternManager.Instance.CurrentPattern != null)
        {
            track.UpdateSteps(PatternManager.Instance.CurrentPattern);
        }

        EvaluateAudibility();
    }

    public void EvaluateAudibility()
    {
        TrackAudibilityService.UpdateAudibility(_tracks);
    }

    public TrackRow CreateTrackWithSample(BrowserNode audioNode)
    {
        if (_trackFactory == null) return null;

        TrackRow trackRow = _trackFactory.CreateTrack();
        if (trackRow == null) return null;

        RegisterTrack(trackRow);
        trackRow.SetupSample(audioNode);

        // Синхронизируем состояние всех треков и сетки
        ReindexAndRefresh();

        return trackRow;
    }

    public void DeleteTrack(TrackRow track)
    {
        TrackCloningService.Delete(track, _tracks, _trackFactory);
        ReindexAndRefresh();
        EvaluateAudibility();
    }

    public void CloneTrack(TrackRow sourceTrack)
    {
        TrackRow cloned = TrackCloningService.Clone(sourceTrack, _tracks, _trackFactory);
        if (cloned != null)
        {
            ReindexAndRefresh();
            EvaluateAudibility();
        }
    }

    public void HandleTrackSoloRequested(TrackRow activeTrack)
    {
        bool targetSoloState = !activeTrack.IsSolo;

        if (targetSoloState)
        {
            for (int i = 0; i < _tracks.Count; i++)
            {
                _tracks[i].SetSoloStateSilently(_tracks[i] == activeTrack);
            }
        }
        else
        {
            activeTrack.SetSoloStateSilently(false);
        }

        EvaluateAudibility();
    }

    public void ReindexAndRefresh()
    {
        var pattern = PatternManager.Instance?.CurrentPattern;
        for (int i = 0; i < _tracks.Count; i++)
        {
            _tracks[i].SetTrackIndex(i);
            _tracks[i].UpdateSteps(pattern);
        }
    }

    public void RefreshTrack(int index)
    {
        if (index >= 0 && index < _tracks.Count)
        {
            _tracks[index].UpdateSteps(PatternManager.Instance?.CurrentPattern);
        }
    }
}