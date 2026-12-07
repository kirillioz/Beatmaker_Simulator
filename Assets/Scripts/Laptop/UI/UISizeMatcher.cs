using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways] // Заставляет скрипт работать прямо в редакторе без Play Mode!
public class UISizeMatcher : MonoBehaviour
{
    [SerializeField] private RectTransform targetToMatch;
    [SerializeField] private LayoutElement mySpacer;

    private void LateUpdate()
    {
        if (targetToMatch == null || mySpacer == null) return;

        // Если ширина изменилась — обновляем спейсер на лету
        if (Mathf.Abs(mySpacer.preferredWidth - targetToMatch.rect.width) > 0.1f)
        {
            mySpacer.preferredWidth = targetToMatch.rect.width;
        }
    }
}