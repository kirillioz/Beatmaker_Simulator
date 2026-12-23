using System;
using System.Collections.Generic;
using UnityEngine;

public static class UIHintBus
{
    private struct HoverHint
    {
        public Component source;
        public HintID id;
        public string text;
    }

    private static readonly List<HoverHint> Hovered = new List<HoverHint>(8);
    private static Component _dragSource;
    private static string _dragText;
    public static event Action Changed;
    public static HintID CurrentId { get; private set; }
    public static string CurrentText { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        Hovered.Clear();
        _dragSource = null;
        _dragText = null;
        CurrentId = HintID.None;
        CurrentText = null;
        Changed = null;
    }

    // Messages from actions such as clicking a locked folder.
    public static void ShowHint(string text)
    {
        if (_dragSource == null) Publish(HintID.None, text);
    }

    public static void ShowDragHint(Component source, string text)
    {
        _dragSource = source;
        _dragText = text;
        Publish(HintID.None, text);
    }

    public static void EndDragHint(Component source)
    {
        if (_dragSource != source) return;
        _dragSource = null;
        _dragText = null;
        PublishHovered();
    }

    public static void ShowHint(Component source, string text) => Set(source, HintID.None, text);
    public static void ShowHint(Component source, HintID id) => Set(source, id, null);

    private static void Set(Component source, HintID id, string text)
    {
        int index = Find(source);
        var hint = new HoverHint { source = source, id = id, text = text };
        if (index >= 0)
        {
            Hovered[index] = hint;
        }
        else
        {
            // A raycast can enter the child before its parent. Keep the child on top.
            index = Hovered.Count;
            while (index > 0 && Hovered[index - 1].source.transform != source.transform &&
                   Hovered[index - 1].source.transform.IsChildOf(source.transform))
                index--;
            Hovered.Insert(index, hint);
        }
        PublishHovered();
    }

    public static void ClearHint(Component source)
    {
        int index = Find(source);
        if (index < 0) return;
        Hovered.RemoveAt(index);
        PublishHovered();
    }

    private static int Find(Component source)
    {
        for (int i = Hovered.Count - 1; i >= 0; i--)
            if (Hovered[i].source == source) return i;
        return -1;
    }

    private static void PublishHovered()
    {
        if (_dragSource != null)
        {
            Publish(HintID.None, _dragText);
            return;
        }

        if (Hovered.Count == 0)
        {
            Publish(HintID.None, null);
            return;
        }
        HoverHint hint = Hovered[Hovered.Count - 1];
        Publish(hint.id, hint.text);
    }

    private static void Publish(HintID id, string text)
    {
        if (CurrentId == id && CurrentText == text) return;
        CurrentId = id;
        CurrentText = text;
        Changed?.Invoke();
    }
}
