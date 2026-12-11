using UnityEngine;
using TMPro;

public class PianoKeyboardUI : MonoBehaviour
{
    [SerializeField] private Sprite _whiteKeyStandardSprite;
    [SerializeField] private Sprite _whiteKeyCFSprite; // btn_whiteKEY_bottom_C_F
    [SerializeField] private Sprite _whiteKeyBESprite; // btn_whiteKEY_bottom_B_E

    [SerializeField] private Sprite _blackKeyLeftSprite;
    [SerializeField] private Sprite _blackKeyMidSprite;
    [SerializeField] private Sprite _blackKeyRightSprite;

    [SerializeField] private TMP_FontAsset _noteLabelFont;

    private const int KEY_HEIGHT = 18;

    [ContextMenu("Generate Keys")]
    private void CreateKeys()
    {
        // 1. Настраиваем контейнер
        RectTransform containerRect = GetComponent<RectTransform>();
        if (containerRect != null)
        {
            containerRect.anchorMin = new Vector2(0f, 0f);
            containerRect.anchorMax = new Vector2(0f, 0f);
            containerRect.pivot = new Vector2(0f, 0f);
            containerRect.sizeDelta = new Vector2(60f, (MidiHelper.MAX_NOTE_INDEX + 1) * KEY_HEIGHT);
        }

        // 2. Удаляем старые клавиши
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }

        // 3. Создаем 128 клавиш
        for (int i = 0; i <= MidiHelper.MAX_NOTE_INDEX; i++)
        {
            GameObject keyObj = new GameObject($"Key_{i}_{MidiHelper.GetNoteName(i)}");
            keyObj.transform.SetParent(transform, false);

            UnityEngine.UI.Image img = keyObj.AddComponent<UnityEngine.UI.Image>();
            img.type = UnityEngine.UI.Image.Type.Simple;

            int noteInOctave = i % 12;
            bool isBlack = (noteInOctave == 1 || noteInOctave == 3 || noteInOctave == 6 || noteInOctave == 8 || noteInOctave == 10);

            if (isBlack)
            {
                // Выбираем спрайт для черной клавиши
                if (noteInOctave == 3 || noteInOctave == 10)
                    img.sprite = _blackKeyRightSprite;
                else if (noteInOctave == 8)
                    img.sprite = _blackKeyMidSprite;
                else
                    img.sprite = _blackKeyLeftSprite;
            }
            else
            {
                // Выбираем спрайт для белой клавиши (C, F, E, B или стандартная D, G, A)
                if (noteInOctave == 0 || noteInOctave == 5) // C и F
                {
                    img.sprite = _whiteKeyCFSprite;
                }
                else if (noteInOctave == 4 || noteInOctave == 11) // E и B
                {
                    img.sprite = _whiteKeyBESprite;
                }
                else // D, G, A
                {
                    img.sprite = _whiteKeyStandardSprite;
                }
            }

            RectTransform rect = keyObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);

            rect.sizeDelta = new Vector2(60f, KEY_HEIGHT);
            rect.anchoredPosition = new Vector2(0f, i * KEY_HEIGHT);

            CreateNoteLabel(keyObj.transform, i, isBlack);
        }
    }


    private void CreateNoteLabel(Transform keyTransform, int noteIndex, bool isBlack)
    {
        GameObject labelObj = new GameObject(
            $"Label_{MidiHelper.GetNoteName(noteIndex)}",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI)
        );

        labelObj.transform.SetParent(keyTransform, false);

        TextMeshProUGUI label = labelObj.GetComponent<TextMeshProUGUI>();

        label.text = MidiHelper.GetNoteName(noteIndex);
        label.font = _noteLabelFont;
        label.fontSize = 11f;

        // Цвет зависит от типа клавиши
        label.color = isBlack
            ? Color.white
            : new Color(0.15f, 0.15f, 0.15f);

        // Выравнивание текста влево
        label.alignment = TextAlignmentOptions.MidlineLeft;

        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;

        RectTransform labelRect = label.rectTransform;

        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;

        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        // Отступ от левого края клавиши
        label.margin = new Vector4(4f, 0f, 0f, 0f);
    }
}