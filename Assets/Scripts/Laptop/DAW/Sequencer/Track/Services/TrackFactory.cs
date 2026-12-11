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
    private readonly HashSet<TrackRow> _pooledTracks = new HashSet<TrackRow>();

    public Transform TracksContainer => _tracksContainer;
    public int PooledTrackCount => _pool.Count;

    private void Awake()
    {
        PrewarmPool();
    }

    private void PrewarmPool()
    {
        if (_trackPrefab == null || _tracksContainer == null)
        {
            Debug.LogError("TrackFactory: не назначены Track Prefab или Tracks Container.", this);
            return;
        }

        int poolSize = Mathf.Max(0, _initialPoolSize);

        for (int i = 0; i < poolSize; i++)
        {
            TrackRow track = CreateNewInstance();
            if (track == null) continue;

            track.gameObject.SetActive(false);

            if (_pooledTracks.Add(track))
                _pool.Enqueue(track);
        }

        // Полоса прокрутки должна оставаться последним элементом контейнера.
        if (_scrollbarRow != null)
            _scrollbarRow.SetAsLastSibling();
    }

    private TrackRow CreateNewInstance()
    {
        GameObject trackObject = Instantiate(_trackPrefab, _tracksContainer);
        TrackRow track = trackObject.GetComponent<TrackRow>();

        if (track == null)
        {
            Debug.LogError(
                "TrackFactory: на указанном Track Prefab отсутствует компонент TrackRow.",
                trackObject
            );
            Destroy(trackObject);
            return null;
        }

        return track;
    }

    /// <summary>
    /// Берёт дорожку из пула. Если пул пуст, создаёт новый объект.
    /// </summary>
    public TrackRow CreateTrack(int siblingIndex = -1)
    {
        TrackRow track;

        if (_pool.Count > 0)
        {
            track = _pool.Dequeue();
            _pooledTracks.Remove(track);
        }
        else
        {
            track = CreateNewInstance();
        }

        if (track == null) return null;

        track.gameObject.SetActive(true);

        if (siblingIndex >= 0)
        {
            int safeSiblingIndex = Mathf.Clamp(
                siblingIndex,
                0,
                Mathf.Max(0, _tracksContainer.childCount - 1)
            );
            track.transform.SetSiblingIndex(safeSiblingIndex);
        }
        else if (_scrollbarRow != null)
        {
            // Новая дорожка добавляется в конец активного списка,
            // непосредственно перед полосой прокрутки.
            track.transform.SetSiblingIndex(_scrollbarRow.GetSiblingIndex());
        }
        else
        {
            track.transform.SetAsLastSibling();
        }

        if (_scrollbarRow != null)
            _scrollbarRow.SetAsLastSibling();

        return track;
    }

    /// <summary>
    /// Сбрасывает дорожку и возвращает её в пул.
    /// Повторный возврат того же объекта игнорируется.
    /// </summary>
    public void RecycleTrack(TrackRow track)
    {
        if (track == null || !_pooledTracks.Add(track)) return;

        track.ResetTrackState();
        track.gameObject.SetActive(false);
        _pool.Enqueue(track);

        if (_scrollbarRow != null)
            _scrollbarRow.SetAsLastSibling();
    }
}
