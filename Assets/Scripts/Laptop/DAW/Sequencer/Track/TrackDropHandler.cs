using UnityEngine;
using UnityEngine.EventSystems;
[RequireComponent(typeof(TrackManager))]
public class TrackDropHandler : MonoBehaviour, IDropHandler
{
    private TrackManager _trackManager;

    private void Awake()
    {
        _trackManager = GetComponent<TrackManager>();
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null) return;

        if (eventData.pointerDrag.TryGetComponent<BrowserItemUI>(out var itemUI))
        {
            if (itemUI.Node != null && itemUI.Node.NodeType == BrowserNodeType.AudioFile)
            {
                _trackManager.CreateTrackWithSample(itemUI.Node);
            }
        }
    }
}