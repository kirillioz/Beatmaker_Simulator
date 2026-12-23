using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraTransition : MonoBehaviour
{
    [Header("Настройки")]
    [SerializeField] private float _transitionSpeed = 3f;

    [Header("Ссылки")]
    [SerializeField] private Transform _cameraTransform;
    [SerializeField] private FirstPersonController _firstPersonController;

    [Header("Настройки параллакса движения камеры")]
    [SerializeField] private float _maxAngleX = 2f;
    [SerializeField] private float _maxAngleY = 3f;
    [SerializeField] private float _parallaxSmooth = 5f;

    [SerializeField] private float _zoomAngleMultiplier = 3f;

    private bool _isParallaxActive = false;
    private Quaternion _baseRotation;
    private Coroutine _currentRoutine;

    public void MoveTo(Transform target, bool isBusy)
    {
        if (target == null || _cameraTransform == null || _firstPersonController == null) return;
        if (_currentRoutine != null)
            StopCoroutine(_currentRoutine);
        _isParallaxActive = false;
        _firstPersonController.SetBusyState(isBusy);
        _currentRoutine = StartCoroutine(TransitionRoutine(target, isBusy));
    }


    private IEnumerator TransitionRoutine(Transform target, bool isBusy)
    {
        float elapsed = 0f;
        Vector3 startPos = _cameraTransform.position;
        Quaternion startRot = _cameraTransform.rotation;

        while (elapsed < 1f && target != null)
        {
            elapsed += Time.deltaTime * Mathf.Max(0.01f, _transitionSpeed);
            if (Time.deltaTime <= 0f) elapsed += Time.unscaledDeltaTime * Mathf.Max(0.01f, _transitionSpeed);

            _cameraTransform.position = Vector3.Lerp(startPos, target.position, elapsed);
            _cameraTransform.rotation = Quaternion.Slerp(startRot, target.rotation, elapsed);

            yield return null;
        }

        _currentRoutine = null;
        if (target == null) yield break;
        _cameraTransform.position = target.position;
        _cameraTransform.rotation = target.rotation;

        if (isBusy)
        {
            _baseRotation = target.rotation;
            _isParallaxActive = true;
        }
    }

    private void OnDisable()
    {
        if (_currentRoutine != null) StopCoroutine(_currentRoutine);
        _currentRoutine = null;
        _isParallaxActive = false;
    }

    private void LateUpdate()
    {
        if (!_isParallaxActive) return;

        if (Mouse.current == null || Screen.width <= 0 || Screen.height <= 0) return;
        Vector2 mousePos = Mouse.current.position.ReadValue();

        float normX = (mousePos.x / Screen.width - 0.5f) * 2f;
        float normY = (mousePos.y / Screen.height - 0.5f) * 2f;

        // проверка для прищуривания в фокусе, чтобы камера доворачивала
        float zoomMult = 1f;
        if (Mouse.current != null && Mouse.current.rightButton.isPressed)
        {
            zoomMult = _zoomAngleMultiplier;
        }

        float pitch = -normY * (_maxAngleX * zoomMult);
        float yaw = normX * (_maxAngleY * zoomMult);

        Quaternion targetOffset = Quaternion.Euler(pitch, yaw, 0f);
        Quaternion targetRotation = _baseRotation * targetOffset;

        _cameraTransform.rotation = Quaternion.Slerp(_cameraTransform.rotation, targetRotation, Time.deltaTime * _parallaxSmooth);
    }
}
