# Pattern

Хранение паттернов, шагов и нот, меню выбора паттерна.

Навигация [К родительской папке](../README.md) · [К общему указателю](../../../../README.md)

## Скрипты

- [GridSnapMode.cs](GridSnapMode.cs) — Описывает режим привязки к сетке.
- [PatternData.cs](PatternData.cs) — Хранит шаги и настройки паттерна по дорожкам.
- [PatternManager.cs](PatternManager.cs) — Создаёт и выбирает паттерны, синхронизирует структуру дорожек.
- [PatternMenuItemUI.cs](PatternMenuItemUI.cs) — Отображает элемент меню паттернов.
- [PatternMenuUI.cs](PatternMenuUI.cs) — Управляет меню выбора паттерна.
- [PatternNameDialogUI.cs](PatternNameDialogUI.cs) — Обрабатывает ввод имени паттерна.
- [PatternNoteService.cs](PatternNoteService.cs) — Связывает шаги дорожки с данными нот.
- [PatternTrackData.cs](PatternTrackData.cs) — Хранит шаги и ноты одной дорожки паттерна.

## Как работает

PatternManager хранит список и выбранный паттерн. Каждый PatternData содержит данные дорожек PatternTrackData. При добавлении и удалении дорожек структура синхронизируется во всех паттернах.
