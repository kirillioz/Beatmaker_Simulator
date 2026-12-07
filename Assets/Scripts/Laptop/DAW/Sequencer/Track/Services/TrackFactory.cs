using System.Collections.Generic;
using UnityEngine;

public class TrackFactory : MonoBehaviour
{
    [Header("Настройки пула")]
    [SerializeField] private GameObject _trackPrefab;
    [SerializeField] private Transform _tracksContainer;
    [SerializeField] private Transform _scrollbarRow;
    [SerializeField] private int _initialPoolSize = 16;

    private readonly Queue<TrackRow> _pool = new Queue<TrackRow>(32);

    public Transform TracksContainer => _tracksContainer;

    private void Awake()
    {
        PrewarmPool();
    }

    private void PrewarmPool()
    {
        if (_trackPrefab == null || _tracksContainer == null) return;

        for (int i = 0; i < _initialPoolSize; i++)
        {
            TrackRow track = CreateNewInstance();
            track.gameObject.SetActive(false);
            _pool.Enqueue(track);
        }
    }

    private TrackRow CreateNewInstance()
    {
        GameObject trackObj = Instantiate(_trackPrefab, _tracksContainer);
        return trackObj.GetComponent<TrackRow>();
    }

    /// <summary>
    /// Берет свободную дорожку из пула (или создает новую, если пул исчерпан).
    /// </summary>
    public TrackRow CreateTrack(int siblingIndex = -1)
    {
        TrackRow track = _pool.Count > 0 ? _pool.Dequeue() : CreateNewInstance();

        track.gameObject.SetActive(true);

        if (siblingIndex >= 0)
        {
            track.transform.SetSiblingIndex(siblingIndex);
        }

        if (_scrollbarRow != null)
        {
            _scrollbarRow.SetAsLastSibling();
        }

        return track;
    }

    /// <summary>
    /// Возвращает дорожку обратно в пул вместо уничтожения (Destroy).
    /// </summary>
    public void RecycleTrack(TrackRow track)
    {
        if (track == null) return;

        track.ResetTrackState();
        track.gameObject.SetActive(false);
        _pool.Enqueue(track);

        if (_scrollbarRow != null)
        {
            _scrollbarRow.SetAsLastSibling();
        }
    }
}