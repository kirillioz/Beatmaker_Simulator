using UnityEngine;

public class HeadMotion : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private FirstPersonController _controller;
    [SerializeField] private PlayerInteraction _interaction;

    [Header("Настройки шагов")]
    [SerializeField] private float _walkSpeed = 10f;
    [SerializeField] private float _walkAmountX = 0.05f;
    [SerializeField] private float _walkAmountY = 0.05f;

    [Header("Настройки дыхание")]
    [SerializeField] private float _idleBreathSpeed = 2f;
    [SerializeField] private float _idleBreathAmount = 0.05f;

    [Header("Настройки наклона")]
    // [SerializeField] private float _tiltAngle = 1.5f; // градус наклона шеи
    // [SerializeField] private float _tiltSmooth = 6f;

    [Header("Шум перлина")]
    // [SerializeField] private float _noiseSpeed = 1f;
    // [SerializeField] private float _noiseAmount = 0.01f;

    [SerializeField] private UnityEngine.InputSystem.InputActionReference _moveAction;

    private Vector3 _startLocalPosition;
    private float _timer = 0f;
    // private float _currentTilt = 0f;

    private void Start()
    {
        _startLocalPosition = transform.localPosition;
    }

    private void Update()
    {
        if (_interaction._isBusy) return;

        Vector2 move = _moveAction.action.ReadValue<Vector2>();
        // проверка не нулевой ли вектор? если нет, значит мы идем
        bool isMoving = move.sqrMagnitude > 0.01f;

        float posX = 0f;
        float posY = 0f;

        if (isMoving)
        {
            _timer += Time.deltaTime * _walkSpeed;

            posX = Mathf.Cos(_timer * 2f) * _walkAmountX;
            posY = Mathf.Sin(_timer * 2f) * _walkAmountY;
        }
        else
        {
            _timer += Time.deltaTime * _idleBreathSpeed;
            posX = 0f;
            posY = Mathf.Sin(_timer) * _idleBreathAmount;
        }

        Vector3 targetPosition = _startLocalPosition + new Vector3(posX, posY, 0f);

        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPosition, Time.deltaTime * 10f);

    }
}
