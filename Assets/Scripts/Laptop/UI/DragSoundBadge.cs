using TMPro;
using UnityEngine;

public class DragSoundBadge : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _text;
    [SerializeField] private RectTransform _canvasRect;
    private RectTransform _dragSoundRect;
    public static DragSoundBadge Instance {  get; private set; }
    [SerializeField] private Vector2 _targetPosition;
    [SerializeField] private float _followSpeed = 15f;
    [SerializeField] private float _maxTiltAngle = 12f;
    [SerializeField] private float _tiltSpeed = 10f;



    private void Awake()
    {
        _dragSoundRect = GetComponent<RectTransform>();
        Instance = this;
        gameObject.SetActive(false);
    }

    private void Update()
    {
        Vector3 currentPos = _dragSoundRect.localPosition;

        Vector3 targetPos = new Vector3(_targetPosition.x, _targetPosition.y, -25f);

        _dragSoundRect.localPosition = Vector3.Lerp(currentPos, targetPos, Time.unscaledDeltaTime * _followSpeed);

        // 1. Считаем разницу между целью и текущей позицией:
        float deltaX = targetPos.x - currentPos.x;
        float deltaY = targetPos.y - currentPos.y;

        // 2. Считаем 3D-наклон карточки:
        // По оси Y (тянем вправо -> левый бок карточки разворачивается к игроку):
        float tiltY = Mathf.Clamp(deltaX * 0.4f, -_maxTiltAngle, _maxTiltAngle);

        // По оси X (тянем вверх -> верх карточки уходит в монитор, низ к игроку):
        float tiltX = Mathf.Clamp(deltaY * 0.4f, -_maxTiltAngle, _maxTiltAngle);

        // 3. Собираем 3D-поворот (ось Z жестко в 0, никакого 2D-перекоса!):
        Quaternion targetRotation = Quaternion.Euler(tiltX, tiltY, 0f);

        // 4. Плавное выравнивание:
        _dragSoundRect.localRotation = Quaternion.Lerp(_dragSoundRect.localRotation, targetRotation, Time.unscaledDeltaTime * _tiltSpeed);
    }

    public void Show(string sampleName)
    {
        _text.text = sampleName;

        _dragSoundRect.localRotation = Quaternion.identity;

        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    public void FollowCursor(Vector2 screenPosition, Camera mainCamera)
    {
        // Стреляем лучом из камеры и находит 3D координаты моего LaptopCanvas
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPosition, mainCamera, out Vector2 localPoint))
        {
            _targetPosition = localPoint;
        }
    }
}
