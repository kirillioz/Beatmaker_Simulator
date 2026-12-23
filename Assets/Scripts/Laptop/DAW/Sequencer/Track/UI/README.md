# UI

Сетка шагов, кнопки, индикаторы и контекстное меню дорожки.

Навигация [К родительской папке](../README.md) · [К общему указателю](../../../../../README.md)

## Скрипты

- [TrackContextMenuUI.cs](TrackContextMenuUI.cs) — Показывает команды для дорожки.
- [TrackControlsUI.cs](TrackControlsUI.cs) — Передаёт команды кнопок и регуляторов дорожки.
- [TrackGridUI.cs](TrackGridUI.cs) — Отображает шаги дорожки и синхронизирует прокрутку.
- [TrackKnob.cs](TrackKnob.cs) — Управляет регулятором дорожки.
- [TrackLedIndicator.cs](TrackLedIndicator.cs) — Показывает краткую вспышку индикатора.

## Как работает

TrackGridUI обновляет шаги по данным паттерна. TrackControlsUI передаёт действия пользователя дорожке, а TrackLedIndicator показывает вспышки при воспроизведении.
