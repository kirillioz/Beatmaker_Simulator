using TMPro; // Добавили для проверки TMP_InputField
using UnityEngine;
using UnityEngine.EventSystems; // Добавили для проверки фокуса UI
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    [SerializeField] private Camera _personCamera;
    [SerializeField] private InputActionReference _interaction;
    [SerializeField] private CameraTransition _cameraTransition;
    [SerializeField] private GameObject _hintUI;
    [SerializeField] private Transform _headCameraPoint;

    public bool _isBusy { get; private set; } = false;
    private float _raycastLength = 2.5f;

    // === ПЕРЕМЕННЫЕ ДЛЯ КЭША ===
    private Collider _currentHitCollider = null;
    private IInteractable _currentInteractable = null;
    private IFocusable _currentFocusable = null;

    private void Update()
    {
        if (_isBusy)
        {
            // 1. Если это кровать и игрок спит — ничего не делаем
            if (_currentFocusable is Bed bed && bed.IsSleeping)
            {
                return;
            }

            // 2. ЗАЩИТА: Если игрок сейчас печатает текст в окне (InputField) — НЕ ВЫХОДИМ!
            if (IsTypingInUI())
            {
                return;
            }

            // 3. Выход из-за ноутбука по кнопке "E" только если мы НЕ пишем текст
            if (_interaction.action.WasPressedThisFrame())
            {
                ExitTransition();
            }
            return;
        }

        // Проверяем, куда смотрим в комнате
        CheckHover();

        // Взаимодействие при взгляде на предмет
        if (_currentInteractable != null && _interaction.action.WasPressedThisFrame())
        {
            PerformInteraction();
        }
    }

    /// <summary>
    /// Проверяет, выделено ли прямо сейчас какое-либо текстовое поле ввода.
    /// </summary>
    private bool IsTypingInUI()
    {
        if (EventSystem.current == null) return false;

        GameObject currentSelected = EventSystem.current.currentSelectedGameObject;
        if (currentSelected == null) return false;

        // Если выделен TextMeshPro InputField или стандартный InputField
        return currentSelected.GetComponent<TMP_InputField>() != null ||
               currentSelected.GetComponent<UnityEngine.UI.InputField>() != null;
    }

    private void CheckHover()
    {
        Ray ray = new Ray(_personCamera.transform.position, _personCamera.transform.forward);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, _raycastLength))
        {
            if (hit.collider == _currentHitCollider)
            {
                return;
            }

            _currentHitCollider = hit.collider;
            _currentInteractable = hit.collider.GetComponent<IInteractable>();
            _currentFocusable = hit.collider.GetComponent<IFocusable>();

            if (_currentInteractable != null)
            {
                _hintUI.SetActive(true);
            }
            else
            {
                _hintUI.SetActive(false);
            }
        }
        else
        {
            ClearCurrentInteractable();
        }
    }

    private void PerformInteraction()
    {
        _currentInteractable.Interract();
        _hintUI.SetActive(false);
        _isBusy = true;

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (_currentFocusable != null)
        {
            _cameraTransition.MoveTo(_currentFocusable.FocusPoint, true);
            _currentFocusable.Focus();
        }
    }

    public void ExitTransition()
    {
        if (_headCameraPoint != null)
        {
            _cameraTransition.MoveTo(_headCameraPoint, false);
            _currentFocusable?.Unfocus();
        }

        _isBusy = false;
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        ClearCurrentInteractable();
    }

    private void ClearCurrentInteractable()
    {
        _currentHitCollider = null;
        _currentInteractable = null;
        _currentFocusable = null;
        _hintUI.SetActive(false);
    }

    public void SetBusy(bool value)
    {
        _isBusy = value;
    }
}