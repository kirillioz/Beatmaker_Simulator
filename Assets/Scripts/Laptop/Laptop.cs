using UnityEngine;
using System;

public class Laptop : MonoBehaviour, IInteractable, IFocusable
{
    [SerializeField] private Transform _focusPoint;
    [SerializeField] private GameObject _blackScreen;
    [SerializeField] private PlayerInteraction _playerInteraction;

    public event Action OnPoweredOn;
    public event Action OnPoweredOff;

    // Состояние: включен или выключен
    public bool isTurnedOn { get; private set; } = false;

    // Точка фокуса для камеры
    public Transform FocusPoint => _focusPoint;

    private void Start()
    {
        // На старте игры экран выключен
        _blackScreen.SetActive(true);
    }

    // Срабатывает СТРОГО когда игрок нажал 'E', наведясь на ноутбук
    public void Interract()
    {
        // Если он был выключен — включаем!
        if (!isTurnedOn)
        {
            TurnOn();
        }
    }

    // Метод включения
    public void TurnOn()
    {
        isTurnedOn = true;
        _blackScreen.SetActive(false); // Убираем черный экран
        OnPoweredOn?.Invoke();
    }

    // Метод выключения (висит на кнопке в Windows)
    public void ShutDown()
    {
        isTurnedOn = false;
        _blackScreen.SetActive(true); // Включаем черный экран обратно
        OnPoweredOff?.Invoke();

        // Высаживаем игрока (камера летит назад, мышка прячется)
        if (_playerInteraction != null)
        {
            _playerInteraction.ExitTransition();
        }
    }

    public void Focus()
    {
        GameTimeManager.Instance.SetTimeSpeed(0.5f);
    }

    public void Unfocus()
    {
        GameTimeManager.Instance.SetTimeSpeed(5.0f);
    }
}