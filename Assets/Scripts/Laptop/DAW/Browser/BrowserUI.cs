using UnityEngine;

public class BrowserUI : MonoBehaviour
{
    [Header("UI референсы")]
    [SerializeField] private Transform _contentContainer;
    [SerializeField] private BrowserItemUI _itemPrefab;
    [SerializeField] private BrowserPlayingSample _playingSample;

    private BrowserNode _rootNode;

    private void Start()
    {
        string rootPath = Application.streamingAssetsPath + "/Library";
        _rootNode = BrowserFileSystemScanner.ScanDirectory(rootPath);
        RenderTree();
    }

    private void OnNodeClicked(BrowserNode node)
    {
        if (node.NodeType == BrowserNodeType.Folder)
        {
            node.IsExpanded = !node.IsExpanded;
            RenderTree();
        }
        else if (node.NodeType == BrowserNodeType.AudioFile)
        {
            _playingSample.PlaySampleOnClick(node.FullPath);
        }
        else if (node.NodeType == BrowserNodeType.LockedFolder)
        {
            UIHintBus.ShowHint(node.LockDescription);
        }
    }

    private void RenderTree()
    {
        if (_rootNode == null) return;

        // Очистка старых кнопок, чтобы не двоилось
        foreach (Transform child in _contentContainer)
        {
            Destroy(child.gameObject);
        }

        foreach (BrowserNode childNode in _rootNode.Children)
        {
            RenderNode(childNode, 0);
        }
    }

    private void RenderNode(BrowserNode node, int indentLevel)
    {
        BrowserItemUI item = Instantiate(_itemPrefab, _contentContainer);

        item.Initialize(node, indentLevel, OnNodeClicked);

        // Если папка сейчас открыта, спавнить всех детей с отступом вправо
        if (node.NodeType == BrowserNodeType.Folder && node.IsExpanded)
        {
            foreach (BrowserNode child in node.Children)
            {
                RenderNode(child, indentLevel + 1);
            }
        }
    }
}
