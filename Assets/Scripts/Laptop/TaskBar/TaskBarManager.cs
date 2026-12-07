using System.Collections.Generic;
using UnityEngine;

public class TaskBarManager : MonoBehaviour
{
    [SerializeField] private TaskBarItemUI _itemPrefab;

    private Transform _container;
    // Словарь
    private Dictionary<UIWindow, TaskBarItemUI> _spawnedItems =  new Dictionary<UIWindow, TaskBarItemUI>();


    private void Awake()
    {
        if (_container == null)
        {
            _container = transform;
        }
    }

    private void OnEnable()
    {
        UIWindow.OnAnyWindowOpened += CreateWindowButton;
        UIWindow.OnAnyWindowClosed += RemoveWindowButton;
    }

    private void OnDisable()
    {
        UIWindow.OnAnyWindowOpened -= CreateWindowButton;
        UIWindow.OnAnyWindowClosed -= RemoveWindowButton;
    }

    private void CreateWindowButton(UIWindow window)
    {
        if (_spawnedItems.ContainsKey(window)) return;

        TaskBarItemUI newItem = Instantiate(_itemPrefab, _container);

        newItem.Initialize(window);

        _spawnedItems.Add(window, newItem);
    }

    private void RemoveWindowButton(UIWindow window)
    {
        if (_spawnedItems.TryGetValue(window, out TaskBarItemUI item))
        {
            Destroy(item.gameObject);
            _spawnedItems.Remove(window);
        }
    }
}
