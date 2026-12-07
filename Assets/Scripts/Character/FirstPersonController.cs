using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Настройки движения")]
    [SerializeField] private float _moveSpeed = 4.5f;
    [SerializeField] private float _gravity = -9.81f;

    [Header("Настройки мыши")]
    [SerializeField] private float mouseSensitivity = 0.1f; // Если слишком быстро/медленно — меняй в инспекторе
    [SerializeField] private Transform cameraTransform;

    [Header("Привязка к Input System")]
    [SerializeField] private InputActionReference _moveAction;
    [SerializeField] private InputActionReference _lookAction;

    private CharacterController _controller;
    private Vector3 _velocity;
    private float _verticalRotation = 0f;
    private bool _isBusy = false;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();

        // Прячем курсор мыши в центр экрана для FPS режима
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnEnable()
    {
        _moveAction.action.Enable();
        _lookAction.action.Enable();
    }

    private void OnDisable()
    {
        _moveAction.action.Disable();
        _lookAction.action.Disable();
    }

    private void Update()
    {
        if (_isBusy) return;
        HandleRotation();
        HandleMovement();
    }

    private void HandleMovement()
    {
        // Проверка на землю
        if (_controller.isGrounded && _velocity.y < 0)
        {
            _velocity.y = -2f;
        }

        // Читаем WASD из новой системы
        Vector2 inputVector = _moveAction.action.ReadValue<Vector2>();

        // Превращаем ввод в направление относительно того, куда смотрит игрок
        Vector3 move = transform.right * inputVector.x + transform.forward * inputVector.y;
        _controller.Move(move * _moveSpeed * Time.deltaTime);

        // Применяем гравитацию, чтобы игрок не летал
        _velocity.y += _gravity * Time.deltaTime;
        _controller.Move(_velocity * Time.deltaTime);
    }

    private void HandleRotation()
    {
        // Читаем движение мыши
        Vector2 mouseDelta = _lookAction.action.ReadValue<Vector2>();

        // 1. Поворот камеры вверх/вниз (с ограничением, чтобы не сломать шею)
        _verticalRotation -= mouseDelta.y * mouseSensitivity;
        _verticalRotation = Mathf.Clamp(_verticalRotation, -80f, 80f);
        cameraTransform.localRotation = Quaternion.Euler(_verticalRotation, 0f, 0f);

        // 2. Поворот самого тела влево/вправо
        transform.Rotate(Vector3.up * (mouseDelta.x * mouseSensitivity));
    }

    // Установка занятого состояния (ноутбук, кровать)
    public void SetBusyState(bool busy)
    {
        _isBusy = busy;

        Cursor.lockState = busy ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = busy;
    }
}