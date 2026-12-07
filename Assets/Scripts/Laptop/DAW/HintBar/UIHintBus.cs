using UnityEngine;
using System;

public static class UIHintBus
{
    public static event Action<HintID> OnHintIdShown;

    public static event Action<string> OnHintShown;
    public static event Action OnHintCleared;

    public static void ShowHint(string hintText)
    {
        OnHintShown?.Invoke(hintText);
    }

    public static void ShowHint(HintID id)
    {
        OnHintIdShown?.Invoke(id);
    }

    public static void ClearHint()
    {
        OnHintCleared?.Invoke();
    }
}
