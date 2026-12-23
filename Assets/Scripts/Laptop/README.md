# Laptop

Оболочка ноутбука, окна рабочего стола и визуальные эффекты.

Навигация [К родительской папке](../README.md) · [К общему указателю](../README.md)

## Подсистемы

- [DAW](DAW/README.md) — Музыкальная рабочая область DAW, загрузка аудио и расчёт интервалов swing.
- [TaskBar](TaskBar/README.md) — Панель задач и переключение окон рабочего стола.
- [UI](UI/README.md) — Общие элементы интерфейса ноутбука.

## Скрипты

- [DesktopClockUI.cs](DesktopClockUI.cs) — Показывает игровое время на рабочем столе.
- [Laptop.cs](Laptop.cs) — Обрабатывает взаимодействие с ноутбуком.
- [MonitorGlitchFX.cs](MonitorGlitchFX.cs) — Управляет визуальными помехами монитора.
- [SplashScreenController.cs](SplashScreenController.cs) — Управляет последовательностью заставки.
- [UIWindow.cs](UIWindow.cs) — Описывает окно рабочего стола.
- [WindowManager.cs](WindowManager.cs) — Координирует окна рабочего стола.

## Как работает

Laptop связывает взаимодействие в мире с интерфейсом ноутбука. WindowManager управляет окнами, а TaskBar показывает их на панели задач.
