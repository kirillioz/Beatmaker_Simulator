# StepRuler

Линейка шагов, курсор воспроизведения и перемотка.

Навигация [К родительской папке](../README.md) · [К общему указателю](../../../../README.md)

## Скрипты

- [StepRulerCellUI.cs](StepRulerCellUI.cs) — Отображает ячейку линейки шагов.
- [StepRulerPlayheadCursor.cs](StepRulerPlayheadCursor.cs) — Перемещает курсор по линейке.
- [StepRulerUI.cs](StepRulerUI.cs) — Отображает линейку и передаёт команды перемотки.

## Как работает

StepRulerUI отображает шаги и передаёт запрос перемотки. DAWMetronome принимает позицию, а курсор показывает текущий шаг.
