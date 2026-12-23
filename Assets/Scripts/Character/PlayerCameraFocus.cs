using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCameraFocus : MonoBehaviour
{
    [SerializeField] private Camera _mainCamera;
    [SerializeField] private float _zoomFOV = 30f;
    [SerializeField] private float _zoomSpeed = 8f;

    private float _startFOV;

    private void Awake()
    {
        if (_mainCamera == null) _mainCamera = GetComponentInChildren<Camera>();
        if (_mainCamera != null) _startFOV = _mainCamera.fieldOfView;
    }

    private void Update()
    {
        if (Mouse.current == null || _mainCamera == null) return;

        float targetFOV = Mouse.current.rightButton.isPressed ? _zoomFOV : _startFOV;

        _mainCamera.fieldOfView = Mathf.Lerp(_mainCamera.fieldOfView, targetFOV, Time.deltaTime * _zoomSpeed);
    }
}
