# Character

Управление персонажем, камерой и взаимодействием с объектами.

Навигация [К родительской папке](../README.md) · [К общему указателю](../README.md)

## Скрипты

- [CameraTransition.cs](CameraTransition.cs) — Перемещает камеру к точке фокуса и управляет параллаксом.
- [FirstPersonController.cs](FirstPersonController.cs) — Обрабатывает движение и поворот игрока от первого лица.
- [HeadMotion.cs](HeadMotion.cs) — Добавляет покачивание камеры при ходьбе и дыхании.
- [PlayerCameraFocus.cs](PlayerCameraFocus.cs) — Управляет полем зрения камеры при приближении.
- [PlayerInteraction.cs](PlayerInteraction.cs) — Определяет объект перед игроком и запускает взаимодействие.

## Как работает

PlayerInteraction проверяет объект лучом из камеры. При взаимодействии CameraTransition переводит камеру к точке фокуса, а FirstPersonController приостанавливает движение. При выходе управление возвращается игроку.
