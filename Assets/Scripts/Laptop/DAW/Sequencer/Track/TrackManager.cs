using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class TrackManager : MonoBehaviour
{
    public static TrackManager Instance { get; private set; }

    [SerializeField] private TrackFactory _trackFactory;

    private readonly List<TrackRow> _tracks = new List<TrackRow>();
    public IReadOnlyList<TrackRow> Tracks => _tracks;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (_trackFactory == null || _trackFactory.TracksContainer == null)
            return;

        // Важно: без true. Неактивные TrackRow внутри TrackFactory — это пул,
        // а не дорожки, созданные игроком.
        TrackRow[] existingTracks =
            _trackFactory.TracksContainer.GetComponentsInChildren<TrackRow>();

        foreach (TrackRow track in existingTracks)
        {
            RegisterTrack(track);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void RegisterTrack(TrackRow track)
    {
        if (track == null || _tracks.Contains(track)) return;

        int newTrackIndex = _tracks.Count;
        PatternManager patternManager = PatternManager.Instance;

        // Если PatternManager уже существует, добавляем запись во все паттерны.
        // Если он ещё не инициализирован, CreatePattern позже возьмёт Tracks.Count.
        if (patternManager != null && !patternManager.InsertTrackAt(newTrackIndex))
        {
            Debug.LogError(
                $"Не удалось зарегистрировать дорожку с индексом {newTrackIndex}: " +
                "структура паттернов не согласована."
            );
            return;
        }

        _tracks.Add(track);
        track.SetTrackIndex(newTrackIndex);
        track.UpdateSteps(patternManager != null ? patternManager.CurrentPattern : null);

        EvaluateAudibility();
    }

    public TrackRow CreateTrackWithSample(BrowserNode audioNode)
    {
        if (_trackFactory == null) return null;

        TrackRow trackRow = _trackFactory.CreateTrack();
        if (trackRow == null) return null;

        RegisterTrack(trackRow);
        if (!_tracks.Contains(trackRow))
        {
            _trackFactory.RecycleTrack(trackRow);
            return null;
        }

        trackRow.SetupSample(audioNode);
        ReindexAndRefresh();

        return trackRow;
    }

    public void DeleteTrack(TrackRow track)
    {
        bool deleted = TrackCloningService.Delete(
            track,
            _tracks,
            _trackFactory,
            PatternManager.Instance
        );

        if (!deleted) return;

        ReindexAndRefresh();
        EvaluateAudibility();
    }

    public void CloneTrack(TrackRow sourceTrack)
    {
        TrackRow cloned = TrackCloningService.Clone(
            sourceTrack,
            _tracks,
            _trackFactory,
            PatternManager.Instance
        );

        if (cloned == null) return;

        ReindexAndRefresh();
        EvaluateAudibility();
    }

    public void HandleTrackSoloRequested(TrackRow activeTrack)
    {
        if (activeTrack == null || !_tracks.Contains(activeTrack)) return;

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

    public void EvaluateAudibility()
    {
        TrackAudibilityService.UpdateAudibility(_tracks);
    }

    public void ReindexAndRefresh()
    {
        PatternData pattern = PatternManager.Instance != null
            ? PatternManager.Instance.CurrentPattern
            : null;

        for (int i = 0; i < _tracks.Count; i++)
        {
            if (_tracks[i] == null) continue;

            _tracks[i].SetTrackIndex(i);
            _tracks[i].UpdateSteps(pattern);
        }
    }

    public void RefreshTrack(int index)
    {
        if (index < 0 || index >= _tracks.Count) return;

        PatternData pattern = PatternManager.Instance != null
            ? PatternManager.Instance.CurrentPattern
            : null;

        _tracks[index].UpdateSteps(pattern);
    }
}
