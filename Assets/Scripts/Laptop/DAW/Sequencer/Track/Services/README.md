# Services

Создание, клонирование и правила слышимости дорожек.

Навигация [К родительской папке](../README.md) · [К общему указателю](../../../../../README.md)

## Скрипты

- [TrackAudibilityService.cs](TrackAudibilityService.cs) — Вычисляет слышимость дорожек по mute и solo.
- [TrackCloningService.cs](TrackCloningService.cs) — Клонирует и удаляет дорожки вместе с данными паттернов.
- [TrackFactory.cs](TrackFactory.cs) — Создаёт дорожки и возвращает их в пул.

## Как работает

TrackFactory переиспользует объекты дорожек. TrackCloningService синхронизирует клонирование и удаление с паттернами. TrackAudibilityService вычисляет слышимость с учётом mute и solo.
