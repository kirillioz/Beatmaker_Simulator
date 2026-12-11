using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class UIInputFocusGuard
{
    public static bool IsTextInputFocused()
    {
        if (EventSystem.current == null)
            return false;

        GameObject selected =
            EventSystem.current.currentSelectedGameObject;

        if (selected == null || !selected.activeInHierarchy)
            return false;

        TMP_InputField tmpInput =
            selected.GetComponentInParent<TMP_InputField>();

        if (tmpInput != null && tmpInput.isFocused)
            return true;

        InputField legacyInput =
            selected.GetComponentInParent<InputField>();

        return legacyInput != null && legacyInput.isFocused;
    }
}