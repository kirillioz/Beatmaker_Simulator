using System.Collections.Generic;
using UnityEngine;

public class BrowserNode
{
    public string Name { get; private set; }
    public string FullPath { get; private set; }
    public BrowserNodeType NodeType { get; private set; }
    public List<BrowserNode> Children { get; private set; }
    public bool IsExpanded { get; set; }
    // заблокированная флешка/флешки по сюжету
    public bool IsLocked { get; set; }
    // Текст лора: "ПОРТ ПОВРЕЖДЕН". Может меняться по сюжету.
    public string LockDescription { get; set; }
    public long FileSizeBytes { get; private set; }
    public float SampleBPM { get; set; }
    public int PlayCount { get; private set; }
    public Color UserColorTag { get; set; }



    /* констурктор - задает значения по умолчанию для переменных внутри класса сразу при создании 
       принимает параметры, без которых объект не может существовать
       вызывается автоматически при создании любого экземпляра через оператор new 
     */
    public BrowserNode(string name, string path, BrowserNodeType nodeType)
    {
        Name = name;
        FullPath = path;
        NodeType = nodeType;
        Children = new List<BrowserNode>();
    }
}
