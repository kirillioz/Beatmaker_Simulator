using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;
using UnityEngine.EventSystems;

public class BrowserItemUI : MonoBehaviour, IDragHandler, IBeginDragHandler, IEndDragHandler,
    IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private TextMeshProUGUI _sampleName;
    [SerializeField] private Button _sampleButton;
    private BrowserNode _node;
    public BrowserNode Node => _node;

    [Header("Visual Theme / Colors")]
    [SerializeField] private Color _folderColor;
    [SerializeField] private Color _audioFileColor;
    [SerializeField] private Color _lockedColor;

    public void Initialize(BrowserNode node, int indentLevel, Action<BrowserNode> onCLickCallback)
    {
        _node = node;
        string indent = new string(' ', indentLevel * 2);
        string icon = "";

        switch (node.NodeType)
        {
            case BrowserNodeType.Folder:
                icon = node.IsExpanded ? "[-]" : "[+]";
                _sampleName.color = _folderColor;
                break;
            case BrowserNodeType.AudioFile:
                icon = "-";
                _sampleName.color = _audioFileColor;
                break;
            case BrowserNodeType.LockedFolder:
                icon = "[!]";
                _sampleName.color = _lockedColor;
                break;
            default:
                _sampleName.color = Color.white;
                break;
        }
           
        _sampleName.text = $"{indent}{icon}{node.Name}";
        _sampleButton.onClick.RemoveAllListeners();
        _sampleButton.onClick.AddListener(() => onCLickCallback?.Invoke(_node));
    }

    private void OnDestroy()
    {
        _sampleButton.onClick.RemoveAllListeners();
    }


    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_node == null) return;
        string hint = _node.NodeType switch
        {
            BrowserNodeType.AudioFile => "Клик: слушать · перетащить в секвенсор",
            BrowserNodeType.LockedFolder => _node.LockDescription,
            _ => "Клик: свернуть или раскрыть папку"
        };
        UIHintBus.ShowHint(this, hint);
    }

    public void OnPointerExit(PointerEventData eventData) => UIHintBus.ClearHint(this);
    private void OnDisable() => UIHintBus.ClearHint(this);

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            eventData.pointerDrag = null;
            return;
        }

        if (_node == null || _node.NodeType != BrowserNodeType.AudioFile)
        {
            eventData.pointerDrag = null;
            return;
        }

        if (DragSoundBadge.Instance != null)
        {
            DragSoundBadge.Instance.Show(_node.Name);
            DragSoundBadge.Instance.FollowCursor(eventData.position, eventData.pressEventCamera);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        if (DragSoundBadge.Instance != null) DragSoundBadge.Instance.FollowCursor(eventData.position, eventData.pressEventCamera);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        if (DragSoundBadge.Instance != null) DragSoundBadge.Instance.Hide();
    }
}
